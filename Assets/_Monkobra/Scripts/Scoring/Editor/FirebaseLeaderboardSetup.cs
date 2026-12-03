using UnityEditor;
using UnityEngine;

/// <summary>Offline preview of the Firebase leaderboard rows.</summary>
public static class FirebaseLeaderboardSetup {
    // Public Methods  #########################################################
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
}
