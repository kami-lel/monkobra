using System;
using UnityEditor;
using UnityEngine;

/// <summary>Emulator checks and previews for the Firebase leaderboard.</summary>
public static class FirebaseLeaderboardSetup {
    // Public Methods  #########################################################
    /// <summary>Batch-mode integration check against the demo
    /// emulators.</summary>
    public static async void VerifyEmulator() {
        FirebaseConfig config =
            ScriptableObject.CreateInstance<FirebaseConfig>();
        try {
            ResetEmulatorIdentity();
            SerializedObject serialized = new SerializedObject(config);
            serialized.FindProperty("useOnlineLeaderboard").boolValue = true;
            serialized.FindProperty("useEmulators").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            FirebaseLeaderboardClient client =
                new FirebaseLeaderboardClient(config);
            foreach (string invalid in new[] {
                "", "   ", "<b>Monkey</b>", "Monkey\nKing", "12345678901234567"
            }) {
                if (
                    FirebaseLeaderboardClient.TryNormalizeName(invalid, out _)
                ) {
                    throw new Exception("Invalid nickname accepted.");
                }
            }
            if (!client.RememberName("  Test Monkey  ")
                || client.PlayerName != "Test Monkey") {
                throw new Exception("Nickname normalization failed.");
            }
            long initial = client.RememberScore("normal", 0);
            long target = Math.Max(1234, initial + 1);
            FirebaseLeaderboardClient.Result result =
                await client.SubmitAndLoad("normal", target, 10);
            if (result.PersonalBest != target) {
                throw new Exception("Initial best did not persist.");
            }
            // A new client must refresh the same anonymous identity.
            client.RememberName("Renamed Monkey");
            result = await new FirebaseLeaderboardClient(config)
                .SubmitAndLoad("normal", 1, 10);
            if (result.PersonalBest != target) {
                throw new Exception("Lower score overwrote personal best.");
            }
            bool found = false;
            foreach (LeaderboardEntry entry in result.Entries) {
                if (entry.IsPlayer && entry.Score == target
                    && entry.Name == "Renamed Monkey") {
                    found = true;
                }
            }
            if (!found) {
                throw new Exception("Player identity not found in top scores.");
            }
            VerifyStatusLayout();
            Debug.Log("FIREBASE_INTEGRATION_PASS: sign-in, token refresh, "
                + "commit maximum, query, nickname validation and rename "
                + "without losing personal best.");
            EditorApplication.Exit(0);
        }
        catch (Exception error) {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
        finally {
            UnityEngine.Object.DestroyImmediate(config);
        }
    }

    [MenuItem("Monkobra/Firebase/Reset Emulator Identity", false, 201)]
    public static void ResetEmulatorIdentity() {
        // Emulator Auth is empty after a restart unless explicitly exported.
        // Keep pending bests, but never reuse a vanished demo identity.
        PlayerPrefs.DeleteKey(
            "Monkobra.Firebase.Emulator.demo-monkobra.refresh"
        );
        PlayerPrefs.Save();
    }

    /// <summary>Offline visual check: renders sample rows without contacting
    /// Firebase.</summary>
    public static void RenderPreview() {
        UnityEngine.SceneManagement.Scene scene =
            UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        RenderTexture target = new RenderTexture(720, 620, 24);
        RenderTexture previous = RenderTexture.active;
        Texture2D image = null;
        try {
            GameObject canvasObject = new GameObject("Preview", typeof(Canvas));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
                canvasObject, scene
            );
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.GetComponent<RectTransform>().sizeDelta =
                new Vector2(720f, 620f);
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
            GameObject boardObject =
                (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            boardObject.transform.SetParent(canvasObject.transform, false);
            boardObject.GetComponent<RectTransform>().anchoredPosition =
                Vector2.zero;
            LeaderboardRowWidget[] rows = boardObject
                .GetComponentsInChildren<LeaderboardRowWidget>(true);
            LeaderboardEntry[] sample = SampleStandings();
            int playerRank = 0;
            for (int i = 0; i < rows.Length; i++) {
                rows[i].gameObject.SetActive(true);
                rows[i].ShowEntry(sample[i], i + 1);
                if (sample[i].IsPlayer) {
                    playerRank = i + 1;
                    SerializedObject row = new SerializedObject(rows[i]);
                    (row.FindProperty("nameLabel").objectReferenceValue
                        as TMPro.TMP_Text).text = "Belle";
                }
            }
            boardObject.transform.Find("PlayerRank")
                .GetComponent<TMPro.TMP_Text>().text = "YOUR RANK  #"
                    + playerRank;
            boardObject.GetComponentInChildren<TMPro.TMP_InputField>(true)
                .SetTextWithoutNotify("Belle");

            GameObject cameraObject = new GameObject("Camera", typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
                cameraObject, scene
            );
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.overrideSceneCullingMask =
                UnityEditor.SceneManagement.EditorSceneManager
                    .GetSceneCullingMask(scene);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 310f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UIStyle.Background;
            camera.targetTexture = target;
            canvas.worldCamera = camera;
            Canvas.ForceUpdateCanvases();
            foreach (TMPro.TMP_Text text in boardObject
                .GetComponentsInChildren<TMPro.TMP_Text>(true)) {
                text.ForceMeshUpdate(true);
            }
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(720, 620, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, 720f, 620f), 0, 0);
            image.Apply();
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllBytes("Logs/leaderboard-name-preview.png",
                image.EncodeToPNG());
            Debug.Log("LEADERBOARD_PREVIEW_READY");
        }
        finally {
            RenderTexture.active = previous;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            if (image != null) {
                UnityEngine.Object.DestroyImmediate(image);
            }
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(
                scene
            );
        }
    }

    // private members  ########################################################
    private const string PREFAB = "Assets/_Monkobra/Prefabs/LoseScreen/"
        + "Leaderboard.prefab";

    // Fixed rows for the preview; the player sits at rank 4 with 15,455.
    private static LeaderboardEntry[] SampleStandings() {
        return new[] {
            new LeaderboardEntry("MonkeyOne", 19820, false, 0),
            new LeaderboardEntry("BananaKing", 17960, false, 1),
            new LeaderboardEntry("TreeRunner", 16730, false, 2),
            new LeaderboardEntry("YOU", 15455, true, 3),
            new LeaderboardEntry("SwingKing", 14210, false, 4),
            new LeaderboardEntry("BranchBuddy", 12480, false, 5),
            new LeaderboardEntry("PeelMeDaddy", 10390, false, 6),
            new LeaderboardEntry("Minion", 8120, false, 7),
            new LeaderboardEntry("StupidApe", 6045, false, 8),
            new LeaderboardEntry("Ceasar", 4310, false, 9),
        };
    }

    private static void VerifyStatusLayout() {
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
        try {
            LeaderboardWidget widget =
                root.GetComponentInChildren<LeaderboardWidget>(true);
            LeaderboardNameEditor nameEditor =
                root.GetComponentInChildren<LeaderboardNameEditor>(true);
            if (nameEditor == null) {
                throw new Exception("Nickname controls missing from prefab.");
            }
            SerializedObject nameFields = new SerializedObject(nameEditor);
            foreach (string field in new[] {
                "leaderboard", "nameInput", "saveButton", "hintLabel"
            }) {
                if (
                    nameFields.FindProperty(field).objectReferenceValue == null
                ) {
                    throw new Exception(
                        "Missing name editor reference: " + field
                    );
                }
            }
            SerializedObject serialized = new SerializedObject(widget);
            TMPro.TMP_Text label = serialized.FindProperty("playerRankLabel")
                .objectReferenceValue as TMPro.TMP_Text;
            Canvas.ForceUpdateCanvases();
            string[] messages = {
                "CONNECTING...", "OFFLINE  |  SAVED LOCALLY",
                "BEST 123,456  |  OUTSIDE TOP 10", "LEADERBOARD UNAVAILABLE"
            };
            foreach (string message in messages) {
                float width = label.GetPreferredValues(message).x;
                if (width > label.rectTransform.rect.width) {
                    throw new Exception("Leaderboard footer does not fit: "
                        + message + " (" + width + " > "
                        + label.rectTransform.rect.width + ")");
                }
            }
        }
        finally {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
