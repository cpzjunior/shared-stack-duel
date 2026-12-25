using System;
using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Core.Simulation;
using SharedStackDuel.Settings;
using Xunit;

namespace SharedStackDuel.Tests;

public class CareerTests
{
    private static DuelResult Result(Side winner, int rounds = 99, int lines = 0, int score = 0) =>
        new(winner, winner, 0, rounds, 60f, new PlayerStats(20, lines, score), new PlayerStats());

    [Fact]
    public void The_catalog_follows_the_enum()
    {
        Assert.Equal(Enum.GetValues<OpponentId>(), OpponentCatalog.All.Select(opponent => opponent.Id));
        Assert.Null(OpponentCatalog.Next(OpponentId.Keystone));
    }

    [Fact]
    public void Every_rival_changes_the_rules()
    {
        Assert.Equal(OpponentCatalog.All.Count, OpponentCatalog.All.Select(opponent => opponent.Rules).Distinct().Count());
    }

    [Fact]
    public void Beating_a_rival_opens_the_next_one_only()
    {
        var career = new CareerProgress();
        Assert.False(career.IsUnlocked(OpponentId.Marla));

        Assert.Null(career.Record(OpponentId.Pip, Result(Side.Two)).Unlocked);
        Assert.False(career.IsUnlocked(OpponentId.Marla));

        Assert.Equal(OpponentId.Marla, career.Record(OpponentId.Pip, Result(Side.One)).Unlocked);
        Assert.True(career.IsUnlocked(OpponentId.Marla));
        Assert.False(career.IsUnlocked(OpponentId.Dusty));

        // A second win is not news.
        Assert.Null(career.Record(OpponentId.Pip, Result(Side.One)).Unlocked);
    }

    [Fact]
    public void Stars_add_up_over_several_duels()
    {
        var career = new CareerProgress();
        var pip = OpponentCatalog.Get(OpponentId.Pip);

        Assert.Equal(2, career.Record(pip.Id, Result(Side.One, lines: pip.LinesForStar)).NewStars);
        Assert.Equal(1, career.Record(pip.Id, Result(Side.One, rounds: pip.RoundsForStar)).NewStars);
        Assert.Equal(3, career.TotalStars);
    }

    [Fact]
    public void A_defeat_gives_no_stars_and_no_record()
    {
        var career = new CareerProgress();
        var update = career.Record(OpponentId.Pip, Result(Side.Two, rounds: 5, lines: 20, score: 9000));

        Assert.Equal(new CareerUpdate(0, false, null), update);
        Assert.Equal(0, career.RecordOf(OpponentId.Pip).BestScore);
        Assert.Equal(1, career.RecordOf(OpponentId.Pip).Losses);
    }

    [Fact]
    public void Broken_saves_are_repaired()
    {
        var career = new CareerProgress
        {
            Records = new Dictionary<OpponentId, OpponentRecord>
            {
                [(OpponentId)77] = new(),
                [OpponentId.Pip] = new() { Wins = -3, Builder = true, BestScore = -1 },
            },
        };

        career.Sanitize();

        Assert.Equal(0, career.TotalStars);
        Assert.Single(career.Records);
    }
}

public class BotTests
{
    [Fact]
    public void A_perfect_bot_completes_a_row_when_it_can()
    {
        // A bottom row with a gap of two columns, just right for a crate.
        var board = new Board(8, 12);
        for (var x = 0; x < 6; x++)
        {
            board.Set(x, 11, BlockOwner.Rubble);
        }

        var best = DuelBot.GradePlacements(board, PieceCatalog.Get(PieceKind.Crate)).MaxBy(placement => placement.Grade);

        Assert.Equal(6, best.X);
    }

    [Fact]
    public void Landing_above_the_top_has_the_worst_grade()
    {
        var board = new Board(4, 4);
        for (var y = 0; y < 4; y++)
        {
            board.Set(0, y, BlockOwner.Rubble);
        }

        var placements = DuelBot.GradePlacements(board, PieceCatalog.Get(PieceKind.Crate));

        Assert.Equal(StackEvaluator.Defeat, placements.Single(placement => placement.X == 0).Grade);
        Assert.All(placements.Where(placement => placement.X > 0), placement => Assert.True(placement.Grade > StackEvaluator.Defeat));
    }

    [Fact]
    public void Holes_and_towers_get_worse_grades()
    {
        var flat = new Board(8, 12);
        var hole = new Board(8, 12);
        var tower = new Board(8, 12);
        for (var i = 0; i < 4; i++)
        {
            flat.Set(i, 11, BlockOwner.Rubble);
            hole.Set(i, i == 1 ? 10 : 11, BlockOwner.Rubble);
            tower.Set(0, 11 - i, BlockOwner.Rubble);
        }

        Assert.True(StackEvaluator.Grade(flat) > StackEvaluator.Grade(hole));
        Assert.True(StackEvaluator.Grade(flat) > StackEvaluator.Grade(tower));
    }
}

public class BalanceTests
{
    private const int Duels = 40;

    [Fact]
    public void The_first_rival_is_really_easy()
    {
        var report = BalanceSimulator.Measure(OpponentCatalog.Get(OpponentId.Pip), BotProfile.Easy, Duels);

        Assert.True(report.WinRate >= 0.65f, $"A weak player wins {report.WinRate:P0}.");
    }

    [Fact]
    public void The_first_duel_is_short_even_without_dropping_pieces()
    {
        var report = BalanceSimulator.Measure(OpponentCatalog.Get(OpponentId.Pip), BotProfile.Patient, Duels);

        Assert.True(report.AverageSeconds < 100f, $"It takes {report.AverageSeconds:F0} seconds.");
    }

    [Fact]
    public void The_champion_is_hard_but_beatable()
    {
        var champion = OpponentCatalog.Get(OpponentId.Keystone);

        Assert.InRange(BalanceSimulator.Measure(champion, BotProfile.Easy, Duels).WinRate, 0f, 0.35f);
        Assert.InRange(BalanceSimulator.Measure(champion, BotProfile.Hard, Duels).WinRate, 0.25f, 0.75f);
    }

    [Fact]
    public void Dropping_everything_in_the_middle_is_not_better_than_playing()
    {
        // The first rivals have the slowest hands: they are the ones the trick used to beat.
        var rivals = OpponentCatalog.All.Take(5).ToArray();
        var normal = rivals.Average(rival => BalanceSimulator.Measure(rival, BotProfile.Medium, Duels).WinRate);
        var trick = rivals.Average(rival => BalanceSimulator.Measure(rival, BotProfile.Medium, Duels, onlyMiddle: true).WinRate);

        Assert.True(trick <= normal + 0.05f, $"The trick wins {trick:P0}, playing normally wins {normal:P0}.");
    }

    [Fact]
    public void Every_duel_ends_even_between_strong_players()
    {
        foreach (var opponent in OpponentCatalog.All)
        {
            Assert.Equal(0, BalanceSimulator.Measure(opponent, BotProfile.Hard, 10).Unfinished);
        }
    }

    [Fact]
    public void Every_quick_duel_speed_and_board_ends_too()
    {
        foreach (var pace in Enum.GetValues<FallPace>())
        {
            foreach (var board in Enum.GetValues<BoardSize>())
            {
                var rules = new QuickDuelSettings { Pace = pace, Board = board, Pieces = PieceSetId.Small }.ToRules();
                Assert.Equal(0, BalanceSimulator.Measure(rules, BotProfile.Hard, BotProfile.Hard, 2).Unfinished);
            }
        }
    }
}
