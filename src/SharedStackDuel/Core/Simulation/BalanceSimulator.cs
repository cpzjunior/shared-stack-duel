using System;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Core.Events;

namespace SharedStackDuel.Core.Simulation;

/// <summary>Summary of many simulated duels, seen from player one.</summary>
/// <param name="Duels">Duels played.</param>
/// <param name="WinRate">Share won by player one (0 to 1).</param>
/// <param name="StarterWinRate">Share won by whoever played first; 0.5 is perfectly fair.</param>
/// <param name="AverageRounds">Typical length in rounds.</param>
/// <param name="AverageSeconds">Typical length in seconds.</param>
/// <param name="AverageLines">Rows cleared by player one per duel.</param>
/// <param name="AverageStars">Career stars per duel; 0 outside the career.</param>
/// <param name="Unfinished">Duels stopped by the time limit. More than zero means the rules allow endless duels.</param>
public sealed record BalanceReport(
    int Duels,
    float WinRate,
    float StarterWinRate,
    float AverageRounds,
    float AverageSeconds,
    float AverageLines,
    float AverageStars,
    int Unfinished);

/// <summary>
/// Plays duels between two bots without a window, hundreds in a few seconds, to see if a rival
/// is too easy or too hard. Measuring beats guessing.
/// </summary>
public static class BalanceSimulator
{
    /// <summary>Same step as the game, so the bots live under the same conditions.</summary>
    private const float StepSeconds = 1f / 60f;

    /// <summary>A duel longer than this counts as endless.</summary>
    private const float LimitSeconds = 1800f;

    /// <summary>Plays one duel to the end, or returns null if it hits the time limit.</summary>
    /// <param name="rules">Rules in play.</param>
    /// <param name="one">Player one.</param>
    /// <param name="two">Player two.</param>
    /// <param name="seed">Seed of the pieces and of both bots.</param>
    /// <param name="starter">Who plays first.</param>
    /// <param name="onlyMiddle">True if player one uses the trick of <see cref="MiddlePlayer"/>.</param>
    public static DuelResult? Play(DuelRules rules, BotProfile one, BotProfile two, int seed, Side starter, bool onlyMiddle = false)
    {
        var duel = new Duel(rules, new EventBus(), seed, starter);
        var players = new IDuelController[]
        {
            onlyMiddle ? new MiddlePlayer(one, seed * 2 + 1) : new DuelBot(one, seed * 2 + 1),
            new DuelBot(two, seed * 2 + 2),
        };
        while (duel.Result is null && duel.ElapsedSeconds < LimitSeconds)
        {
            duel.Update(StepSeconds, players[(int)duel.Turn].GetCommand(duel, StepSeconds));
        }

        return duel.Result;
    }

    /// <summary>Plays many duels, alternating who starts.</summary>
    /// <param name="rules">Rules in play.</param>
    /// <param name="one">Player one: stands for the human.</param>
    /// <param name="two">The rival.</param>
    /// <param name="duels">How many.</param>
    /// <param name="opponent">Career rival, to count stars; null outside the career.</param>
    /// <param name="onlyMiddle">True if player one drops everything in the middle.</param>
    public static BalanceReport Measure(DuelRules rules, BotProfile one, BotProfile two, int duels, Opponent? opponent = null, bool onlyMiddle = false)
    {
        int wins = 0, starterWins = 0, rounds = 0, lines = 0, stars = 0, unfinished = 0;
        var seconds = 0f;
        for (var i = 0; i < duels; i++)
        {
            var starter = i % 2 == 0 ? Side.One : Side.Two;
            var result = Play(rules, one, two, 1000 + i, starter, onlyMiddle);
            if (result is null)
            {
                unfinished++;
                continue;
            }

            wins += result.Winner == Side.One ? 1 : 0;
            starterWins += result.Winner == starter ? 1 : 0;
            rounds += result.Rounds;
            lines += result.One.Lines;
            seconds += result.Seconds;
            stars += opponent is null ? 0 : StarRating.Of(opponent, result).Count;
        }

        var finished = MathF.Max(1f, duels - unfinished);
        return new BalanceReport(duels, wins / finished, starterWins / finished, rounds / finished, seconds / finished, lines / finished, stars / finished, unfinished);
    }

    /// <summary>Plays many duels against a career rival.</summary>
    /// <param name="opponent">The rival.</param>
    /// <param name="player">Bot that stands for the human.</param>
    /// <param name="duels">How many.</param>
    /// <param name="onlyMiddle">True if the human drops everything in the middle.</param>
    public static BalanceReport Measure(Opponent opponent, BotProfile player, int duels, bool onlyMiddle = false) =>
        Measure(opponent.Rules, player, opponent.Profile, duels, opponent, onlyMiddle);
}
