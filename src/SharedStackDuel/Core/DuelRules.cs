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
    public int BoardHeight { get; init; } = 10;

    /// <summary>Shapes that fall.</summary>
    public PieceSetId Pieces { get; init; } = PieceSetId.Standard;

    /// <summary>Seconds a piece takes to fall one row in the first round.</summary>
    public float StartSecondsPerRow { get; init; } = 0.45f;

    /// <summary>Each round multiplies the fall time by this: 0.84 is 16% less time per round.</summary>
    public float SpeedUpPerRound { get; init; } = 0.84f;

    /// <summary>The fall time never goes below this.</summary>
    public float MinSecondsPerRow { get; init; } = 0.03f;

    /// <summary>
    /// Seconds per row above the top edge while the stack is close to it. It does not shrink
    /// with the rounds: with a tower in the middle there must always be time to steer around
    /// it, or building one would beat every slower rival.
    /// </summary>
    public float DangerAirSecondsPerRow { get; init; } = 0.6f;

    /// <summary>Seconds a landed piece can still slide in the first round.</summary>
    public float StartLandingSeconds { get; init; } = 0.5f;

    /// <summary>The landing time shrinks with the speed, but never below this.</summary>
    public float MinLandingSeconds { get; init; } = 0.16f;

    /// <summary>How many times moving a landed piece restarts its landing time. A limit, or a player could stall forever.</summary>
    public int MaxLandingResets { get; init; } = 6;

    /// <summary>Upcoming pieces each player sees of their own, never of the rival (0 hides them all).</summary>
    public int PreviewCount { get; init; } = 2;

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

    /// <summary>Seconds per row above the top edge.</summary>
    /// <param name="round">Round number, starting at 1.</param>
    /// <param name="inDanger">True while the stack is close to the top.</param>
    public float SecondsPerAirRow(int round, bool inDanger) =>
        inDanger ? MathF.Max(DangerAirSecondsPerRow, SecondsPerRow(round)) : SecondsPerRow(round);

    /// <summary>How many rows a piece falls by itself in some time, first through the air and then inside the board.</summary>
    /// <param name="round">Round number, starting at 1.</param>
    /// <param name="inDanger">True while the stack is close to the top.</param>
    /// <param name="seconds">Time.</param>
    /// <param name="airRows">Rows it still has to fall to have a block inside the board.</param>
    public int RowsFallen(int round, bool inDanger, float seconds, int airRows)
    {
        var airRow = SecondsPerAirRow(round, inDanger);
        var secondsInAir = airRows * airRow;
        return seconds < secondsInAir
            ? (int)(seconds / airRow)
            : airRows + (int)((seconds - secondsInAir) / SecondsPerRow(round));
    }

    /// <summary>Landing time in a round. It shrinks at half the pace of the fall, so control fades later than calm.</summary>
    /// <param name="round">Round number, starting at 1.</param>
    public float LandingSeconds(int round) =>
        MathF.Max(MinLandingSeconds, StartLandingSeconds * MathF.Pow(SpeedUpPerRound, (round - 1) * 0.5f));
}
