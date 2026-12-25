using System;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core;

/// <summary>
/// Every number that shapes a duel. Career stages and the quick duel start from the defaults
/// and change a few values with <c>with</c>: a new variant is new data, not a new <c>if</c>.
/// </summary>
public sealed record DuelRules
{
    /// <summary>Columns of the board.</summary>
    public int BoardWidth { get; init; } = 12;

    /// <summary>Rows of the board.</summary>
    public int BoardHeight { get; init; } = 12;

    /// <summary>Shapes that fall.</summary>
    public PieceSetId Pieces { get; init; } = PieceSetId.Standard;

    /// <summary>Seconds a piece takes to fall one row in the first round.</summary>
    public float StartSecondsPerRow { get; init; } = 0.45f;

    /// <summary>Each round multiplies the fall time by this: 0.87 is 13% less time per round.</summary>
    public float SpeedUpPerRound { get; init; } = 0.87f;

    /// <summary>The fall time never goes below this.</summary>
    public float MinSecondsPerRow { get; init; } = 0.03f;

    /// <summary>Seconds a landed piece can still slide in the first round.</summary>
    public float StartLandingSeconds { get; init; } = 0.5f;

    /// <summary>The landing time shrinks with the speed, but never below this.</summary>
    public float MinLandingSeconds { get; init; } = 0.16f;

    /// <summary>How many times moving a landed piece restarts its landing time. A limit, or a player could stall forever.</summary>
    public int MaxLandingResets { get; init; } = 6;

    /// <summary>Upcoming pieces both players can see (0 hides them all).</summary>
    public int PreviewCount { get; init; } = 3;

    /// <summary>Rows of rubble already on the board when the duel starts.</summary>
    public int StartingRubbleRows { get; init; }

    /// <summary>Every this many rounds, a row of rubble pushes the stack up (0 = never).</summary>
    public int FloorRisesEveryRounds { get; init; }

    /// <summary>Points for the survivor when the rival lands above the top. The duel then goes to the higher score.</summary>
    public int SurvivorBonus { get; init; } = 300;

    /// <summary>True to show where the piece will land.</summary>
    public bool ShowLandingGuide { get; init; } = true;

    /// <summary>Seconds per row in a round, after every speed-up so far.</summary>
    /// <param name="round">Round number, starting at 1.</param>
    public float SecondsPerRow(int round) =>
        MathF.Max(MinSecondsPerRow, StartSecondsPerRow * MathF.Pow(SpeedUpPerRound, round - 1));

    /// <summary>Landing time in a round. It shrinks at half the pace of the fall, so control fades later than calm.</summary>
    /// <param name="round">Round number, starting at 1.</param>
    public float LandingSeconds(int round) =>
        MathF.Max(MinLandingSeconds, StartLandingSeconds * MathF.Pow(SpeedUpPerRound, (round - 1) * 0.5f));
}
