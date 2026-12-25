namespace SharedStackDuel.Core;

/// <summary>How a duel ended.</summary>
/// <param name="Winner">Who has more points after the bonus; the survivor wins a tie.</param>
/// <param name="Survivor">The rival of whoever landed above the top.</param>
/// <param name="Bonus">Points the survivor received, already in the numbers below.</param>
/// <param name="Rounds">Round in which it ended.</param>
/// <param name="Seconds">Playing time.</param>
/// <param name="One">Numbers of player one.</param>
/// <param name="Two">Numbers of player two.</param>
public sealed record DuelResult(Side Winner, Side Survivor, int Bonus, int Rounds, float Seconds, PlayerStats One, PlayerStats Two)
{
    /// <summary>Numbers of a rival.</summary>
    /// <param name="side">Which one.</param>
    public PlayerStats StatsOf(Side side) => side == Side.One ? One : Two;
}
