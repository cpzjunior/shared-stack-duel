using System;

namespace SharedStackDuel.Core;

/// <summary>
/// The score of a "best of" match. Simulations show no advantage in
/// starting, but the start still alternates from one duel to the next, so it also feels fair.
/// </summary>
public sealed class DuelMatch
{
    private readonly int[] _wins = new int[2];

    /// <summary>Creates a match.</summary>
    /// <param name="bestOf">Odd number of duels at most: 1, 3 or 5.</param>
    /// <param name="firstStarter">Who starts the first duel.</param>
    public DuelMatch(int bestOf, Side firstStarter = Side.One)
    {
        if (bestOf < 1 || bestOf % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bestOf), bestOf, "A match needs an odd number of duels.");
        }

        BestOf = bestOf;
        FirstStarter = firstStarter;
    }

    /// <summary>Who starts the first duel.</summary>
    public Side FirstStarter { get; }

    /// <summary>Most duels the match can have.</summary>
    public int BestOf { get; }

    /// <summary>Wins needed: more than half of the duels.</summary>
    public int WinsNeeded => BestOf / 2 + 1;

    /// <summary>Duels finished.</summary>
    public int DuelsPlayed => _wins[0] + _wins[1];

    /// <summary>Who starts the next duel.</summary>
    public Side NextStarter => DuelsPlayed % 2 == 0 ? FirstStarter : FirstStarter.Opponent();

    /// <summary>The winner of the match, or null while it is open.</summary>
    public Side? Winner =>
        WinsOf(Side.One) >= WinsNeeded ? Side.One :
        WinsOf(Side.Two) >= WinsNeeded ? Side.Two : null;

    /// <summary>Duels won by a rival.</summary>
    /// <param name="side">Which one.</param>
    public int WinsOf(Side side) => _wins[(int)side];

    /// <summary>Adds a finished duel.</summary>
    /// <param name="winner">Who won it.</param>
    public void Record(Side winner)
    {
        if (Winner is not null)
        {
            throw new InvalidOperationException("The match is already decided.");
        }

        _wins[(int)winner]++;
    }
}
