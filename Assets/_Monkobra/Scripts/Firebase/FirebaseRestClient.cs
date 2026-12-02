using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// The anonymous Auth identity &amp; HTTP requests every Firebase feature
/// shares, usable in WebGL without a native SDK.
/// </summary>
public sealed class FirebaseRestClient {
    // Public Members  #########################################################
    public string UserId => userId;
    public string FirestoreUrl => firestore;
    public string DocumentRoot => documentRoot;
    /// <summary>start of every PlayerPrefs key of this project</summary>
    public string PreferencePrefix => preferencePrefix;

    // Public Methods  #########################################################
    public FirebaseRestClient(FirebaseConfig config) {
        string projectId = config.ProjectId;
        apiKey = config.WebApiKey;
        timeoutS = config.RequestTimeoutS;
        preferencePrefix = "Monkobra.Firebase."
            + (config.UseEmulators ? "Emulator." : "") + projectId + ".";
        documentRoot = "projects/" + projectId
            + "/databases/(default)/documents";
        firestore = config.UseEmulators
            ? "http://127.0.0.1:8080/v1/" : FIRESTORE;
        auth = config.UseEmulators
            ? "http://127.0.0.1:9099/identitytoolkit.googleapis.com/v1/"
            : "https://identitytoolkit.googleapis.com/v1/";
        token = config.UseEmulators
            ? "http://127.0.0.1:9099/securetoken.googleapis.com/v1/"
            : "https://securetoken.googleapis.com/v1/";
    }

    /// <summary>Signs up once, then refreshes that same identity.</summary>
    public async Task SignIn() {
        // one at a time, else 2 first sign-ups make 2 identities. Polled,
        // as WebGL has no thread pool to wake a WaitAsync waiter
        while (!signIns.Wait(0)) {
            await Task.Yield();
        }
        try {
            await RefreshIdentity();
        }
        finally {
            signIns.Release();
        }
    }

    /// <summary>
    /// Sends a request: GET without a body, else POST. Returns the response
    /// text and throws <see cref="InvalidOperationException"/> on failure.
    /// </summary>
    public async Task<string> Send(
        string url, string body, bool authenticated,
        string contentType = "application/json"
    ) {
        using (UnityWebRequest request = new UnityWebRequest(
            url, body == null ? "GET" : "POST"
        )) {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = timeoutS;
            if (body != null) {
                request.uploadHandler = new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(body)
                );
                request.SetRequestHeader("Content-Type", contentType);
            }
            if (authenticated) {
                request.SetRequestHeader("Authorization", "Bearer " + idToken);
            }
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            TaskCompletionSource<bool> completion =
                new TaskCompletionSource<bool>();
            operation.completed += _ => completion.TrySetResult(true);
            if (operation.isDone) {
                completion.TrySetResult(true);
            }
            await completion.Task;
            if (request.result != UnityWebRequest.Result.Success) {
                // Never log the URL (API key), token, or response credentials.
                string reason = request.responseCode == 403
                    ? "access denied; check Firestore rules and API settings"
                    : request.responseCode == 429
                        ? "quota reached; try again later"
                        : "connection or Firebase configuration error";
                throw new InvalidOperationException(
                    "Firebase HTTP " + request.responseCode + ": " + reason
                );
            }
            return request.downloadHandler.text;
        }
    }

    // private members  ########################################################
    private const string FIRESTORE = "https://firestore.googleapis.com/v1/";
    private static readonly SemaphoreSlim signIns = new SemaphoreSlim(1, 1);
    private readonly string firestore;
    private readonly string auth;
    private readonly string token;
    private readonly string apiKey;
    private readonly int timeoutS;
    private readonly string preferencePrefix;
    private readonly string documentRoot;
    private string idToken;
    private string userId;

    // private methods  ########################################################
    private async Task RefreshIdentity() {
        string refresh = PlayerPrefs.GetString(preferencePrefix + "refresh");
        string json;
        if (string.IsNullOrEmpty(refresh)) {
            json = await Send(
                auth + "accounts:signUp?key="
                    + UnityWebRequest.EscapeURL(apiKey),
                "{\"returnSecureToken\":true}", false
            );
            Identity identity = JsonUtility.FromJson<Identity>(json);
            idToken = identity.idToken;
            userId = identity.localId;
            refresh = identity.refreshToken;
        }
        else {
            json = await Send(
                token + "token?key="
                    + UnityWebRequest.EscapeURL(apiKey),
                "grant_type=refresh_token&refresh_token="
                    + UnityWebRequest.EscapeURL(refresh), false,
                "application/x-www-form-urlencoded"
            );
            Identity identity = JsonUtility.FromJson<Identity>(json);
            idToken = identity.id_token;
            userId = identity.user_id;
            refresh = identity.refresh_token;
        }
        if (string.IsNullOrEmpty(idToken) || string.IsNullOrEmpty(userId)
            || string.IsNullOrEmpty(refresh)) {
            throw new InvalidOperationException("Firebase sign-in failed.");
        }
        PlayerPrefs.SetString(preferencePrefix + "refresh", refresh);
        PlayerPrefs.Save();
    }

    // REST wire type: public fields are required by Unity's JSON serializer.
    // Preserve it under IL2CPP even though only FromJson writes the fields.
    [Serializable, UnityEngine.Scripting.Preserve]
    private sealed class Identity {
        public string idToken;
        public string localId;
        public string refreshToken;
        public string id_token;
        public string user_id;
        public string refresh_token;
    }
}
