#if UNITY_EDITOR
using System;
using System.IO;
#endif
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Public Firebase client settings; never a service account key. The
/// committed asset stays blank: a build is filled from the git-ignored local
/// file, and the Editor reads that file while the asset is blank.
/// </summary>
[CreateAssetMenu(
    fileName = "FirebaseConfig",
    menuName = "Scriptable Objects/FirebaseConfig"
)]
public class FirebaseConfig: ScriptableObject {
    // Public Members  #########################################################
    /// <returns>if the leaderboard may go online</returns>
    public bool IsConfigured => useOnlineLeaderboard && HasProject;
    /// <returns>if a usable project is named, whatever the leaderboard's
    /// switch says</returns>
    public bool HasProject => UseEmulators || IsUsable(Project);
    public string ProjectId =>
        UseEmulators ? "demo-monkobra" : Project.id;
    public string WebApiKey =>
        UseEmulators ? "demo-api-key" : (Project.key ?? "").Trim();
    public int RequestTimeoutS => requestTimeoutS;
    public bool UseEmulators {
        get {
#if UNITY_EDITOR
            return useEmulators;
#else
            return false;
#endif
        }
    }

#if UNITY_EDITOR
    /// <summary>git-ignored, holds <c>projectId</c> & <c>webApiKey</c>
    /// </summary>
    public const string LOCAL_FILE =
        "tools/firebase/firebase-config.local.json";
#endif

    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("Enable only after publishing the Firestore rules.")]
    private bool useOnlineLeaderboard;
    [SerializeField]
    [Tooltip("Firebase project ID")]
    private string projectId = "";
    [SerializeField]
    [Tooltip("Public Web API Key from Firebase project settings.")]
    private string webApiKey = "";
    [SerializeField, Range(5, 60)]
    [Tooltip("time a leaderboard request waits before it gives up; s")]
    private int requestTimeoutS = 15;

#if UNITY_EDITOR
    [Header("Local Testing (Editor Only)")]
    [SerializeField]
    [Tooltip("Requires Auth :9099 and Firestore :8080 emulators; no account.")]
    private bool useEmulators;
#endif

    // private members  ########################################################
    // project ID & key in use
    private (string id, string key) Project {
        get {
#if UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(projectId)
                && string.IsNullOrWhiteSpace(webApiKey)) {
                return ReadLocalProject();
            }
#endif
            return (projectId, webApiKey);
        }
    }

    // private methods  ########################################################
    private static bool IsUsable((string id, string key) project) {
        return Regex.IsMatch(
                project.id ?? "", "^[a-z][a-z0-9-]{4,28}[a-z0-9]$")
            && !string.IsNullOrWhiteSpace(project.key);
    }

#if UNITY_EDITOR
    // nulls w/o a readable file; never quotes it, so the key stays unlogged
    private static (string id, string key) ReadLocalProject() {
        if (!File.Exists(LOCAL_FILE)) {
            return (null, null);
        }
        try {
            LocalProject local = JsonUtility.FromJson<LocalProject>(
                File.ReadAllText(LOCAL_FILE));
            return (local?.projectId, local?.webApiKey);
        } catch (ArgumentException) {
            Debug.LogWarning("FirebaseConfig:\tnot JSON: " + LOCAL_FILE);
            return (null, null);
        }
    }

    // field names match the local file's keys
    [Serializable]
    private class LocalProject {
        public string projectId = "";
        public string webApiKey = "";
    }
#endif
}
