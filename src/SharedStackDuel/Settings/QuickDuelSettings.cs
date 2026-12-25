using System;
using System.Linq;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Settings;

/// <summary>Who sits on the other side in a quick duel.</summary>
public enum RivalKind
{
    /// <summary>Another person on the same computer.</summary>
    Human,

    /// <summary>A slow and careless computer.</summary>
    Easy,

    /// <summary>A decent computer.</summary>
    Medium,

    /// <summary>A fast computer that plays against you.</summary>
    Hard,
}

/// <summary>Speed of a quick duel.</summary>
public enum FallPace
{
    /// <summary>Slow start, slow growth.</summary>
    Relaxed,

    /// <summary>The default rules.</summary>
    Normal,

    /// <summary>Fast from the first piece.</summary>
    Frantic,
}

/// <summary>Size of the shared board in a quick duel.</summary>
public enum BoardSize
{
    /// <summary>9 x 14.</summary>
    Narrow,

    /// <summary>12 x 14.</summary>
    Standard,

    /// <summary>14 x 14.</summary>
    Wide,

    /// <summary>12 x 10: short duels.</summary>
    Low,
}

/// <summary>Choices of the quick duel screen, remembered between sessions.</summary>
public sealed class QuickDuelSettings
{
    /// <summary>Allowed match lengths.</summary>
    public static readonly int[] MatchLengths = { 1, 3, 5 };

    /// <summary>The rival.</summary>
    public RivalKind Rival { get; set; } = RivalKind.Easy;

    /// <summary>Speed.</summary>
    public FallPace Pace { get; set; } = FallPace.Normal;

    /// <summary>Board size.</summary>
    public BoardSize Board { get; set; } = BoardSize.Standard;

    /// <summary>Shapes that fall.</summary>
    public PieceSetId Pieces { get; set; } = PieceSetId.Standard;

    /// <summary>Longest match, in duels.</summary>
    public int BestOf { get; set; } = 1;

    /// <summary>True to show where the piece will land.</summary>
    public bool LandingGuide { get; set; } = true;

    /// <summary>True for a row of rubble every four rounds.</summary>
    public bool RisingFloor { get; set; }

    /// <summary>The computer's personality, or null for a human rival.</summary>
    public BotProfile? RivalProfile => Rival switch
    {
        RivalKind.Easy => BotProfile.Easy,
        RivalKind.Medium => BotProfile.Medium,
        RivalKind.Hard => BotProfile.Hard,
        _ => null,
    };

    /// <summary>Turns the menu choices into the numbers the duel understands.</summary>
    public DuelRules ToRules()
    {
        var rules = Pace switch
        {
            FallPace.Relaxed => new DuelRules { StartSecondsPerRow = 0.9f, SpeedUpPerRound = 0.93f, StartLandingSeconds = 0.65f },
            FallPace.Frantic => new DuelRules { StartSecondsPerRow = 0.4f, SpeedUpPerRound = 0.86f, StartLandingSeconds = 0.42f },
            _ => new DuelRules(),
        };

        var (width, height) = Board switch
        {
            BoardSize.Narrow => (9, 14),
            BoardSize.Wide => (14, 14),
            BoardSize.Low => (12, 10),
            _ => (12, 14),
        };

        return rules with
        {
            BoardWidth = width,
            BoardHeight = height,
            Pieces = Pieces,
            ShowLandingGuide = LandingGuide,
            FloorRisesEveryRounds = RisingFloor ? 4 : 0,
        };
    }

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Rival = Enum.IsDefined(Rival) ? Rival : RivalKind.Easy;
        Pace = Enum.IsDefined(Pace) ? Pace : FallPace.Normal;
        Board = Enum.IsDefined(Board) ? Board : BoardSize.Standard;
        Pieces = Enum.IsDefined(Pieces) ? Pieces : PieceSetId.Standard;
        BestOf = MatchLengths.Contains(BestOf) ? BestOf : 1;
    }
}
