using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Every achievement; the values are their save keys, so they stay
/// fixed whatever the declaration order; 13 & 15 were dropped, never
/// reuse them.</summary>
public enum AchievementId {
    CobraKingDown = 1,
    SpiderKingDown = 2,
    SixHearts = 7,
    FullyLoaded = 8,
    GlassCannon = 9,
    HighRoller = 10,
    LastHeart = 11,
    Untouchable = 12,
    TripleBounce = 14,
    WebMaster = 16,
    CleanSweep = 18,
    BananaLover = 22,
    PineappleRocket = 23,
    CloseCall = 25,
    RunningOnEmpty = 26,
    Pacifist = 28,
    SnackTime = 29,
    NeverGiveUp = 30,
    ThickSkull = 32,
    Flawless = 33,
    MindTheGap = 34,
    Pushy = 35,
}

/// <summary>Which boss a fight result is for.</summary>
public enum AchievementBoss {
    CobraKing,
    SpiderKing,
}

/// <summary>
/// The achievements: their names & lines, what is unlocked (kept across
/// launches in PlayerPrefs, saved at once as WebGL only flushes on
/// request), the counters some need, & the one way to unlock, which pops the
/// toast (<see cref="AchievementToast"/>) at once & marks the menu's
/// Achievements button unread till its page is opened. The game calls the
/// <c>Note</c> methods where things happen; the per-run counts reset w/ each
/// scene load.
/// </summary>
public static class Achievements {
    // Public Members  #########################################################
    /// <summary>one achievement's text & if it stays a ??? till unlocked
    /// </summary>
    public readonly struct Info {
        public readonly AchievementId id;
        public readonly string name;
        public readonly string line;
        public readonly bool isHidden;

        public Info(AchievementId id, string name, string line,
            bool isHidden = false) {
            this.id = id;
            this.name = name;
            this.line = line;
            this.isHidden = isHidden;
        }
    }

    /// <summary>every achievement, in the page's order</summary>
    public static readonly Info[] All = {
        new Info(AchievementId.CobraKingDown, "Crown Taker",
            "Beat the Cobra King"),
        new Info(AchievementId.SpiderKingDown, "Web Breaker",
            "Beat the Spider King"),
        new Info(AchievementId.SixHearts, "Six Hearts",
            "Reach 6 max hearts in Hardcore"),
        new Info(AchievementId.FullyLoaded, "Fully Loaded",
            "Take 8 different boons in one Hardcore run"),
        new Info(AchievementId.GlassCannon, "Glass Cannon",
            "Trade a heart for damage, then win w/o losing a heart"),
        new Info(AchievementId.HighRoller, "High Roller",
            "Take the Score x2 gamble & beat the harder boss"),
        new Info(AchievementId.LastHeart, "Hanging by a Thread",
            "Win a boss fight w/ 1 heart left", true),
        new Info(AchievementId.Untouchable, "Untouchable",
            "Shrug off a boss's hit or shot web while invincible"),
        new Info(AchievementId.TripleBounce, "Triple Bounce",
            "Bat back 3 slashes in a row", true),
        new Info(AchievementId.WebMaster, "Web Master",
            "Stick the Spider King 3 times in one fight", true),
        new Info(AchievementId.CleanSweep, "Clean Sweep",
            "Beat the Spider King w/o getting caught in a web"),
        new Info(AchievementId.BananaLover, "Banana Lover",
            "Grab 500 bananas in total"),
        new Info(AchievementId.PineappleRocket, "Pineapple Rocket",
            "Leap past 3 hazards in one pineapple leap"),
        new Info(AchievementId.CloseCall, "Close Call",
            "Freeze the great cobra right under you", true),
        new Info(AchievementId.RunningOnEmpty, "Running on Empty",
            "Let your stamina hit 0", true),
        new Info(AchievementId.Pacifist, "Pacifist",
            "Spend 60 s in a boss fight w/o attacking", true),
        new Info(AchievementId.SnackTime, "Snack Time",
            "Get eaten in the first 10 s", true),
        new Info(AchievementId.NeverGiveUp, "Never Give Up",
            "Beat a boss after losing to it 3 times in a row", true),
        new Info(AchievementId.ThickSkull, "Thick Skull",
            "Take 10 falling snake hits in one run & live on", true),
        new Info(AchievementId.Flawless, "Flawless",
            "Beat the Cobra King w/o a single hit"),
        new Info(AchievementId.MindTheGap, "Mind the Gap",
            "Slip through 3 minion waves in one fight"),
        new Info(AchievementId.Pushy, "Pushy",
            "Get butted down by the Cobra King 3 times in one fight", true),
    };

    /// <summary>raised once an achievement is unlocked, w/ it</summary>
    public static event System.Action<Info> Unlocked;

    /// <returns>if the achievement is unlocked</returns>
    public static bool IsUnlocked(AchievementId id) =>
        PlayerPrefs.GetInt(KEY + (int)id, 0) != 0;

    /// <returns>how many are unlocked</returns>
    public static int UnlockedCount {
        get {
            int count = 0;
            foreach (Info info in All) {
                if (IsUnlocked(info.id)) {
                    count++;
                }
            }
            return count;
        }
    }

    /// <returns>if one was unlocked since the page was last opened</returns>
    public static bool HasUnread => PlayerPrefs.GetInt(UNREAD_KEY, 0) != 0;

    // Public Methods  #########################################################
    /// <summary>Unlocks it, once: saved, the toast pops, the menu button
    /// turns unread.</summary>
    public static void Unlock(AchievementId id) {
        if (IsUnlocked(id)) {
            return;
        }
        PlayerPrefs.SetInt(KEY + (int)id, 1);
        PlayerPrefs.SetInt(UNREAD_KEY, 1);
        PlayerPrefs.Save();
        Info info = InfoOf(id);
        AchievementToast.Show(info);
        Unlocked?.Invoke(info);
        if (Debug.isDebugBuild) {
            Debug.Log("Achievements:\tunlocked " + info.name);
        }
    }

    /// <summary>The page was opened: nothing is unread any more.</summary>
    public static void MarkRead() {
        if (!HasUnread) {
            return;
        }
        PlayerPrefs.SetInt(UNREAD_KEY, 0);
        PlayerPrefs.Save();
    }

    /// <summary>Forgets every achievement & counter, eg for a test.
    /// </summary>
    public static void ResetAll() {
        foreach (Info info in All) {
            PlayerPrefs.DeleteKey(KEY + (int)info.id);
        }
        PlayerPrefs.DeleteKey(UNREAD_KEY);
        PlayerPrefs.DeleteKey(BANANAS_KEY);
        PlayerPrefs.DeleteKey(LOSSES_KEY + AchievementBoss.CobraKing);
        PlayerPrefs.DeleteKey(LOSSES_KEY + AchievementBoss.SpiderKing);
        PlayerPrefs.Save();
    }

    public static Info InfoOf(AchievementId id) {
        foreach (Info info in All) {
            if (info.id == id) {
                return info;
            }
        }
        return new Info(id, id.ToString(), "");
    }

    // Notes  ------------------------------------------------------------------
    /// <summary>A king is beaten: the story ones, the last heart, a comeback
    /// after 3 losses in a row & the Spider King's clean sweep.</summary>
    public static void NoteBossBeaten(AchievementBoss boss) {
        Unlock(boss == AchievementBoss.CobraKing
            ? AchievementId.CobraKingDown : AchievementId.SpiderKingDown);
        if (MonkeyHearts.Hearts == 1) {
            Unlock(AchievementId.LastHeart);
        }
        string key = LOSSES_KEY + boss;
        if (PlayerPrefs.GetInt(key, 0) >= COMEBACK_LOSSES) {
            Unlock(AchievementId.NeverGiveUp);
        }
        PlayerPrefs.SetInt(key, 0);
        PlayerPrefs.Save();
        if (boss == AchievementBoss.SpiderKing && !wasWebbedThisFight) {
            Unlock(AchievementId.CleanSweep);
        }
        if (boss == AchievementBoss.CobraKing && !wasHitThisFight) {
            Unlock(AchievementId.Flawless);
        }
    }

    /// <summary>A king's fight is lost (a revive counts): one more loss in a
    /// row against it.</summary>
    public static void NoteBossLost(AchievementBoss boss) {
        string key = LOSSES_KEY + boss;
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + 1);
        PlayerPrefs.Save();
    }

    /// <summary>A king's fight begins: its per-fight counts start over.
    /// </summary>
    public static void NoteFightBegun() {
        spiderStuckThisFight = 0;
        wasWebbedThisFight = false;
        wasHitThisFight = false;
        wasHitThisWave = false;
        wavesDodgedThisFight = 0;
        pushesThisFight = 0;
        AchievementTracker.Ensure().ResetPeace();
    }

    /// <summary>The monkey is caught in a web.</summary>
    public static void NoteWebbed() {
        if (HardcoreBossRush.IsFightOn) {
            wasWebbedThisFight = true;
        }
    }

    /// <summary>A Cobra King attack (bite, sweep, minion) or the great
    /// cobra struck the monkey in the fight, even if a shield, an armor or
    /// the invincible boon took it.</summary>
    public static void NoteKingHit() {
        wasHitThisFight = true;
        wasHitThisWave = true;
    }

    /// <summary>A minion wave starts falling.</summary>
    public static void NoteWaveBegun() {
        wasHitThisWave = false;
    }

    /// <summary>A minion wave is over: slipped through if nothing hit.
    /// </summary>
    public static void NoteWaveEnded() {
        if (wasHitThisWave) {
            return;
        }
        wavesDodgedThisFight++;
        if (wavesDodgedThisFight >= 3) {
            Unlock(AchievementId.MindTheGap);
        }
    }

    /// <summary>The Cobra King butted the monkey down for coming too close.
    /// </summary>
    public static void NotePushed() {
        pushesThisFight++;
        if (pushesThisFight >= 3) {
            Unlock(AchievementId.Pushy);
        }
    }

    /// <summary>The monkey hit the boss: a thrown fruit or a parry.
    /// </summary>
    public static void NoteAttack() {
        AchievementTracker.Ensure().ResetPeace();
    }

    /// <param name="inRow">slashes batted back in a row so far</param>
    public static void NoteSlashParried(int inRow) {
        if (inRow >= 3) {
            Unlock(AchievementId.TripleBounce);
        }
    }

    /// <summary>The Spider King is stuck in its own web.</summary>
    public static void NoteSpiderStuck() {
        spiderStuckThisFight++;
        if (spiderStuckThisFight >= 3) {
            Unlock(AchievementId.WebMaster);
        }
    }

    /// <summary>A boss's hit, catch or shot web did nothing as the monkey
    /// was invincible; the webs already on the trunk never count.</summary>
    public static void NoteInvincibleDodge() {
        Unlock(AchievementId.Untouchable);
    }

    /// <summary>A banana was grabbed & scored.</summary>
    public static void NoteBanana() {
        int total = PlayerPrefs.GetInt(BANANAS_KEY, 0) + 1;
        PlayerPrefs.SetInt(BANANAS_KEY, total);
        if (total >= BANANAS_GOAL) {
            Unlock(AchievementId.BananaLover);
        }
    }

    /// <summary>A falling snake hit the monkey.</summary>
    public static void NoteSnakeHit() {
        snakeHitsThisRun++;
        if (snakeHitsThisRun >= 10 && RunController.I != null
            && RunController.I.IsRunLive) {
            Unlock(AchievementId.ThickSkull);
        }
    }

    /// <summary>The great cobra was frozen by a coconut.</summary>
    /// <param name="cobra">the great cobra</param>
    /// <param name="monkey">the monkey</param>
    public static void NoteCobraFrozen(CobraMotor cobra, Transform monkey) {
        if (cobra == null || monkey == null
            || !cobra.TryGetHead(out Vector3 head, out Vector3 _)) {
            return;
        }
        if (Vector3.Distance(head, monkey.position) < CLOSE_CALL_U) {
            Unlock(AchievementId.CloseCall);
        }
    }

    // private members  ########################################################
    private const string KEY = "Monkobra.Achievement.";
    private const string UNREAD_KEY = "Monkobra.Achievement.Unread";
    private const string BANANAS_KEY = "Monkobra.Achievement.Bananas";
    private const string LOSSES_KEY = "Monkobra.Achievement.LossesInRow.";
    private const int BANANAS_GOAL = 500;
    private const int COMEBACK_LOSSES = 3;
    // the cobra's head this close to the monkey as it freezes; u
    private const float CLOSE_CALL_U = 1.5f;

    private static int spiderStuckThisFight;
    private static bool wasWebbedThisFight;
    private static bool wasHitThisFight;
    private static bool wasHitThisWave;
    private static int wavesDodgedThisFight;
    private static int pushesThisFight;
    private static int snakeHitsThisRun;

    // a new scene is a new run
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() {
        ClearRun();
        Unlocked = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        if (mode == LoadSceneMode.Single) {
            ClearRun();
        }
    }

    private static void ClearRun() {
        spiderStuckThisFight = 0;
        wasWebbedThisFight = false;
        wasHitThisFight = false;
        wasHitThisWave = false;
        wavesDodgedThisFight = 0;
        pushesThisFight = 0;
        snakeHitsThisRun = 0;
    }
}
