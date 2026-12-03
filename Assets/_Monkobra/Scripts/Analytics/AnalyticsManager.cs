using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The data collection half of analytics: observes the game, stamps every
/// event, samples height and stamina, and opens and closes the runs of a
/// session. What it collects is <see cref="SessionData"/>; what its report
/// shows is <see cref="MonkobraReport"/>, where it is saved is
/// <see cref="AnalyticsSessionFile"/>, and how it reaches the cloud is
/// <see cref="AnalyticsUploader"/>. It also holds the gate of both online
/// features, cloud upload and the online leaderboard: a release build gets
/// them, a development build and the Editor only w/ their force box ticked.
/// <para>
/// A session is one game launch, and every run adds one entry. Scene restarts
/// keep the same session.
/// </para>
/// <para>
/// A component of the <see cref="GameController"/> prefab, which keeps it
/// across scene loads and destroys each duplicate before it wakes.
/// </para>
/// </summary>
[DefaultExecutionOrder(-990)]
[RequireComponent(typeof(GameController))]
public class AnalyticsManager: MonoBehaviour {
    // Public Members  #########################################################
    public static AnalyticsManager I {
        get; private set;
    }

    /// <summary>
    /// full path of the current session file, empty until one opens
    /// </summary>
    public string SessionFilePath {
        get {
            return file.FilePath;
        }
    }

    /// <summary>
    /// runs recorded in the current session
    /// </summary>
    public int RunCount {
        get {
            return session.Runs.Count;
        }
    }

    /// <summary>
    /// if this launch may upload runs: a release build, or forced
    /// </summary>
    public bool IsCloudUploadAllowed {
        get {
            return IsReleaseBuild || forceCloudUpload;
        }
    }

    /// <summary>
    /// if this launch may use the online leaderboard: a release build, or
    /// forced
    /// </summary>
    public bool IsOnlineLeaderboardAllowed {
        get {
            return IsReleaseBuild || forceOnlineLeaderboard;
        }
    }

    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("shared analytics tuning")]
    private AnalyticsConfig config;

    [SerializeField]
    [Tooltip("Firebase project the runs are uploaded to")]
    private FirebaseConfig firebaseConfig;

    [SerializeField]
    [Tooltip("whether the Editor and a development build upload runs too, a "
        + "release build always does")]
    private bool forceCloudUpload;

    [SerializeField]
    [Tooltip("whether the Editor and a development build use the online "
        + "leaderboard too, a release build always does")]
    private bool forceOnlineLeaderboard;

    // MonoBehaviour Lifecycle  ################################################
    private void Awake() {
        // GameController destroys a duplicate before this runs; kept as a guard
        if (I != null && I != this) {
            return;
        }

        // Inspector Assignment Guard  -----------------------------------------
        if (config == null) {
            Debug.LogWarning(
                "Analytics:\tmust assign Inspector Field: config, "
                + "using defaults", this);
        }
        if (firebaseConfig == null) {
            Debug.LogWarning(
                "Analytics:\tmust assign Inspector Field: firebaseConfig, "
                + "nothing uploads", this);
        }

        I = this;
        if (config == null) {
            config = ScriptableObject.CreateInstance<AnalyticsConfig>();
        }
        // w/o an uploader nothing leaves the machine
        if (
            firebaseConfig != null
            && firebaseConfig.HasProject
            && IsCloudUploadAllowed
        ) {
            uploader = new AnalyticsUploader(firebaseConfig);
        }
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneNames.Loading += OnSceneLoading;
        // static event, webs spawn at runtime so none can be looked up here
        SpiderWebTrap.Encountered += OnWebEncountered;
        StartNewSession();
    }

    // the first scene is observed once every Awake ran, as this object is no
    // longer on the RunController, so the singletons are not set in Awake
    private void Start() {
        if (I != this) {
            return;
        }

        ObserveScene(SceneManager.GetActiveScene());
        // a run already live when observing began, eg a dev scene
        if (observedGame != null && observedGame.IsRunLive
            && currentRun == null) {
            OpenRun(observedGame.IsInStartingZone);
        }
    }

    private void Update() {
        if (
            currentRun != null
            && observedGame != null
            && observedGame.IsRunLive
        ) {
            if (Time.time >= nextSampleTime) {
                AddSample();
                nextSampleTime = Time.time + config.SampleIntervalS;
            }
            if (
                config.AutosaveIntervalS > 0f
                && Time.time >= nextAutosaveTime
            ) {
                SaveSession();
            }
            if (Time.time >= nextUploadTime) {
                UploadRun(currentRun);
            }
        }
    }

    // covers Play mode stop in the Editor
    private void OnApplicationQuit() {
        CloseRun(RunStatus.Interrupted);
    }

    private void OnApplicationPause(bool isPaused) {
        if (isPaused) {
            CloseRun(RunStatus.Interrupted);
        }
    }

    private void OnDestroy() {
        if (I != this) {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneNames.Loading -= OnSceneLoading;
        SpiderWebTrap.Encountered -= OnWebEncountered;
        Observe(null, null, null, null, null, null, null);
        I = null;
    }

    // Event Handlers  #########################################################
    // a run cut by a load ends here, while its scene still holds the score
    private void OnSceneLoading() {
        CloseRun(RunStatus.Interrupted);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        // a load that skipped SceneNames.Load still closes the open run
        CloseRun(RunStatus.Interrupted);
        // each load builds fresh instances of every observed subject; a menu
        // scene has none, so nothing is observed there
        ObserveScene(scene);
    }

    private void OnGameStateChanged(GameState state) {
        if (state == GameState.StartingZone) {
            // the run goes live here: the zone's fruit, webs & height count
            OpenRun(true);
        } else if (state == GameState.Playing) {
            if (currentRun == null) {
                // no starting zone, e.g. a dev scene that starts playing
                OpenRun(false);
            } else if (currentRun.StartedInZone && !currentRun.HasZoneExit) {
                currentRun.ZoneExit = CreateStamp();
                currentRun.HasZoneExit = true;
                SaveSession();
            }
        } else if (state == GameState.Lost) {
            CloseRun(RunStatus.Lost);
        } else if (state == GameState.Won) {
            CloseRun(RunStatus.Won);
        }
    }

    // one line per source: the metric channel does the stamping & saving
    private void OnBananaCollected() {
        RecordEvent(AnalyticsMetric.Banana);
    }

    private void OnCoconutCollected() {
        RecordEvent(AnalyticsMetric.Coconut);
    }

    // only the rewards that have a metric of their own are stamped here
    private void OnRewardAdded(RewardKind kind, long _) {
        if (kind == RewardKind.HeightMarker) {
            RecordEvent(AnalyticsMetric.HeightMarker);
        } else if (kind == RewardKind.WebEscape) {
            RecordEvent(AnalyticsMetric.WebEscape);
        }
    }

    private void OnCoconutUsed() {
        RecordEvent(AnalyticsMetric.CoconutUsed);
    }

    private void OnWebEncountered(SpiderWebTrap _) {
        RecordEvent(AnalyticsMetric.Web);
    }

    private void OnBranchHit(Collider _) {
        RecordEvent(AnalyticsMetric.Branch);
    }

    // a leap counts at its start, not its end
    private void OnLeapChanged(bool isLeaping) {
        if (isLeaping) {
            RecordEvent(AnalyticsMetric.PineappleLeap);
        }
    }

    private void OnRoughBarkTouched() {
        RecordEvent(AnalyticsMetric.RoughBark);
    }

    // freezes from a coconut & from the gold armor both arrive here
    private void OnCobraFrozen(float _) {
        RecordEvent(AnalyticsMetric.CobraFreeze);
    }

    // a pause counts, a resume does not
    private void OnPauseChanged(bool isPaused) {
        if (isPaused) {
            RecordEvent(AnalyticsMetric.Pause);
        }
    }

    private void OnBossFightStarted() {
        RecordEvent(AnalyticsMetric.BossFight);
    }

    private void OnBossArmorAbsorbed() {
        RecordEvent(AnalyticsMetric.BossArmorSaved);
    }

    private void OnBossRevived() {
        RecordEvent(AnalyticsMetric.BossRevive);
    }

    private void OnSpiderFightStarted() {
        RecordEvent(AnalyticsMetric.SpiderFight);
    }

    private void OnSpiderRevived() {
        RecordEvent(AnalyticsMetric.SpiderRevive);
    }

    // the spider's FightEnded is raised once its reward is taken, ie a win
    private void OnSpiderWon() {
        RecordEvent(AnalyticsMetric.SpiderWin);
    }

    // private members  ########################################################
    // neither the Editor nor a Development Build
    private static bool IsReleaseBuild {
        get {
            return !Application.isEditor && !Debug.isDebugBuild;
        }
    }

    private readonly AnalyticsSessionFile file = new AnalyticsSessionFile();
    private SessionData session = new SessionData();
    // run being played, null b/t a game over and the next start
    private RunData currentRun;
    private float nextSampleTime;
    private float nextAutosaveTime;
    private float nextUploadTime;
    // null while this launch uploads nothing
    private AnalyticsUploader uploader;

    // cached references  ------------------------------------------------------
    private RunController observedGame;
    private ScoreManager observedScore;
    private HitBranchSensor observedBranch;
    private CoconutManager observedCoconuts;
    private MonkeyController observedMonkey;
    private CobraKingFightController observedBoss;
    private SpiderKingFightController observedSpider;

    // private methods  ########################################################
    // opens the session of this launch & its file
    private void StartNewSession() {
        DateTime now = DateTime.Now;
        session = new SessionData {
            StartClock = now,
            Title = now.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture
            ),
            AppVersion = Application.version
        };

        if (!file.Open(now)) {
            return;
        }
        if (!SaveSession()) {
            file.Close();
            return;
        }

        if (Debug.isDebugBuild) {
            Debug.Log("Analytics:\tsession opened " + SessionFilePath);
        }
    }

    // observes the subjects of <scene> only: right after a load the old
    // scene's objects still exist
    private void ObserveScene(Scene scene) {
        Observe(
            InScene(RunController.I, scene),
            InScene(ScoreManager.I, scene),
            InScene(HitBranchSensor.I, scene),
            InScene(CoconutManager.I, scene),
            InScene(MonkeyController.I, scene),
            InScene(CobraKingFightController.I, scene),
            InScene(SpiderKingFightController.I, scene)
        );
    }

    private static T InScene<T>(T subject, Scene scene) where T: Component {
        return subject != null && subject.gameObject.scene == scene
            ? subject
            : null;
    }

    private void Observe(
        RunController game,
        ScoreManager score,
        HitBranchSensor branch,
        CoconutManager coconuts,
        MonkeyController monkey,
        CobraKingFightController boss,
        SpiderKingFightController spider
    ) {
        if (observedGame != null) {
            observedGame.StateChanged -= OnGameStateChanged;
            observedGame.LeapChanged -= OnLeapChanged;
            observedGame.PauseChanged -= OnPauseChanged;
        }
        if (observedMonkey != null) {
            observedMonkey.RoughBarkTouched -= OnRoughBarkTouched;
        }
        if (observedBoss != null) {
            observedBoss.FightStarted -= OnBossFightStarted;
            observedBoss.ArmorAbsorbed -= OnBossArmorAbsorbed;
            observedBoss.Revived -= OnBossRevived;
        }
        if (observedSpider != null) {
            observedSpider.FightStarted -= OnSpiderFightStarted;
            observedSpider.Revived -= OnSpiderRevived;
            observedSpider.FightEnded -= OnSpiderWon;
        }
        if (observedScore != null) {
            observedScore.BananaCollected -= OnBananaCollected;
            observedScore.RewardAdded -= OnRewardAdded;
        }
        if (observedBranch != null) {
            observedBranch.BranchHit -= OnBranchHit;
        }
        if (observedCoconuts != null) {
            observedCoconuts.Collected -= OnCoconutCollected;
            observedCoconuts.Used -= OnCoconutUsed;
            observedCoconuts.Frozen -= OnCobraFrozen;
        }

        observedGame = game;
        observedScore = score;
        observedBranch = branch;
        observedCoconuts = coconuts;
        observedMonkey = monkey;
        observedBoss = boss;
        observedSpider = spider;

        if (observedGame != null) {
            observedGame.StateChanged += OnGameStateChanged;
            observedGame.LeapChanged += OnLeapChanged;
            observedGame.PauseChanged += OnPauseChanged;
        }
        if (observedMonkey != null) {
            observedMonkey.RoughBarkTouched += OnRoughBarkTouched;
        }
        if (observedBoss != null) {
            observedBoss.FightStarted += OnBossFightStarted;
            observedBoss.ArmorAbsorbed += OnBossArmorAbsorbed;
            observedBoss.Revived += OnBossRevived;
        }
        if (observedSpider != null) {
            observedSpider.FightStarted += OnSpiderFightStarted;
            observedSpider.Revived += OnSpiderRevived;
            observedSpider.FightEnded += OnSpiderWon;
        }
        if (observedScore != null) {
            observedScore.BananaCollected += OnBananaCollected;
            observedScore.RewardAdded += OnRewardAdded;
        }
        if (observedBranch != null) {
            observedBranch.BranchHit += OnBranchHit;
        }
        if (observedCoconuts != null) {
            observedCoconuts.Collected += OnCoconutCollected;
            observedCoconuts.Used += OnCoconutUsed;
            observedCoconuts.Frozen += OnCobraFrozen;
        }
    }

    // the one way an event enters a run: stamps it, ignored b/t runs, saves
    private void RecordEvent(AnalyticsMetric metric) {
        if (currentRun == null) {
            return;
        }

        currentRun.GetEvents(metric).Add(CreateStamp());
        SaveSession();
    }

    // opens a run, an old one never closed belongs to a reloaded scene
    private void OpenRun(bool isInZone) {
        CloseRun(RunStatus.Interrupted);
        currentRun = new RunData {
            StartTime = Time.time,
            StartClock = DateTime.Now,
            StartedInZone = isInZone,
            Mode = GameController.I != null
                ? GameController.I.Mode : RunMode.Full
        };
        AddSample();
        // the bar is gone from a menu scene, the chart then keeps its default
        StaminaBarController bar = StaminaBarController.I;
        if (bar != null) {
            currentRun.MaxStamina = bar.MaxStamina;
        }
        nextSampleTime = Time.time + config.SampleIntervalS;
        session.Runs.Add(currentRun);
        SaveSession();
        UploadRun(currentRun);
    }

    // snapshot of the moment and the height climbed above the run start
    private static EventStamp CreateStamp() {
        RampedDifficultyManager ramp = RampedDifficultyManager.I;
        return new EventStamp(
            DateTime.Now,
            ramp != null ? ramp.CurrentPlayerClimbedYDistance : 0f
        );
    }

    // records height & the stamina bar now, stamina reads 0 w/o a bar in the
    // scene
    private void AddSample() {
        if (currentRun == null) {
            return;
        }

        StaminaBarController bar = StaminaBarController.I;
        currentRun.Samples.Add(new RunSample(
            Time.time - currentRun.StartTime,
            CreateStamp().Height,
            bar != null ? bar.CurrentStamina : 0f
        ));
    }

    // whether the whole session was written to its file; any save, event or
    // timed, restarts the timed save countdown
    private bool SaveSession() {
        nextAutosaveTime = Time.time + config.AutosaveIntervalS;
        return file.Save(session);
    }

    // queues the run for the cloud as it stands, & restarts the timed upload
    // countdown
    private void UploadRun(RunData run) {
        nextUploadTime = Time.time + config.UploadIntervalS;
        uploader?.Upload(session, run, DateTime.Now);
    }

    // closes the open run w/ status & saves, the run joined the session at its
    // start; death cause is inferred only for a lost run
    private void CloseRun(RunStatus status) {
        // no file check: a web run has none, yet still ends & uploads
        if (currentRun == null) {
            return;
        }

        RunData run = currentRun;
        currentRun = null;

        // where & why the run ended, as opposed to the highest point reached
        run.End = CreateStamp();
        if (status == RunStatus.Lost) {
            run.Cause = DeathCauseResolver.Resolve(
                run,
                run.End.Clock,
                config.DeathCauseWindowS
            );
        }
        run.Status = status;
        run.DurationS = Time.time - run.StartTime;
        run.HighestHeight = RampedDifficultyManager.I != null
            ? Mathf.Max(
                0f,
                RampedDifficultyManager.I.HighestPlayerClimbedYDistance
            )
            : 0f;
        ScoreManager scoreMgr = ScoreManager.I;
        run.TotalScore = scoreMgr != null ? scoreMgr.TotalScore : 0;
        run.HeightScore = scoreMgr != null ? scoreMgr.DistanceScore : 0;
        run.RewardScore = scoreMgr != null ? scoreMgr.RewardScore : 0;
        foreach (RewardKind kind
            in System.Enum.GetValues(typeof(RewardKind))) {
            run.RewardScoreByKind[(int)kind] =
                scoreMgr != null ? scoreMgr.RewardScoreOf(kind) : 0;
        }

        // the end sample needs the run to stay current for a moment
        currentRun = run;
        AddSample();
        currentRun = null;

        SaveSession();
        if (Debug.isDebugBuild) {
            Debug.Log("Analytics:\trun " + RunCount + " " + status);
        }
        UploadRun(run);
    }
}
