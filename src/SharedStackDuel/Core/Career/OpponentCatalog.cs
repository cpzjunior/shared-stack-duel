using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core.Career;

/// <summary>
/// The career as data. The numbers were tuned with <c>BalanceSimulator</c>; the results are in
/// docs/04-career-and-balance.
/// </summary>
public static class OpponentCatalog
{
    /// <summary>Stars per rival: win, clear rows, win early.</summary>
    public const int StarsPerOpponent = 3;

    /// <summary>All rivals, in career order.</summary>
    public static IReadOnlyList<Opponent> All { get; } = new Opponent[]
    {
        // Small pieces, a slow start and a rival with very slow hands.
        new(
            OpponentId.Pip,
            new DuelRules { BoardWidth = 10, BoardHeight = 11, Pieces = PieceSetId.Small, StartSecondsPerRow = 0.9f, SpeedUpPerRound = 0.94f, StartLandingSeconds = 0.8f },
            new BotProfile(1.8f, 0.55f, 16f, 0.25f, 0f, false),
            LinesForStar: 3,
            RoundsForStar: 23),

        // The default rules: the duel as it was meant to be.
        new(
            OpponentId.Marla,
            new DuelRules { StartSecondsPerRow = 0.8f, SpeedUpPerRound = 0.92f },
            new BotProfile(1.5f, 0.46f, 10f, 0.18f, 0f, false),
            LinesForStar: 2,
            RoundsForStar: 18),

        // Four rows of rubble with one gap each: the duel starts almost a third of the way up.
        new(
            OpponentId.Dusty,
            new DuelRules { StartSecondsPerRow = 0.75f, SpeedUpPerRound = 0.92f, StartingRubbleRows = 4 },
            new BotProfile(1f, 0.28f, 8f, 0.14f, 0.1f, false),
            LinesForStar: 3,
            RoundsForStar: 18),

        // A narrow board, without the landing guide.
        new(
            OpponentId.Vera,
            new DuelRules { BoardWidth = 9, ShowLandingGuide = false },
            new BotProfile(0.75f, 0.22f, 5f, 0.1f, 0.2f, true),
            LinesForStar: 3,
            RoundsForStar: 18),

        // Fast from the start, and faster still every round.
        new(
            OpponentId.Bruno,
            new DuelRules { StartSecondsPerRow = 0.5f, SpeedUpPerRound = 0.87f, StartLandingSeconds = 0.45f },
            new BotProfile(0.62f, 0.19f, 4f, 0.08f, 0.2f, true),
            LinesForStar: 2,
            RoundsForStar: 15),

        // Nobody knows which piece comes next. She plays clean, so the duel is about nerves.
        new(
            OpponentId.Nyx,
            new DuelRules { PreviewCount = 0, StartingRubbleRows = 5, SpeedUpPerRound = 0.91f },
            new BotProfile(0.55f, 0.16f, 2f, 0.05f, 0f, true),
            LinesForStar: 4,
            RoundsForStar: 22),

        // Shapes of five blocks that never fit nicely.
        new(
            OpponentId.Otto,
            new DuelRules { Pieces = PieceSetId.Wild },
            new BotProfile(0.38f, 0.11f, 1.5f, 0.04f, 0.5f, true),
            LinesForStar: 2,
            RoundsForStar: 18),

        // The floor rises every three rounds, and she thinks about your next move.
        new(
            OpponentId.Keystone,
            new DuelRules { StartSecondsPerRow = 0.6f, SpeedUpPerRound = 0.89f, FloorRisesEveryRounds = 3 },
            new BotProfile(0.33f, 0.09f, 0.8f, 0.02f, 0.7f, true),
            LinesForStar: 2,
            RoundsForStar: 15),
    };

    /// <summary>Most stars a player can have.</summary>
    public static int MaxStars => All.Count * StarsPerOpponent;

    /// <summary>Returns a rival.</summary>
    /// <param name="id">Which one.</param>
    public static Opponent Get(OpponentId id) => All.First(opponent => opponent.Id == id);

    /// <summary>The rival after another one, or null after the champion.</summary>
    /// <param name="id">The current one.</param>
    public static OpponentId? Next(OpponentId id)
    {
        var index = (int)id + 1;
        return index < All.Count ? All[index].Id : null;
    }
}
