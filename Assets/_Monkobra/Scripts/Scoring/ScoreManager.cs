using System;
using System.Collections.Generic;
using UnityEngine;
// tracks height and reward score, notifies the UI on a change, and stops
// scoring once the run ends
// run before UI scripts, so ScoreManager.I is set when they enable
[DefaultExecutionOrder(-100)]
public class ScoreManager: MonoBehaviour {
    // Public Members  #########################################################
    public static ScoreManager I { get; private set; }

    // factor on every score: the config's Hardcore scale in Hardcore Mode,
    // else 1
    public float ModeScale =>
        GameController.I != null && GameController.I.Mode == RunMode.Hardcore
            ? scoreConfig.HardcoreScoreScale : 1f;
    public long TotalScore => DistanceScore + RewardScore;
    public long DistanceScore { get; private set; }
    public long RewardScore { get; private set; }
    public int BananaCollectedCount { get; private set; }
    public int CoconutCollectedCount { get; private set; }
    // pineapple grabs, counted when each leap starts
    public int PineappleCollectedCount { get; private set; }
    // part of RewardScore that came from one kind of reward
    public long RewardScoreOf(RewardKind kind) {
        return rewardScoreByKind[(int)kind];
    }
    public double HighestClimbedMeters => highestClimbedUnits / unitsPerMeter;
    public bool IsRunEnded => isRunEnded;
    public event Action<long> ScoreChanged;
    // raised once per banana pickup that scored
    public event Action BananaCollected;
    // raised once per coconut pickup that scored
    public event Action CoconutCollected;
    // raised once per scored pickup with the points that pickup just added
    public event Action<RewardKind, long> RewardAdded;

    /// <returns>if scoring is allowed: enabled, started, not ended, not
    /// paused, and the run is live</returns>
    public bool CanScore =>
        isActiveAndEnabled
        && hasStarted
        && !isRunEnded
        && Time.timeScale > 0f
        && (RunController.I == null || RunController.I.IsRunLive);

    // Public Methods  #########################################################
    // adds the points of a fruit or other reward
    public bool TryAddReward(PickupKind kind = PickupKind.Banana) {
        if (!CanScore) {
            return false;
        }

        long oldScore = TotalScore;
        if (kind == PickupKind.Coconut) {
            long coconutPoints = Math.Min(
                ScaledPoints(RewardKind.Coconut, 1f),
                long.MaxValue - TotalScore);
            RewardScore += coconutPoints;
            rewardScoreByKind[(int)RewardKind.Coconut] += coconutPoints;
            CoconutCollectedCount++;
            NotifyIfChanged(oldScore);
            RewardAdded?.Invoke(RewardKind.Coconut, coconutPoints);
            CoconutCollected?.Invoke();
            return true;
        }

        long bananaPoints = Math.Min(
            ScaledPoints(RewardKind.Banana, 1f),
            long.MaxValue - TotalScore);
        RewardScore += bananaPoints;
        rewardScoreByKind[(int)RewardKind.Banana] += bananaPoints;
        // every other reward is a banana pickup
        BananaCollectedCount++;
        Achievements.NoteBanana();
        NotifyIfChanged(oldScore);
        RewardAdded?.Invoke(RewardKind.Banana, bananaPoints);
        BananaCollected?.Invoke();
        return true;
    }

    // awards the config's points for a good deed that is not a fruit pickup
    public bool AddReward(RewardKind kind, float scale = 1f) {
        long points = ScaledPoints(kind, scale);
        if (!CanScore || points <= 0) {
            return false;
        }

        long oldScore = TotalScore;
        long added = Math.Min(points, long.MaxValue - TotalScore);
        RewardScore += added;
        rewardScoreByKind[(int)kind] += added;
        NotifyIfChanged(oldScore);
        RewardAdded?.Invoke(kind, added);
        return true;
    }

    public void EndRun() {
        if (!hasStarted || isRunEnded) {
            return;
        }
        isRunEnded = true;
        SampleHeight();
    }

    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("score values: points per meter & points per reward")]
    private ScoreConfig scoreConfig;

    [SerializeField]
    [Tooltip("monkey; height source")]
    private Transform player;

    // MonoBehaviour Lifecycle  ################################################
    private void Awake() {
        // Inspector Assignment Guard  -----------------------------------------
        if (scoreConfig == null) {
            Debug.LogError(
                "ScoreManager:\tmust assign Inspector Field: scoreConfig",
                this);
        }
        if (player == null) {
            Debug.LogError(
                "ScoreManager:\tmust assign Inspector Field: player", this);
        }
        if (I != null && I != this) {
            enabled = false;
            Destroy(this);
            return;
        }
        if (scoreConfig == null || player == null) {
            enabled = false;
            return;
        }
        I = this;
    }

    // reads the score config, notes the start height, zeroes score and
    // highest climb
    private void Start() {
        pointsPerMeter = scoreConfig.PointsPerMeter;
        unitsPerMeter = scoreConfig.UnitsPerMeter;
        highestClimbedUnits = 0d;
        DistanceScore = 0;
        RewardScore = 0;
        BananaCollectedCount = 0;
        CoconutCollectedCount = 0;
        PineappleCollectedCount = 0;
        Array.Clear(rewardScoreByKind, 0, rewardScoreByKind.Length);
        leapController = FindFirstObjectByType<PineappleLeapController>();
        if (leapController != null) {
            leapController.Begun += OnPineappleLeapBegun;
        }
        coconutManager = CoconutManager.I;
        if (coconutManager != null) {
            coconutManager.Frozen += OnCobraFrozen;
        }
        markerSystem = FindFirstObjectByType<HeightMarkerSystem>();
        if (markerSystem != null) {
            markerSystem.MarkerReached += OnMarkerReached;
        }
        webStruggle = FindFirstObjectByType<SpiderWebStruggle>();
        if (webStruggle != null) {
            webStruggle.Escaped += OnWebEscaped;
        }
        cobraKing = CobraKingFightController.I;
        if (cobraKing != null) {
            cobraKing.FightEnded += OnCobraKingBeaten;
            cobraKing.JewelHit += OnCrownHit;
        }
        spiderKing = SpiderKingFightController.I;
        if (spiderKing != null) {
            spiderKing.FightEnded += OnSpiderKingBeaten;
            spiderKing.SpiderHit += OnSpiderHit;
            spiderKing.Parried += OnTailParried;
            spiderKing.DashDodged += OnDashDodged;
        }
        isRunEnded = RunController.I != null
            && RunController.I.State == GameState.Lost;
        hasStarted = true;
        ScoreChanged?.Invoke(TotalScore);
    }

    private void FixedUpdate() {
        if (CanScore) {
            SampleHeight();
        }
    }

    private void LateUpdate() {
        if (CanScore) {
            SampleHeight();
            GrantBossRewards();
        }
    }

    private void OnDestroy() {
        if (leapController != null) {
            leapController.Begun -= OnPineappleLeapBegun;
        }
        if (coconutManager != null) {
            coconutManager.Frozen -= OnCobraFrozen;
        }
        if (markerSystem != null) {
            markerSystem.MarkerReached -= OnMarkerReached;
        }
        if (webStruggle != null) {
            webStruggle.Escaped -= OnWebEscaped;
        }
        if (cobraKing != null) {
            cobraKing.FightEnded -= OnCobraKingBeaten;
            cobraKing.JewelHit -= OnCrownHit;
        }
        if (spiderKing != null) {
            spiderKing.FightEnded -= OnSpiderKingBeaten;
            spiderKing.SpiderHit -= OnSpiderHit;
            spiderKing.Parried -= OnTailParried;
            spiderKing.DashDodged -= OnDashDodged;
        }
        if (I == this) {
            I = null;
        }
    }

    // private members  ########################################################
    private readonly long[] rewardScoreByKind =
        new long[Enum.GetValues(typeof(RewardKind)).Length];
    private bool hasStarted;
    private bool isRunEnded;
    private double highestClimbedUnits;
    private double unitsPerMeter = 1d;
    private int pointsPerMeter;
    private PineappleLeapController leapController;
    private CoconutManager coconutManager;
    private HeightMarkerSystem markerSystem;
    private SpiderWebStruggle webStruggle;
    private CobraKingFightController cobraKing;
    private SpiderKingFightController spiderKing;
    // beaten kings whose points wait for LateUpdate
    private readonly List<float> pendingBossScales = new List<float>();
    private readonly List<RewardKind> pendingBossRewards =
        new List<RewardKind>();

    // private methods  ########################################################
    // each pineapple grab starts 1 leap
    private void OnPineappleLeapBegun() {
        if (hasStarted && !isRunEnded) {
            PineappleCollectedCount++;
            AddReward(RewardKind.Pineapple);
        }
    }

    // a coconut froze the great cobra
    private void OnCobraFrozen(float _) {
        AddReward(RewardKind.CobraFreeze);
    }

    // the marker system already raises this once per new, higher marker
    private void OnMarkerReached(int _) {
        AddReward(RewardKind.HeightMarker);
    }

    private void OnWebEscaped() {
        AddReward(RewardKind.WebEscape);
    }

    // a king's FightEnded is raised only once it is beaten & its reward
    // taken, every fight of the hardcore run's rush included; the points wait
    // for LateUpdate, since CanScore is false while time is frozen & a reward
    // given then would be lost
    // the points scale w/ the Loop just beaten, read now, b4 a hardcore rush
    // arms the next one
    private void OnCobraKingBeaten() {
        pendingBossRewards.Add(RewardKind.CobraKingDefeat);
        pendingBossScales.Add(cobraKing != null ? cobraKing.PointsScale : 1f);
    }

    private void OnSpiderKingBeaten() {
        pendingBossRewards.Add(RewardKind.SpiderKingDefeat);
        pendingBossScales.Add(spiderKing != null ? spiderKing.PointsScale : 1f);
    }

    // boss hits, parries & dodges scale w/ the live king's Loop, as defeat
    // points do; a parry freezes time, so the points are paid once it returns
    private void OnCrownHit() {
        QueueBossReward(
            RewardKind.CrownHit,
            cobraKing != null ? cobraKing.PointsScale : 1f);
    }

    private void OnSpiderHit() {
        QueueBossReward(RewardKind.SpiderHit, SpiderPointsScale());
    }

    private void OnTailParried() {
        QueueBossReward(RewardKind.TailParry, SpiderPointsScale());
    }

    private void OnDashDodged() {
        QueueBossReward(RewardKind.DashDodge, SpiderPointsScale());
    }

    private float SpiderPointsScale() {
        return spiderKing != null ? spiderKing.PointsScale : 1f;
    }

    private void QueueBossReward(RewardKind kind, float scale) {
        pendingBossRewards.Add(kind);
        pendingBossScales.Add(scale);
    }

    private void GrantBossRewards() {
        for (int i = 0; i < pendingBossRewards.Count; i++) {
            AddReward(pendingBossRewards[i], pendingBossScales[i]);
        }
        pendingBossRewards.Clear();
        pendingBossScales.Clear();
    }

    // config points of a reward, times the caller's scale & the mode scale
    private long ScaledPoints(RewardKind kind, float scale) {
        return (long)Mathf.FloorToInt(
            scoreConfig.PointsFor(kind) * scale * ModeScale
                * HardcoreBuffs.ScoreScale);
    }

    private void SampleHeight() {
        if (RampedDifficultyManager.I == null) {
            return;
        }
        double climbedUnits =
            RampedDifficultyManager.I.CurrentPlayerClimbedYDistance;
        // an invalid value, or no new highest height, scores nothing
        if (double.IsNaN(climbedUnits) || double.IsInfinity(climbedUnits)
            || climbedUnits <= highestClimbedUnits) {
            return;
        }

        long oldScore = TotalScore;
        highestClimbedUnits = climbedUnits;
        double points = Math.Floor(
            Math.Floor(HighestClimbedMeters) * pointsPerMeter * ModeScale);
        //高度分 = 最高爬升米数向下取整 × 每米分值
        long available = long.MaxValue - RewardScore;
        DistanceScore = points >= available ? available : (long)points;
        NotifyIfChanged(oldScore);
    }

    private void NotifyIfChanged(long oldScore) {
        if (TotalScore != oldScore) {
            ScoreChanged?.Invoke(TotalScore);
        }//通知 UI
    }
}
