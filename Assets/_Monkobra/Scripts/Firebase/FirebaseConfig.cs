using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Public Firebase client settings; never a service account
/// key.</summary>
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
    public bool HasProject => UseEmulators
        || (Regex.IsMatch(projectId ?? "", "^[a-z][a-z0-9-]{4,28}[a-z0-9]$")
            && !string.IsNullOrWhiteSpace(webApiKey));
    public string ProjectId => UseEmulators ? "demo-monkobra" : projectId;
    public string WebApiKey => UseEmulators ? "demo-api-key" : webApiKey.Trim();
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
}
