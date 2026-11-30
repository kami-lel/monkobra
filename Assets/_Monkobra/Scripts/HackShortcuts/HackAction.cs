/// <summary>
/// a dev/hack action bound to a key by <see cref="HackShortcutConfig"/>
/// </summary>
public enum HackAction {
    // the values are the ones the config asset stores, so they stay fixed
    // whatever the declaration order: 3 belonged to the boss jump key,
    // removed for the boss dev scenes, never reuse it
    /// <summary>toggles <see cref="RunController.CobraNoClip"/></summary>
    NoClip,

    /// <summary>toggles <see cref="StaminaBarController.IsMaxStamina"/>: the
    /// stamina bar stays at max</summary>
    MaxStamina,

    /// <summary>toggles <see cref="MonkeyController.IsSpeedBuff"/>: all monkey
    /// movement runs at 5 times its normal speed</summary>
    SpeedBuff,

    /// <summary>flips the Hardcore unlock on the level selection: unlocks
    /// it while locked, locks it again (<see cref="ProgressStore"/>) while
    /// unlocked; it replaced the Editor menu Monkobra/Progress</summary>
    ToggleHardcoreLock = 13,

    /// <summary>teleports the monkey to just below the Spider King's
    /// trigger height, the Cobra King counted as beaten (its armor worn), in
    /// the normal run; back w/ its old value</summary>
    SpiderJump = 12,

    /// <summary>downloads the analytics session report in the browser</summary>
    DownloadReport = 8,

    /// <summary>closes the analytics session and opens a new file</summary>
    RestartSession = 9,

    /// <summary>saves a mock analytics session file, for layout checks
    /// </summary>
    MockSession = 10,

    /// <summary>spawns a pineapple branch above the monkey</summary>
    SpawnPineapple = 4,

    /// <summary>spawns a branch bearing a coconut above the monkey, to test
    /// the cobra freeze w/o climbing to the coconuts</summary>
    SpawnCoconut = 5,

    /// <summary>hangs a dormant falling cobra above the monkey</summary>
    SpawnFallingCobra = 6,

    /// <summary>sticks a spider web on the trunk above the monkey</summary>
    SpawnSpiderWeb = 7,

    /// <summary>turns the hack layer on or off in a development build: the
    /// on-screen list of hack keys (<see cref="HackShortcutPanel"/>) and every
    /// other hack key, off when the game starts; never runs elsewhere
    /// </summary>
    ToggleHints = 11,
}
