using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Fills the committed <see cref="FirebaseLeaderboardConfig"/> asset from the
/// git-ignored <c>tools/firebase/firebase-config.local.json</c> for the length
/// of a WebGL build, then restores the prior values, so the key ships in the
/// build and never enters git. Without the file the build keeps the
/// <b>PRACTICE</b> board; an invalid file fails the build. A failed or
/// cancelled build restores on the next Editor tick or, if the Editor closed,
/// on the next load, from a record kept under <c>Library/</c>.
/// </summary>
public class FirebaseBuildConfig:
    IPreprocessBuildWithReport, IPostprocessBuildWithReport {
    // Public Members  #########################################################
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report) {
        // a leftover fill must never pass for the prior values, nor ship
        Restore();
        if (report.summary.platform != BuildTarget.WebGL) {
            return;
        }
        if (!File.Exists(LOCAL_FILE)) {
            Debug.LogWarning("FirebaseBuildConfig:\tno " + LOCAL_FILE
                + ", build goes on with the PRACTICE board");
            return;
        }

        Values local = ReadLocalFile();
        FirebaseLeaderboardConfig config = LoadAsset();
        // record & restore are in place before the key reaches the asset
        AssetDatabase.SaveAssetIfDirty(config);
        Values prior = ReadValues(config);
        prior.assetText = File.ReadAllText(ASSET);
        File.WriteAllText(RECORD, JsonUtility.ToJson(prior));
        EditorApplication.delayCall += RestoreWhenIdle;
        WriteValues(config, local);
        if (Debug.isDebugBuild) {
            Debug.Log("FirebaseBuildConfig:\tfilled " + ASSET
                + " for project " + local.projectId);
        }
    }

    public void OnPostprocessBuild(BuildReport report) {
        Restore();
    }

    // private members  ########################################################
    // a build that fails or is cancelled never reaches the post-build step
    [InitializeOnLoadMethod]
    private static void ScheduleRestore() {
        EditorApplication.delayCall += RestoreWhenIdle;
    }

    private static void RestoreWhenIdle() {
        if (BuildPipeline.isBuildingPlayer) {
            EditorApplication.delayCall += RestoreWhenIdle;
            return;
        }
        Restore();
    }

    // the record exists exactly while the asset may hold the local values
    private static void Restore() {
        if (!File.Exists(RECORD)) {
            return;
        }
        Values prior = JsonUtility.FromJson<Values>(File.ReadAllText(RECORD));
        WriteValues(LoadAsset(), prior);
        RestoreText(prior.assetText);
        File.Delete(RECORD);
        if (Debug.isDebugBuild) {
            Debug.Log("FirebaseBuildConfig:\trestored " + ASSET);
        }
    }

    // Unity re-saves an empty string w/ a trailing space, which git reports.
    // Put the old text back only if nothing but whitespace differs
    private static void RestoreText(string prior) {
        if (Trim(File.ReadAllText(ASSET)) != Trim(prior)) {
            return;
        }
        File.WriteAllText(ASSET, prior);
        AssetDatabase.ImportAsset(ASSET);
    }

    // w/o the whitespace ending each line
    private static string Trim(string text) {
        return Regex.Replace(text, @"[ \t\r]+(?=\n)", "");
    }

    // never quotes the file in an error, so the key stays out of build logs
    private static Values ReadLocalFile() {
        Values local;
        try {
            local = JsonUtility.FromJson<Values>(File.ReadAllText(LOCAL_FILE));
        }
        catch (ArgumentException) {
            throw new BuildFailedException(
                "FirebaseBuildConfig:\tnot JSON: " + LOCAL_FILE);
        }
        if (local == null) {
            throw new BuildFailedException(
                "FirebaseBuildConfig:\tempty file: " + LOCAL_FILE);
        }

        local.useOnlineLeaderboard = true;
        if (!IsAccepted(local)) {
            throw new BuildFailedException("FirebaseBuildConfig:\tinvalid "
                + "projectId or blank webApiKey in " + LOCAL_FILE);
        }
        return local;
    }

    // asks a throwaway config, so the asset's own rules stay the only copy
    private static bool IsAccepted(Values values) {
        FirebaseLeaderboardConfig probe =
            ScriptableObject.CreateInstance<FirebaseLeaderboardConfig>();
        try {
            ApplyValues(new SerializedObject(probe), values);
            return probe.IsConfigured;
        }
        finally {
            UnityEngine.Object.DestroyImmediate(probe);
        }
    }

    private static FirebaseLeaderboardConfig LoadAsset() {
        FirebaseLeaderboardConfig config =
            AssetDatabase.LoadAssetAtPath<FirebaseLeaderboardConfig>(ASSET);
        if (config == null) {
            throw new BuildFailedException(
                "FirebaseBuildConfig:\tmissing asset: " + ASSET);
        }
        return config;
    }

    private static Values ReadValues(FirebaseLeaderboardConfig config) {
        SerializedObject serialized = new SerializedObject(config);
        return new Values {
            useOnlineLeaderboard =
                serialized.FindProperty("useOnlineLeaderboard").boolValue,
            projectId = serialized.FindProperty("projectId").stringValue,
            webApiKey = serialized.FindProperty("webApiKey").stringValue
        };
    }

    private static void WriteValues(
        FirebaseLeaderboardConfig config, Values values
    ) {
        ApplyValues(new SerializedObject(config), values);
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssetIfDirty(config);
    }

    private static void ApplyValues(SerializedObject target, Values values) {
        target.FindProperty("useOnlineLeaderboard").boolValue =
            values.useOnlineLeaderboard;
        target.FindProperty("projectId").stringValue = values.projectId;
        target.FindProperty("webApiKey").stringValue = values.webApiKey;
        target.ApplyModifiedPropertiesWithoutUndo();
    }

    // field names match the local file's keys & the asset's serialized fields
    [Serializable]
    private class Values {
        public bool useOnlineLeaderboard;
        public string projectId = "";
        public string webApiKey = "";
        // asset file b4 the fill, only the restore record holds it
        public string assetText = "";
    }

    // constants  ##############################################################
    private const string LOCAL_FILE =
        "tools/firebase/firebase-config.local.json";
    // under Library/: outlives an Editor restart, never enters git
    private const string RECORD = "Library/FirebaseBuildConfig.restore.json";
    private const string ASSET =
        "Assets/_Monkobra/Settings/Scoring/FirebaseLeaderboardConfig.asset";
}
