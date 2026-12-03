using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Fills the nested leaderboard whenever the lose screen opens, after
/// RunController.LoseGame has settled ScoreManager's final score.
/// </summary>
public class LeaderboardWidget: MonoBehaviour {
    // Public Members  #########################################################
    public FirebaseConfig FirebaseConfig => firebaseConfig;
    /// <returns>if the leaderboard may go online: a project is named, and
    /// the analytics gate allows it</returns>
    public bool IsOnline {
        get {
            return firebaseConfig != null && firebaseConfig.HasProject
                && AnalyticsManager.I != null
                && AnalyticsManager.I.IsOnlineLeaderboardAllowed;
        }
    }

    // Public Methods  #########################################################
    /// <returns>the saved name, or a new random one saved on this
    /// device</returns>
    public string EnsureName() {
        return new FirebaseLeaderboardClient(
            firebaseConfig, playerNames
        ).EnsureName();
    }

    public bool SavePlayerName(string name) {
        if (!IsOnline || !new FirebaseLeaderboardClient(
            firebaseConfig, playerNames
        ).RememberName(name)) {
            return false;
        }
        ShowScore(lastShownScore);
        return true;
    }

    public void ShowScore(long score) {
        if (rows == null || rows.Length == 0 || playerRankLabel == null) {
            return;
        }
        lastShownScore = score;
        int version = ++requestVersion;
        bool isOnline = IsOnline;
        ShowBoard(isOnline);
        if (isOnline) {
            ShowOnline(score, version);
        }
    }

    // Inspector Fields  #######################################################
    [Header("References")]
    [SerializeField]
    [Tooltip("rows in visual order; nine rivals plus this run's player")]
    private LeaderboardRowWidget[] rows;
    [SerializeField]
    [Tooltip("text showing the player's own rank")]
    private TMP_Text playerRankLabel;
    [SerializeField]
    [Tooltip("every part of the board but its frame & rows, hidden while "
        + "the leaderboard is unavailable")]
    private GameObject[] boardParts;
    [SerializeField]
    [Tooltip("the lone message shown while the leaderboard is unavailable; "
        + "inactive in the prefab")]
    private GameObject unavailableMessage;

    [Header("Online Leaderboard (Optional)")]
    [SerializeField]
    [Tooltip("Blank keeps the leaderboard unavailable.")]
    private FirebaseConfig firebaseConfig;
    [SerializeField]
    [Tooltip("word lists for a new player's random name")]
    private PlayerNameConfig playerNames;

    // MonoBehaviour Lifecycle  ################################################
    private void Awake() {
        // Inspector Assignment Guard  -----------------------------------------
        if (rows == null || rows.Length == 0 || playerRankLabel == null
            || boardParts == null || unavailableMessage == null) {
            Debug.LogError(
                "LeaderboardWidget:\tmust assign rows, playerRankLabel, "
                    + "boardParts and unavailableMessage",
                this
            );
            enabled = false;
            return;
        }
        foreach (LeaderboardRowWidget row in rows) {
            if (row == null) {
                Debug.LogError(
                    "LeaderboardWidget:\trows contains an unassigned row", this
                );
                enabled = false;
                return;
            }
        }
    }

    private void OnEnable() {
        if (!enabled) {
            return;
        }
        ScoreManager score = ScoreManager.I;
        if (score == null) {
            Debug.LogError(
                "LeaderboardWidget:\tScoreManager not found", this
            );
            return;
        }
        ShowScore(score.TotalScore);
    }

    private void OnDisable() {
        // Uploads may finish after a restart; an old result must not repaint
        // a later run, or touch a destroyed widget.
        requestVersion++;
    }

    // private members  ########################################################
    private int requestVersion;
    private long lastShownScore;

    // private methods  ########################################################
    // swaps the panel b/t the board and the lone unavailable message; online
    // rows are filled & shown later
    private void ShowBoard(bool isShown) {
        foreach (GameObject part in boardParts) {
            part.SetActive(isShown);
        }
        unavailableMessage.SetActive(!isShown);
        if (isShown) {
            return;
        }
        foreach (LeaderboardRowWidget row in rows) {
            row.gameObject.SetActive(false);
        }
    }

    private async void ShowOnline(long score, int version) {
        FirebaseLeaderboardClient client = new FirebaseLeaderboardClient(
            firebaseConfig, playerNames
        );
        string board = GameController.I != null
            && GameController.I.Mode == RunMode.Hardcore
                ? "hardcore" : "normal";
        long best = client.RememberScore(board, score);
        ShowPersonalBest(best);
        playerRankLabel.text = "CONNECTING...";
        try {
            FirebaseLeaderboardClient.Result result =
                await client.SubmitAndLoad(
                board, score, rows.Length
            );
            if (
                this == null || !isActiveAndEnabled || version != requestVersion
            ) {
                return;
            }
            int playerRank = 0;
            for (int i = 0; i < rows.Length; i++) {
                bool hasEntry = i < result.Entries.Length;
                rows[i].gameObject.SetActive(hasEntry);
                if (hasEntry) {
                    rows[i].ShowEntry(result.Entries[i], i + 1);
                    if (result.Entries[i].IsPlayer) {
                        playerRank = i + 1;
                    }
                }
            }
            playerRankLabel.text = playerRank > 0
                ? "YOUR RANK  #" + playerRank
                : "BEST " + result.PersonalBest.ToString("N0")
                    + "  |  OUTSIDE TOP " + Math.Min(10, rows.Length);
        }
        catch (Exception error) {
            if (
                this == null || !isActiveAndEnabled || version != requestVersion
            ) {
                return;
            }
            ShowPersonalBest(best);
            playerRankLabel.text = "OFFLINE  |  SAVED LOCALLY";
            Debug.LogWarning("LeaderboardWidget:\t" + error.Message, this);
        }
    }

    private void ShowPersonalBest(long score) {
        for (int i = 0; i < rows.Length; i++) {
            rows[i].gameObject.SetActive(i == 0);
        }
        rows[0].ShowEntry(new LeaderboardEntry(
            "YOU", score, true, 0
        ), 0);
    }
}
