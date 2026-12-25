using SharedStackDuel.Core.Controllers;

namespace SharedStackDuel.Core.Career;

/// <summary>The rivals of the career, in order.</summary>
public enum OpponentId
{
    /// <summary>The apprentice.</summary>
    Pip,

    /// <summary>The mason.</summary>
    Marla,

    /// <summary>The scrap collector.</summary>
    Dusty,

    /// <summary>The architect.</summary>
    Vera,

    /// <summary>The bulldozer driver.</summary>
    Bruno,

    /// <summary>The night guard.</summary>
    Nyx,

    /// <summary>The inventor.</summary>
    Otto,

    /// <summary>The champion.</summary>
    Keystone,
}

/// <summary>A career stage: who plays, how well, and under which rules.</summary>
/// <param name="Id">The rival.</param>
/// <param name="Rules">Rules of the duel; every rival changes something.</param>
/// <param name="Profile">How the rival plays.</param>
/// <param name="LinesForStar">Rows to clear, in a won duel, for the builder star.</param>
/// <param name="RoundsForStar">Win in this round or earlier for the quick star.</param>
public sealed record Opponent(OpponentId Id, DuelRules Rules, BotProfile Profile, int LinesForStar, int RoundsForStar);
