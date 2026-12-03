/// <summary>
/// One lose-screen row: a name, a score, and whether it is this run's
/// player. Rows come from the online board or the personal-best row.
/// </summary>
public readonly struct LeaderboardEntry {
    // Public Members  #########################################################
    public readonly string Name;
    public readonly long Score;
    public readonly bool IsPlayer;
    internal readonly int Order;

    public LeaderboardEntry(
        string name, long score, bool isPlayer, int order
    ) {
        Name = name;
        Score = score;
        IsPlayer = isPlayer;
        Order = order;
    }
}
