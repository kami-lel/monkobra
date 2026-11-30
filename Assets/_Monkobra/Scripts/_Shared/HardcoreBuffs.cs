using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One boon the hardcore run offers after each boss win.</summary>
public enum HardcoreBuff {
    MaxHeart, // +1 max heart & +1 heart
    TempArmor, // 2 armors that only last the next fight
    FullHeal, // the hearts refilled; never at full, likelier w/ 2+ lost
    GoldenSooner, // the golden fruit comes sooner & more often
    FruitDamage, // +1 damage of a thrown fruit
    FruitRegrow, // the arena fruit grows back faster
    NextBossWeaker, // the next boss has less health
    NextBossSlower, // the next boss is slower
    HitInvincible, // a while invincible after each hit
    GlassCannon, // -1 max heart for +2 fruit damage; w/ a high max, few left
    Gamble, // score x2 the rest of the run, the next boss a Loop harder
}

/// <summary>How long a boon lasts: its card's frame color.</summary>
public enum HardcoreBuffKind {
    NextFight, // once, for the next fight only
    WholeRun, // for the rest of the run
}

/// <summary>
/// The hardcore run's roguelike side: the monkey's hearts carry over from
/// fight to fight (a lost heart stays lost), and after each boss win the
/// player picks 1 of 2 boons (<see cref="HardcoreBuff"/>), shown by
/// <see cref="HardcoreBuffPicker"/>. Whole run boons stack up to a cap; the
/// next fight ones wait for the next fight & last only through it. Both
/// kings read the effects here, each kept in a sane range; outside the
/// hardcore run every effect is neutral. Reset on each scene load, so a new
/// run starts clean.
/// </summary>
public static class HardcoreBuffs {
    // Constants  ##############################################################
    public const int MAX_HEART_CAP = 3;
    public const int GOLDEN_SOONER_CAP = 1;
    public const int FRUIT_DAMAGE_CAP = 2;
    public const int FRUIT_REGROW_CAP = 1;
    // armors the temporary armor gives for the next fight
    public const int TEMP_ARMORS = 2;
    // boss wins b4 the fruit damage boon is offered: never at the first
    // pick, then as likely as the rest
    public const int FRUIT_DAMAGE_FROM_WINS = 2;
    // the glass cannon: only w/ many max hearts but few left, when a max
    // heart is worth trading
    public const int GLASS_CANNON_MIN_HEARTS = 4;
    // scale on the golden fruit's waits, taken once
    public const float GOLDEN_SCALE = 0.7f;
    // scale on the arena fruit's regrow time, taken once
    public const float REGROW_SCALE = 0.75f;
    // a sped up regrow never goes under this, nor under the regrow it
    // scales; s
    public const float MIN_REGROW_S = 2.5f;
    public const float WEAKER_HEALTH_SCALE = 0.75f;
    // the refill's weight when it gives back 2 hearts or more; the rest's 1
    public const float FULL_HEAL_BIG_WEIGHT = 1.8f;
    // the slower boss: wind ups, warnings, gaps & rests a bit longer, its
    // shots, slashes & dashes a bit slower
    public const float SLOWER_TIME_SCALE = 1.2f;
    public const float SLOWER_SPEED_SCALE = 0.88f;
    public const float GAMBLE_SCORE_SCALE = 2f;
    // invincible after a hit; real s
    public const float INVINCIBLE_S = 2f;

    // Public Members  #########################################################
    /// <returns>if the hardcore run is on, so its hearts & boons count
    /// </returns>
    public static bool IsOn => HardcoreBossRush.IsOn;

    /// <returns>the run's max hearts</returns>
    public static int MaxHearts {
        get {
            EnsureStarted();
            return maxHearts;
        }
    }

    /// <returns>the run's hearts left, carried from fight to fight</returns>
    public static int Hearts {
        get {
            EnsureStarted();
            return hearts;
        }
    }

    /// <returns>temporary armors left in the fight now</returns>
    public static int TempArmorLeft => IsOn ? tempArmorLeft : 0;

    /// <returns>how many of a whole run boon were taken</returns>
    public static int Stacks(HardcoreBuff buff) {
        return stacks.TryGetValue(buff, out int count) ? count : 0;
    }

    /// <returns>if a next fight boon waits for the next fight</returns>
    public static bool IsPending(HardcoreBuff buff) => pending.Contains(buff);

    /// <returns>whole run boons owned, each once, in the order taken
    /// </returns>
    public static IReadOnlyList<HardcoreBuff> Owned => owned;

    /// <returns>extra damage of each thrown fruit</returns>
    public static int FruitDamageBonus => !IsOn ? 0
        : Stacks(HardcoreBuff.FruitDamage)
            + 2 * Stacks(HardcoreBuff.GlassCannon);

    /// <returns>scale on the golden fruit's waits, 1 w/o the boon</returns>
    public static float GoldenWaitScale => !IsOn ? 1f
        : Mathf.Pow(GOLDEN_SCALE, Stacks(HardcoreBuff.GoldenSooner));

    /// <returns>scale on the fight's boss health</returns>
    public static float BossHealthScale =>
        IsInFight(HardcoreBuff.NextBossWeaker) ? WEAKER_HEALTH_SCALE : 1f;

    /// <returns>scale on the fight's wind ups, warnings, gaps & rests</returns>
    public static float BossTimeScale =>
        IsInFight(HardcoreBuff.NextBossSlower) ? SLOWER_TIME_SCALE : 1f;

    /// <returns>scale on the fight's shot, slash & dash speeds</returns>
    public static float BossSpeedScale =>
        IsInFight(HardcoreBuff.NextBossSlower) ? SLOWER_SPEED_SCALE : 1f;

    /// <returns>Loops added to the fight now: 1 after the gamble</returns>
    public static int BossLoopBonus => IsOn && isHarderInFight ? 1 : 0;

    /// <returns>scale on every reward's points from now on: x2 after the
    /// gamble</returns>
    public static float ScoreScale => IsOn && Stacks(HardcoreBuff.Gamble) > 0
        ? GAMBLE_SCORE_SCALE : 1f;

    /// <returns>how long the monkey is invincible after a hit; real s
    /// </returns>
    public static float InvincibleS => IsOn
        && Stacks(HardcoreBuff.HitInvincible) > 0 ? INVINCIBLE_S : 0f;

    // Public Methods  #########################################################
    /// <param name="seconds">an arena fruit's regrow time</param>
    /// <returns>that time w/ the regrow boon, never under
    /// <see cref="MIN_REGROW_S"/> unless already so</returns>
    public static float RegrowS(float seconds) {
        if (!IsOn || Stacks(HardcoreBuff.FruitRegrow) == 0) {
            return seconds;
        }
        float scaled = seconds
            * Mathf.Pow(REGROW_SCALE, Stacks(HardcoreBuff.FruitRegrow));
        return Mathf.Max(scaled, Mathf.Min(seconds, MIN_REGROW_S));
    }

    /// <summary>
    /// A hardcore fight begins: the waiting next fight boons take hold for
    /// it. Call it b4 the fight reads its Loop & health.
    /// </summary>
    public static void BeginFight() {
        if (!IsOn) {
            return;
        }
        EnsureStarted();
        inFight.Clear();
        inFight.UnionWith(pending);
        pending.Clear();
        isHarderInFight = isHarderPending;
        isHarderPending = false;
        isGlassWatchInFight = isGlassWatchPending;
        isGlassWatchPending = false;
        tempArmorLeft = inFight.Contains(HardcoreBuff.TempArmor)
            ? TEMP_ARMORS : 0;
    }

    /// <summary>A fatal fight hit: a temporary armor takes it first.</summary>
    /// <returns>if one did, so neither the gold armor nor a heart is spent
    /// </returns>
    public static bool TryUseTempArmor() {
        if (!IsOn || tempArmorLeft <= 0 || !MonkeyHearts.IsActive) {
            return false;
        }
        tempArmorLeft--;
        MonkeyHearts.NoteHit();
        return true;
    }

    /// <summary>Starts a fight's hearts: the run's, carried over, in the
    /// hardcore run; else the fight's own, full.</summary>
    /// <param name="fightHearts">the fight's own hearts</param>
    public static void BeginHearts(int fightHearts) {
        if (IsOn) {
            EnsureStarted();
            fightStartHearts = hearts;
            MonkeyHearts.Begin(maxHearts, hearts);
        } else {
            MonkeyHearts.Begin(fightHearts);
        }
    }

    /// <summary>
    /// A boss of the hardcore run is beaten & its win popup closed: the
    /// hearts left are kept, the fight's temporary armors go, and 2 boons
    /// are offered.
    /// </summary>
    public static void OfferAfterWin() {
        if (!IsOn) {
            return;
        }
        EnsureStarted();
        wins++;
        hearts = Mathf.Clamp(MonkeyHearts.Hearts, 1, maxHearts);
        // the fight after the glass cannon won w/o a heart lost
        if (isGlassWatchInFight && hearts >= fightStartHearts) {
            Achievements.Unlock(AchievementId.GlassCannon);
        }
        isGlassWatchInFight = false;
        // the gamble's harder boss beaten
        if (isHarderInFight) {
            Achievements.Unlock(AchievementId.HighRoller);
        }
        tempArmorLeft = 0;
        HardcoreBuffPicker.Show(Roll());
    }

    /// <summary>Takes a picked boon.</summary>
    public static void Take(HardcoreBuff buff) {
        EnsureStarted();
        taken.Add(buff);
        if (taken.Count >= FULLY_LOADED_BOONS) {
            Achievements.Unlock(AchievementId.FullyLoaded);
        }
        switch (buff) {
            case HardcoreBuff.MaxHeart:
                maxHearts++;
                hearts++;
                if (maxHearts >= SIX_HEARTS) {
                    Achievements.Unlock(AchievementId.SixHearts);
                }
                break;
            case HardcoreBuff.FullHeal:
                hearts = maxHearts;
                return;
            case HardcoreBuff.GlassCannon:
                maxHearts = Mathf.Max(1, maxHearts - 1);
                hearts = Mathf.Min(hearts, maxHearts);
                isGlassWatchPending = true;
                break;
            case HardcoreBuff.Gamble:
                isHarderPending = true;
                break;
            case HardcoreBuff.TempArmor:
            case HardcoreBuff.NextBossWeaker:
            case HardcoreBuff.NextBossSlower:
                pending.Add(buff);
                return;
        }
        stacks[buff] = Stacks(buff) + 1;
        if (!owned.Contains(buff)) {
            owned.Add(buff);
        }
    }

    /// <returns>how long a boon lasts: its card's frame</returns>
    public static HardcoreBuffKind KindOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.TempArmor:
            case HardcoreBuff.FullHeal:
            case HardcoreBuff.NextBossWeaker:
            case HardcoreBuff.NextBossSlower:
                return HardcoreBuffKind.NextFight;
            default:
                return HardcoreBuffKind.WholeRun;
        }
    }

    /// <returns>the boon's few words on its card</returns>
    public static string LineOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.MaxHeart: return "+1 Max Heart";
            case HardcoreBuff.TempArmor: return "2 Armor\nNext Fight";
            case HardcoreBuff.FullHeal: return "Refill All Hearts";
            case HardcoreBuff.GoldenSooner: return "Golden Fruit Sooner";
            case HardcoreBuff.FruitDamage: return "+1 Fruit Damage";
            case HardcoreBuff.FruitRegrow: return "Fruit Regrows Faster";
            case HardcoreBuff.NextBossWeaker: return "Next Boss -25% HP";
            case HardcoreBuff.NextBossSlower: return "Next Boss Slower";
            case HardcoreBuff.HitInvincible: return "Invincible 2s\nAfter Hit";
            case HardcoreBuff.GlassCannon: return "-1 Max Heart\n+2 Damage";
            case HardcoreBuff.Gamble: return "Score x2\nNext Boss Harder";
            default: return "";
        }
    }

    // private members  ########################################################
    // what a boon is for, so the 2 offered differ in it when they can
    private enum Group {
        Survive,
        Attack,
        Weaken,
        Risk,
    }

    private static readonly Dictionary<HardcoreBuff, int> stacks =
        new Dictionary<HardcoreBuff, int>();
    private static readonly HashSet<HardcoreBuff> pending =
        new HashSet<HardcoreBuff>();
    private static readonly HashSet<HardcoreBuff> inFight =
        new HashSet<HardcoreBuff>();
    private static readonly List<HardcoreBuff> owned = new List<HardcoreBuff>();
    private static bool isStarted;
    private static int maxHearts;
    private static int hearts;
    private static int wins;
    private static int tempArmorLeft;
    // the gamble's harder next boss, waiting & in the fight now
    private static bool isHarderPending;
    private static bool isHarderInFight;
    // the achievements: boons taken, the hearts a fight began w/, & the
    // fight after the glass cannon, waiting & in the fight now
    private const int FULLY_LOADED_BOONS = 8;
    private const int SIX_HEARTS = 6;
    private static readonly HashSet<HardcoreBuff> taken =
        new HashSet<HardcoreBuff>();
    private static int fightStartHearts;
    private static bool isGlassWatchPending;
    private static bool isGlassWatchInFight;

    private static bool IsInFight(HardcoreBuff buff) => IsOn
        && inFight.Contains(buff);

    // the run's hearts start as the config's, the same as a Loop 1 fight's
    private static void EnsureStarted() {
        if (isStarted) {
            return;
        }
        isStarted = true;
        RampedDifficultyManager ramp = RampedDifficultyManager.I;
        int start = ramp != null && ramp.WorldBalanceConfig != null
            ? ramp.WorldBalanceConfig.MonkeyHeartCount : 3;
        maxHearts = Mathf.Max(1, start);
        hearts = maxHearts;
    }

    private static Group GroupOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.FruitDamage:
            case HardcoreBuff.FruitRegrow:
                return Group.Attack;
            case HardcoreBuff.NextBossWeaker:
            case HardcoreBuff.NextBossSlower:
                return Group.Weaken;
            case HardcoreBuff.GlassCannon:
            case HardcoreBuff.Gamble:
                return Group.Risk;
            default:
                return Group.Survive;
        }
    }

    // weight of a boon in the roll, 0 when it can't be offered now
    private static float WeightOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.MaxHeart:
                return Stacks(buff) < MAX_HEART_CAP ? 1f : 0f;
            case HardcoreBuff.FullHeal:
                // never at full hearts; as likely as the rest w/ 1 lost, a
                // bit likelier when it would give back 2 or more
                int lost = maxHearts - hearts;
                return lost <= 0 ? 0f : lost >= 2 ? FULL_HEAL_BIG_WEIGHT : 1f;
            case HardcoreBuff.GoldenSooner:
                return Stacks(buff) < GOLDEN_SOONER_CAP ? 1f : 0f;
            case HardcoreBuff.FruitDamage:
                return wins >= FRUIT_DAMAGE_FROM_WINS
                    && Stacks(buff) < FRUIT_DAMAGE_CAP ? 1f : 0f;
            case HardcoreBuff.FruitRegrow:
                return Stacks(buff) < FRUIT_REGROW_CAP ? 1f : 0f;
            case HardcoreBuff.HitInvincible:
                return Stacks(buff) == 0 ? 1f : 0f;
            case HardcoreBuff.GlassCannon:
                // a high max but low hearts: half or fewer left; once
                return maxHearts >= GLASS_CANNON_MIN_HEARTS
                    && hearts * 2 <= maxHearts
                    && Stacks(buff) == 0 ? 0.6f : 0f;
            case HardcoreBuff.Gamble:
                return Stacks(buff) == 0 ? 0.5f : 0f;
            default:
                // the next fight ones, once at a time
                return IsPending(buff) ? 0f : 1f;
        }
    }

    // 2 boons, for 2 different ends when it can be: a real choice
    private static HardcoreBuff[] Roll() {
        List<HardcoreBuff> pool = new List<HardcoreBuff>();
        foreach (HardcoreBuff buff in System.Enum.GetValues(
            typeof(HardcoreBuff))) {
            if (WeightOf(buff) > 0f) {
                pool.Add(buff);
            }
        }
        HardcoreBuff first = Pick(pool, null);
        pool.Remove(first);
        List<HardcoreBuff> other = pool.FindAll(
            b => GroupOf(b) != GroupOf(first));
        HardcoreBuff second = Pick(other.Count > 0 ? other : pool, first);
        return new[] { first, second };
    }

    private static HardcoreBuff Pick(List<HardcoreBuff> pool,
        HardcoreBuff? taken) {
        if (pool.Count == 0) {
            // never empty in practice: a next fight boon is always there
            return taken == HardcoreBuff.NextBossWeaker
                ? HardcoreBuff.NextBossSlower : HardcoreBuff.NextBossWeaker;
        }
        float total = 0f;
        foreach (HardcoreBuff buff in pool) {
            total += WeightOf(buff);
        }
        float roll = Random.value * total;
        foreach (HardcoreBuff buff in pool) {
            roll -= WeightOf(buff);
            if (roll <= 0f) {
                return buff;
            }
        }
        return pool[pool.Count - 1];
    }

    // a new scene is a new run
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() {
        Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        if (mode == LoadSceneMode.Single) {
            Clear();
        }
    }

    private static void Clear() {
        stacks.Clear();
        pending.Clear();
        inFight.Clear();
        owned.Clear();
        isStarted = false;
        maxHearts = 0;
        hearts = 0;
        wins = 0;
        tempArmorLeft = 0;
        isHarderPending = false;
        isHarderInFight = false;
        taken.Clear();
        fightStartHearts = 0;
        isGlassWatchPending = false;
        isGlassWatchInFight = false;
    }
}
