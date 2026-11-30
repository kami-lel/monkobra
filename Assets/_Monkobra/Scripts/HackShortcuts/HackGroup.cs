/// <summary>
/// the kind a hack key belongs to; the on-screen help lists the keys under one
/// heading per group, in the order of the config entries
/// </summary>
public enum HackGroup {
    /// <summary>toggles that bend the rules of a run</summary>
    Cheats,

    /// <summary>keys that edit saved progress</summary>
    Progress,

    /// <summary>keys of the analytics session</summary>
    Analytics,

    /// <summary>keys that spawn an object above the monkey</summary>
    Spawn,

    /// <summary>the key that turns the hack layer on or off</summary>
    Switch,
}
