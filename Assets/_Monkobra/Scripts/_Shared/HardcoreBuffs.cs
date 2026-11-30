using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One boon the hardcore run offers after each boss win.</summary>
public enum HardcoreBuff {
    MaxHeart, // +1 max heart & +1 heart
    ArmorNextFight, // the next fight starts in the gold armor
    FullHeal, // the hearts refilled; only offered when low
    GoldenSooner, // the golden fruit comes sooner & more often
    FruitDamage, // +1 damage of a thrown fruit
    FruitRegrow, // the arena fruit grows back faster
    NextBossWeaker, // the next boss has less health
    NextBossSlower, // the next boss is slower
    HitShield, // a while untouchable after each hit
    GlassCannon, // +2 fruit damage, -1 max heart; only offered w/ many hearts
    Gamble, // the next boss a Loop harder, its points x3
}

/// <summary>How a boon reads on its card: its frame color.</summary>
public enum HardcoreBuffKind {
    Survive,
    Attack,
    Weaken,
    Risk,
}

/// <summary>
/// The hardcore run's roguelike side: the monkey's hearts carry over from
/// fight to fight (a lost heart stays lost), and after each boss win the
/// player picks 1 of 2 boons (<see cref="HardcoreBuff"/>), shown by
/// <see cref="HardcoreBuffPicker"/>. Permanent boons stack up to a cap; the
/// "next fight" ones wait for the next fight & last only through it. Both
/// kings read the effects here; outside the hardcore run every effect is
/// neutral. Reset on each scene load, so a new run starts clean.
/// </summary>
public static class HardcoreBuffs {
    // Constants  ##############################################################
    public const int MAX_HEART_CAP = 3;
    public const int GOLDEN_SOONER_CAP = 2;
    public const int FRUIT_DAMAGE_CAP = 1;
    public const int FRUIT_REGROW_CAP = 2;
    public const int HIT_SHIELD_CAP = 1;
    public const int GLASS_CANNON_MIN_HEARTS = 4;
    // scale on the golden fruit's waits per stack
    public const float GOLDEN_SCALE = 0.6f;
    // scale on the arena fruit's regrow time per stack
    public const float REGROW_SCALE = 0.6f;
    public const float WEAKER_HEALTH_SCALE = 0.75f;
    // the slower boss: wind ups, warnings, gaps & rests longer, its shots,
    // slashes & dashes slower
    public const float SLOWER_TIME_SCALE = 1.25f;
    public const float SLOWER_SPEED_SCALE = 0.85f;
    public const float GAMBLE_POINTS_SCALE = 3f;
    // untouchable after a hit w/ the hit shield; real s
    public const float HIT_SHIELD_S = 2f;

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

    /// <returns>how many of a permanent boon were taken</returns>
    public static int Stacks(HardcoreBuff buff) {
        return stacks.TryGetValue(buff, out int count) ? count : 0;
    }

    /// <returns>if a "next fight" boon waits for the next fight</returns>
    public static bool IsPending(HardcoreBuff buff) => pending.Contains(buff);

    /// <returns>if a "next fight" boon is on for the fight now</returns>
    public static bool IsInFight(HardcoreBuff buff) => IsOn
        && inFight.Contains(buff);

    /// <returns>boons owned for good, each once, in the order taken</returns>
    public static IReadOnlyList<HardcoreBuff> Owned => owned;

    /// <returns>extra damage of each thrown fruit</returns>
    public static int FruitDamageBonus => !IsOn ? 0
        : Stacks(HardcoreBuff.FruitDamage) + 2 * Stacks(HardcoreBuff.GlassCannon);

    /// <returns>scale on the golden fruit's waits, 1 w/o the boon</returns>
    public static float GoldenWaitScale => !IsOn ? 1f
        : Mathf.Pow(GOLDEN_SCALE, Stacks(HardcoreBuff.GoldenSooner));

    /// <returns>scale on the arena fruit's regrow time, 1 w/o the boon
    /// </returns>
    public static float FruitRegrowScale => !IsOn ? 1f
        : Mathf.Pow(REGROW_SCALE, Stacks(HardcoreBuff.FruitRegrow));

    /// <returns>scale on the fight's boss health</returns>
    public static float BossHealthScale =>
        IsInFight(HardcoreBuff.NextBossWeaker) ? WEAKER_HEALTH_SCALE : 1f;

    /// <returns>scale on the fight's wind ups, warnings, gaps & rests</returns>
    public static float BossTimeScale =>
        IsInFight(HardcoreBuff.NextBossSlower) ? SLOWER_TIME_SCALE : 1f;

    /// <returns>scale on the fight's shot, slash & dash speeds</returns>
    public static float BossSpeedScale =>
        IsInFight(HardcoreBuff.NextBossSlower) ? SLOWER_SPEED_SCALE : 1f;

    /// <returns>Loops added to the fight now</returns>
    public static int BossLoopBonus =>
        IsInFight(HardcoreBuff.Gamble) ? 1 : 0;

    /// <returns>scale on the fight's points</returns>
    public static float BossPointsScale =>
        IsInFight(HardcoreBuff.Gamble) ? GAMBLE_POINTS_SCALE : 1f;

    /// <returns>how long the monkey is untouchable after a hit; real s
    /// </returns>
    public static float HitShieldS => IsOn
        && Stacks(HardcoreBuff.HitShield) > 0 ? HIT_SHIELD_S : 0f;

    // Public Methods  #########################################################
    /// <summary>
    /// A hardcore fight begins: the waiting "next fight" boons take hold for
    /// it. Call it b4 the fight reads its Loop & health.
    /// </summary>
    /// <returns>if this fight starts in the gold armor</returns>
    public static bool BeginFight() {
        if (!IsOn) {
            return false;
        }
        EnsureStarted();
        inFight.Clear();
        inFight.UnionWith(pending);
        pending.Clear();
        return inFight.Contains(HardcoreBuff.ArmorNextFight);
    }

    /// <summary>Starts a fight's hearts: the run's, carried over, in the
    /// hardcore run; else the fight's own, full.</summary>
    /// <param name="fightHearts">the fight's own hearts</param>
    public static void BeginHearts(int fightHearts) {
        if (IsOn) {
            EnsureStarted();
            MonkeyHearts.Begin(maxHearts, hearts);
        } else {
            MonkeyHearts.Begin(fightHearts);
        }
    }

    /// <summary>
    /// A boss of the hardcore run is beaten & its win popup closed: the
    /// hearts left are kept and 2 boons are offered.
    /// </summary>
    public static void OfferAfterWin() {
        if (!IsOn) {
            return;
        }
        EnsureStarted();
        hearts = Mathf.Clamp(MonkeyHearts.Hearts, 1, maxHearts);
        HardcoreBuffPicker.Show(Roll());
    }

    /// <summary>Takes a picked boon.</summary>
    public static void Take(HardcoreBuff buff) {
        EnsureStarted();
        switch (buff) {
            case HardcoreBuff.MaxHeart:
                maxHearts++;
                hearts++;
                break;
            case HardcoreBuff.FullHeal:
                hearts = maxHearts;
                return;
            case HardcoreBuff.GlassCannon:
                maxHearts = Mathf.Max(1, maxHearts - 1);
                hearts = Mathf.Min(hearts, maxHearts);
                break;
            case HardcoreBuff.ArmorNextFight:
            case HardcoreBuff.NextBossWeaker:
            case HardcoreBuff.NextBossSlower:
            case HardcoreBuff.Gamble:
                pending.Add(buff);
                return;
        }
        stacks[buff] = Stacks(buff) + 1;
        if (!owned.Contains(buff)) {
            owned.Add(buff);
        }
    }

    /// <returns>how a boon reads: its card's frame</returns>
    public static HardcoreBuffKind KindOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.FruitDamage:
            case HardcoreBuff.FruitRegrow:
                return HardcoreBuffKind.Attack;
            case HardcoreBuff.NextBossWeaker:
            case HardcoreBuff.NextBossSlower:
                return HardcoreBuffKind.Weaken;
            case HardcoreBuff.GlassCannon:
            case HardcoreBuff.Gamble:
                return HardcoreBuffKind.Risk;
            default:
                return HardcoreBuffKind.Survive;
        }
    }

    /// <returns>the boon's few words on its card</returns>
    public static string LineOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.MaxHeart: return "+1 Max Heart";
            case HardcoreBuff.ArmorNextFight: return "Armor Next Fight";
            case HardcoreBuff.FullHeal: return "Full Heal";
            case HardcoreBuff.GoldenSooner: return "Golden Fruit Sooner";
            case HardcoreBuff.FruitDamage: return "+1 Fruit Damage";
            case HardcoreBuff.FruitRegrow: return "Fruit Regrows Faster";
            case HardcoreBuff.NextBossWeaker: return "Next Boss -25% HP";
            case HardcoreBuff.NextBossSlower: return "Next Boss Slower";
            case HardcoreBuff.HitShield: return "2s Shield After Hit";
            case HardcoreBuff.GlassCannon: return "+2 Damage\n-1 Max Heart";
            case HardcoreBuff.Gamble: return "Next Boss Harder\nScore x3";
            default: return "";
        }
    }

    // private members  ########################################################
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

    // weight of a boon in the roll, 0 when it can't be offered now
    private static float WeightOf(HardcoreBuff buff) {
        switch (buff) {
            case HardcoreBuff.MaxHeart:
                return Stacks(buff) < MAX_HEART_CAP ? 1f : 0f;
            case HardcoreBuff.FullHeal:
                // only when low: half the hearts or fewer; then likely
                return hearts < maxHearts && hearts * 2 <= maxHearts ? 3f : 0f;
            case HardcoreBuff.GoldenSooner:
                return Stacks(buff) < GOLDEN_SOONER_CAP ? 1f : 0f;
            case HardcoreBuff.FruitDamage:
                return Stacks(buff) < FRUIT_DAMAGE_CAP ? 1f : 0f;
            case HardcoreBuff.FruitRegrow:
                return Stacks(buff) < FRUIT_REGROW_CAP ? 1f : 0f;
            case HardcoreBuff.HitShield:
                return Stacks(buff) < HIT_SHIELD_CAP ? 1f : 0f;
            case HardcoreBuff.GlassCannon:
                // only w/ many hearts to spare
                return maxHearts >= GLASS_CANNON_MIN_HEARTS ? 0.6f : 0f;
            case HardcoreBuff.Gamble:
                return IsPending(buff) ? 0f : 0.5f;
            default:
                // the next fight ones, once each
                return IsPending(buff) ? 0f : 1f;
        }
    }

    // 2 boons, of 2 kinds when it can be: a real choice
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
        List<HardcoreBuff> otherKind = pool.FindAll(
            b => KindOf(b) != KindOf(first));
        HardcoreBuff second = Pick(otherKind.Count > 0 ? otherKind : pool,
            first);
        return new[] { first, second };
    }

    private static HardcoreBuff Pick(List<HardcoreBuff> pool,
        HardcoreBuff? fallbackNot) {
        if (pool.Count == 0) {
            // never empty in practice: the next fight boons are always there
            return fallbackNot == HardcoreBuff.NextBossWeaker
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
    }
}
