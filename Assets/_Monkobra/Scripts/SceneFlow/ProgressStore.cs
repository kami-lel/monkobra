using UnityEngine;

/// <summary>
/// what the player has achieved across launches, kept in PlayerPrefs, so
/// Hardcore Mode unlocks once the Cobra King falls
/// </summary>
public static class ProgressStore {
    // Public Members  #########################################################
    /// <summary>if the Cobra King has been beaten at least once</summary>
    public static bool IsHardcoreUnlocked =>
        PlayerPrefs.GetInt(BOSS_BEATEN_KEY, 0) != 0;

    /// <summary>records the first king win; saved at once, as WebGL only
    /// flushes PlayerPrefs on request</summary>
    public static void MarkBossBeaten() {
        if (IsHardcoreUnlocked) {
            return;
        }

        PlayerPrefs.SetInt(BOSS_BEATEN_KEY, 1);
        PlayerPrefs.Save();
    }

    /// <summary>if the main line counts as done: the Spider King, its last
    /// boss, met (its fight begun) in Normal Play at least once</summary>
    public static bool IsMainLineDone => GetFlag(MAIN_LINE_DONE_KEY);

    /// <summary>records the main line done; saved at once</summary>
    public static void MarkMainLineDone() {
        SetFlag(MAIN_LINE_DONE_KEY);
    }

    /// <summary>if the one-time card pointing to Hardcore Mode, after the
    /// main line, has been shown</summary>
    public static bool HasSeenHardcoreGuide =>
        GetFlag(HARDCORE_GUIDE_SEEN_KEY);

    /// <summary>records the Hardcore guide card shown; saved at once
    /// </summary>
    public static void MarkHardcoreGuideSeen() {
        SetFlag(HARDCORE_GUIDE_SEEN_KEY);
    }

    /// <summary>if a Hardcore run has ever been started, so its menu button
    /// no longer reads NEW</summary>
    public static bool HasPlayedHardcore => GetFlag(HARDCORE_PLAYED_KEY);

    /// <summary>records a Hardcore run started; saved at once</summary>
    public static void MarkHardcorePlayed() {
        SetFlag(HARDCORE_PLAYED_KEY);
    }

    /// <summary>forgets all progress, so Hardcore locks again & its guide
    /// shows again</summary>
    public static void ResetProgress() {
        PlayerPrefs.DeleteKey(BOSS_BEATEN_KEY);
        PlayerPrefs.DeleteKey(MAIN_LINE_DONE_KEY);
        PlayerPrefs.DeleteKey(HARDCORE_GUIDE_SEEN_KEY);
        PlayerPrefs.DeleteKey(HARDCORE_PLAYED_KEY);
        PlayerPrefs.Save();
        Achievements.ResetAll();
    }

    // private members  ########################################################
    private const string BOSS_BEATEN_KEY = "Monkobra.BossBeatenOnce";
    private const string MAIN_LINE_DONE_KEY = "Monkobra.MainLineDone";
    private const string HARDCORE_GUIDE_SEEN_KEY =
        "Monkobra.HardcoreGuideSeen";
    private const string HARDCORE_PLAYED_KEY = "Monkobra.HardcorePlayed";

    private static bool GetFlag(string key) => PlayerPrefs.GetInt(key, 0) != 0;

    // set once & saved at once, as WebGL only flushes PlayerPrefs on request
    private static void SetFlag(string key) {
        if (GetFlag(key)) {
            return;
        }
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }
}
