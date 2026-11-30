using UnityEngine;

/// <summary>
/// Watches what the run does over time for the achievements no single event
/// tells: the stamina hitting 0, a loss in the first seconds, a pineapple
/// leap's hazards passed & a boss fight's peace w/o an attack. Made on
/// demand, one per scene; it only reads, never changes the run.
/// </summary>
public class AchievementTracker: MonoBehaviour {
    // Public Methods  #########################################################
    /// <returns>the scene's tracker, made if none</returns>
    public static AchievementTracker Ensure() {
        if (instance == null) {
            instance = new GameObject("AchievementTracker")
                .AddComponent<AchievementTracker>();
        }
        return instance;
    }

    /// <summary>The monkey attacked, or a fight began: the peace starts over.
    /// </summary>
    public void ResetPeace() {
        peaceS = 0f;
    }

    // MonoBehaviour Lifecycle  ################################################
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded +=
            (scene, mode) => Ensure();
        Ensure();
    }

    private void OnDestroy() {
        if (instance == this) {
            instance = null;
        }
    }

    private void Update() {
        RunController run = RunController.I;
        if (run == null) {
            return;
        }
        UpdateRunStart(run);
        UpdateStamina(run);
        UpdateLeap(run);
        UpdatePeace();
    }

    // private members  ########################################################
    // a loss this soon after the run starts; s
    private const float SNACK_S = 10f;
    // a boss fight w/o an attack for this long; s
    private const float PEACE_S = 60f;
    // hazards a leap must pass
    private const int LEAP_HAZARDS = 3;

    private static AchievementTracker instance;

    private float runStartTime = -1f;
    private GameState lastState;
    private bool wasLeaping;
    private float leapStartY;
    private float peaceS;
    private bool wasFightOn;

    // the run's start, & a loss to the great cobra soon after it
    private void UpdateRunStart(RunController run) {
        GameState state = run.State;
        if (state == lastState) {
            return;
        }
        bool isLive = state == GameState.StartingZone
            || state == GameState.Playing;
        if (isLive && runStartTime < 0f) {
            runStartTime = Time.time;
        }
        if (state == GameState.Lost && runStartTime >= 0f
            && Time.time - runStartTime <= SNACK_S
            && !HardcoreBossRush.IsFightOn) {
            Achievements.Unlock(AchievementId.SnackTime);
        }
        lastState = state;
    }

    // the stamina at 0 on the real climb (the starting zone starts low)
    private void UpdateStamina(RunController run) {
        StaminaBarController stamina = StaminaBarController.I;
        if (stamina != null && run.State == GameState.Playing
            && stamina.MaxStamina > 0f && stamina.CurrentStamina <= 0f) {
            Achievements.Unlock(AchievementId.RunningOnEmpty);
        }
    }

    // a leap's start & end height; at its end the hazards b/t them count
    private void UpdateLeap(RunController run) {
        MonkeyController monkey = MonkeyController.I;
        bool isLeaping = run.IsLeaping && run.State == GameState.Playing
            && !HardcoreBossRush.IsFightOn;
        if (isLeaping && !wasLeaping && monkey != null) {
            leapStartY = monkey.transform.position.y;
        }
        if (!isLeaping && wasLeaping && monkey != null) {
            int passed = CountHazards(leapStartY,
                monkey.transform.position.y);
            if (passed >= LEAP_HAZARDS) {
                Achievements.Unlock(AchievementId.PineappleRocket);
            }
        }
        wasLeaping = isLeaping;
    }

    // the hazards w/ their height b/t the two: branches, webs, falling
    // snakes & rough bark
    private static int CountHazards(float fromY, float toY) {
        float low = Mathf.Min(fromY, toY);
        float high = Mathf.Max(fromY, toY);
        int count = 0;
        foreach (BranchController branch in
            FindObjectsByType<BranchController>(FindObjectsSortMode.None)) {
            count += IsIn(branch.transform, low, high) ? 1 : 0;
        }
        foreach (SpiderWebTrap web in
            FindObjectsByType<SpiderWebTrap>(FindObjectsSortMode.None)) {
            count += IsIn(web.transform, low, high) ? 1 : 0;
        }
        foreach (FallingCobraController snake in
            FindObjectsByType<FallingCobraController>(
                FindObjectsSortMode.None)) {
            count += IsIn(snake.transform, low, high) ? 1 : 0;
        }
        foreach (RoughBarkZone bark in
            FindObjectsByType<RoughBarkZone>(FindObjectsSortMode.None)) {
            count += IsIn(bark.transform, low, high) ? 1 : 0;
        }
        return count;
    }

    private static bool IsIn(Transform thing, float low, float high) {
        float y = thing.position.y;
        return thing.gameObject.activeInHierarchy && y > low && y < high;
    }

    // a boss fight's time w/o an attack, while time runs
    private void UpdatePeace() {
        bool isFightOn = HardcoreBossRush.IsFightOn;
        if (isFightOn != wasFightOn) {
            peaceS = 0f;
            wasFightOn = isFightOn;
        }
        if (!isFightOn || Time.timeScale <= 0f) {
            return;
        }
        peaceS += Time.deltaTime;
        if (peaceS >= PEACE_S) {
            Achievements.Unlock(AchievementId.Pacifist);
        }
    }
}
