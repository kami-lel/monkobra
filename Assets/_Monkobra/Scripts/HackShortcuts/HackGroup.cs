/// <summary>
/// the kind a hack key belongs to; the on-screen help lists the keys under one
/// heading per group, in the order of the config entries
/// </summary>
public enum HackGroup {
    // the config asset stores these values: 2 (analytics) is retired
    /// <summary>toggles that bend the rules of a run</summary>
    Cheats = 0,

    /// <summary>keys that edit saved progress</summary>
    Progress = 1,

    /// <summary>keys that spawn an object above the monkey</summary>
    Spawn = 3,

    /// <summary>the key that turns the hack layer on or off</summary>
    Switch = 4,
}
