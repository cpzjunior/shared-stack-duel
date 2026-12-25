using System;
using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Events;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Input;
using SharedStackDuel.Scenes;
using SharedStackDuel.Settings;
using Xunit;

namespace SharedStackDuel.Tests;

public class DuelTests
{
    private const float Step = 1f / 60f;

    private readonly EventBus _events = new();

    /// <summary>A duel past the countdown, waiting for the first command.</summary>
    private Duel Start(DuelRules? rules = null, int seed = 1, Side starter = Side.One)
    {
        var duel = new Duel(rules ?? new DuelRules(), _events, seed, starter);
        RunUntilFalling(duel);
        return duel;
    }

    private static void RunUntilFalling(Duel duel)
    {
        for (var i = 0; i < 600 && duel.Phase != DuelPhase.Falling && duel.Phase != DuelPhase.Over; i++)
        {
            duel.Update(Step, DuelCommand.None);
        }
    }

    private static void Drop(Duel duel)
    {
        duel.Update(Step, new DuelCommand(Drop: true));
        RunUntilFalling(duel);
    }

    private List<T> Record<T>()
    {
        var list = new List<T>();
        _events.Subscribe<T>(list.Add);
        return list;
    }

    [Fact]
    public void Countdown_ticks_three_times_and_then_the_duel_starts()
    {
        var ticks = Record<CountdownTicked>();
        var starts = Record<DuelStarted>();

        Start();

        Assert.Equal(new[] { 3, 2, 1 }, ticks.Select(tick => tick.SecondsLeft));
        Assert.Single(starts);
    }

    [Fact]
    public void Turns_alternate_and_a_round_is_one_piece_for_each()
    {
        var turns = Record<TurnStarted>();
        var duel = Start(starter: Side.Two);

        Drop(duel);
        Drop(duel);
        Drop(duel);

        Assert.Equal(new[] { Side.Two, Side.One, Side.Two, Side.One }, turns.Select(turn => turn.Side));
        Assert.Equal(new[] { 1, 1, 2, 2 }, turns.Select(turn => turn.Round));
    }

    [Fact]
    public void Every_round_is_faster_until_the_limit()
    {
        var rules = new DuelRules();

        Assert.Equal(rules.StartSecondsPerRow, rules.SecondsPerRow(1));
        Assert.True(rules.SecondsPerRow(10) < rules.SecondsPerRow(9));
        Assert.Equal(rules.MinSecondsPerRow, rules.SecondsPerRow(500));
        Assert.Equal(rules.MinLandingSeconds, rules.LandingSeconds(500));
    }

    [Fact]
    public void Each_rival_receives_the_pieces_of_their_own_preview()
    {
        var duel = Start();
        var one = duel.PreviewOf(Side.One);
        var two = duel.PreviewOf(Side.Two);

        Drop(duel);
        Assert.Equal(two[0], duel.Piece!.Shape.Kind);
        Drop(duel);
        Assert.Equal(one[0], duel.Piece!.Shape.Kind);
        Drop(duel);
        Assert.Equal(two[1], duel.Piece!.Shape.Kind);
        Drop(duel);
        Assert.Equal(one[1], duel.Piece!.Shape.Kind);
    }

    [Theory]
    [InlineData(Side.One)]
    [InlineData(Side.Two)]
    public void The_preview_is_already_right_during_the_countdown(Side starter)
    {
        var duel = new Duel(new DuelRules(), _events, 3, starter);
        var first = duel.PreviewOf(starter)[0];

        RunUntilFalling(duel);

        Assert.Equal(first, duel.Piece!.Shape.Kind);
    }

    [Fact]
    public void Commands_during_the_handoff_are_ignored()
    {
        var duel = Start();
        duel.Update(Step, new DuelCommand(Drop: true));
        Assert.Equal(DuelPhase.Handoff, duel.Phase);
        var turn = duel.TurnNumber;

        duel.Update(Step, new DuelCommand(Drop: true));

        Assert.Equal(turn, duel.TurnNumber);
        Assert.NotNull(duel.Piece);
    }

    [Fact]
    public void Nobody_moves_faster_than_the_limit()
    {
        var moves = Record<PieceMoved>();
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f });

        for (var i = 0; i < 6; i++)
        {
            duel.Update(Step, new DuelCommand(Move: 1));
        }

        // 6 frames are 0.1 s: one move at once and two more after 0.045 s each.
        Assert.InRange(moves.Count, 2, 3);
    }

    [Fact]
    public void Walls_stop_the_piece()
    {
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f });
        for (var i = 0; i < 120; i++)
        {
            duel.Update(Step, new DuelCommand(Move: -1));
        }

        Assert.Equal(0, duel.Piece!.Cells.Min(cell => cell.X));
    }

    [Fact]
    public void A_piece_next_to_the_wall_slides_to_be_able_to_turn()
    {
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f });
        while (duel.Piece!.Shape.Kind != PieceKind.Beam)
        {
            Drop(duel);
        }

        duel.Update(Step, new DuelCommand(Turn: 1));
        for (var i = 0; i < 120; i++)
        {
            duel.Update(Step, new DuelCommand(Move: -1));
        }

        duel.Update(Step, new DuelCommand(Turn: 1));

        Assert.Equal(4, duel.Piece!.Orientation.Width);
        Assert.Equal(0, duel.Piece.X);
    }

    [Fact]
    public void A_piece_lands_by_itself()
    {
        var landings = Record<PieceLanded>();
        var duel = Start(new DuelRules { StartSecondsPerRow = 0.05f });
        for (var i = 0; i < 180 && landings.Count == 0; i++)
        {
            duel.Update(Step, DuelCommand.None);
        }

        Assert.False(Assert.Single(landings).Dropped);
        Assert.Equal(1, duel.StatsOf(Side.One).Pieces);
    }

    [Fact]
    public void Moving_a_landed_piece_cannot_stall_forever()
    {
        var landings = Record<PieceLanded>();
        var duel = Start(new DuelRules { StartSecondsPerRow = 0.03f });

        // Wiggles without a pause: the landing time restarts a few times only.
        var frames = 0;
        while (landings.Count == 0 && frames < 3600)
        {
            duel.Update(Step, new DuelCommand(Move: frames / 6 % 2 == 0 ? 1 : -1));
            frames++;
        }

        Assert.Single(landings);
        Assert.True(frames < 600, $"The piece survived {frames} frames.");
    }

    [Fact]
    public void Clearing_a_row_scores_for_who_completed_it_and_keeps_the_turns_going()
    {
        var clears = Record<LinesCleared>();
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f });

        // Fills the bottom row around the place where the piece will fall.
        var landing = duel.Board.Dropped(duel.Piece!);
        var bottom = landing.Cells.Where(cell => cell.Y == duel.Board.Height - 1).Select(cell => cell.X).ToHashSet();
        for (var x = 0; x < duel.Board.Width; x++)
        {
            if (!bottom.Contains(x))
            {
                duel.Board.Set(x, duel.Board.Height - 1, BlockOwner.Two);
            }
        }

        Drop(duel);

        Assert.Equal(Side.One, Assert.Single(clears).Side);
        Assert.Equal(1, duel.StatsOf(Side.One).Lines);
        Assert.Equal(PlayerStats.PointsPerPiece + PlayerStats.PointsFor(1), duel.StatsOf(Side.One).Score);
        Assert.Empty(duel.Board.FullRows());
        Assert.Equal(Side.Two, duel.Turn);
    }

    [Fact]
    public void Landing_above_the_top_ends_the_duel_and_pays_the_survivor()
    {
        var ends = Record<DuelEnded>();
        var duel = Start();

        // Always dropping in the middle builds a tower.
        while (duel.Phase != DuelPhase.Over)
        {
            var loserIfOver = duel.Turn;
            Drop(duel);
            if (duel.Phase == DuelPhase.Over)
            {
                Assert.Equal(loserIfOver.Opponent(), duel.Result!.Winner);
            }
        }

        var result = Assert.Single(ends).Result;
        Assert.Equal(duel.Result, result);
        Assert.Equal(result.Winner, result.Survivor);

        // Nobody cleared a row, so the score is the pieces plus the bonus.
        var survivor = result.StatsOf(result.Survivor);
        Assert.Equal(survivor.Pieces * PlayerStats.PointsPerPiece + duel.Rules.SurvivorBonus, survivor.Score);
    }

    [Theory]
    [InlineData(50, Side.One)]
    [InlineData(300, Side.Two)]
    public void A_leader_over_the_top_wins_only_with_more_than_the_bonus(int bonus, Side winner)
    {
        // Player one clears a row (100 points) and later goes over the top.
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f, SurvivorBonus = bonus });
        var bottom = duel.Board.Dropped(duel.Piece!).Cells.Where(cell => cell.Y == duel.Board.Height - 1).Select(cell => cell.X).ToHashSet();
        for (var x = 0; x < duel.Board.Width; x++)
        {
            if (!bottom.Contains(x))
            {
                duel.Board.Set(x, duel.Board.Height - 1, BlockOwner.Two);
            }
        }

        Drop(duel);
        Drop(duel);
        for (var x = 0; x < duel.Board.Width - 1; x++)
        {
            duel.Board.Set(x, 0, BlockOwner.Rubble);
        }

        Drop(duel);

        Assert.Equal(Side.Two, duel.Result!.Survivor);
        Assert.Equal(winner, duel.Result.Winner);
    }

    [Fact]
    public void The_survivor_wins_a_tie()
    {
        // One piece each and no bonus: the scores are equal when player one goes over the top.
        var duel = Start(new DuelRules { StartSecondsPerRow = 100f, SurvivorBonus = 0 });
        Drop(duel);
        Drop(duel);
        for (var x = 0; x < duel.Board.Width - 1; x++)
        {
            duel.Board.Set(x, 0, BlockOwner.Rubble);
        }

        Drop(duel);

        Assert.Equal(duel.StatsOf(Side.One).Score, duel.StatsOf(Side.Two).Score);
        Assert.Equal(Side.Two, duel.Result!.Winner);
    }

    [Fact]
    public void There_is_time_to_steer_around_a_tower_that_reaches_the_top()
    {
        var duel = Start(new DuelRules { StartSecondsPerRow = 0.2f });
        for (var y = 0; y < duel.Board.Height; y++)
        {
            duel.Board.Set(6, y, BlockOwner.Rubble);
        }

        // Half a second of hesitation, then to the wall.
        for (var i = 0; i < 30; i++)
        {
            duel.Update(Step, DuelCommand.None);
        }

        for (var i = 0; i < 30; i++)
        {
            duel.Update(Step, new DuelCommand(Move: -1));
        }

        Drop(duel);

        Assert.NotEqual(DuelPhase.Over, duel.Phase);
    }

    [Fact]
    public void In_danger_the_air_above_the_top_is_slow_in_every_round()
    {
        var rules = new DuelRules();
        Assert.Equal(rules.SecondsPerRow(9), rules.SecondsPerAirRow(9, inDanger: false));
        Assert.Equal(rules.DangerAirSecondsPerRow, rules.SecondsPerAirRow(1, inDanger: true));
        Assert.Equal(rules.DangerAirSecondsPerRow, rules.SecondsPerAirRow(40, inDanger: true));

        // Half a row short of the edge, just past it, and two rows into the board.
        var air = rules.DangerAirSecondsPerRow;
        Assert.Equal(1, rules.RowsFallen(1, true, air * 1.5f, 2));
        Assert.Equal(2, rules.RowsFallen(1, true, air * 2f + 0.01f, 2));
        Assert.Equal(4, rules.RowsFallen(1, true, air * 2f + rules.StartSecondsPerRow * 2f + 0.01f, 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void A_piece_enters_the_board_later_when_the_stack_is_near_the_top(int rubble)
    {
        var duel = Start(new DuelRules { StartingRubbleRows = rubble });
        var expected = -duel.Piece!.Bottom * duel.Rules.SecondsPerAirRow(1, inDanger: rubble > 0);
        var frames = 0;
        while (duel.Piece!.Bottom < 0)
        {
            duel.Update(Step, DuelCommand.None);
            frames++;
        }

        Assert.InRange(frames * Step, expected - 0.1f, expected + 0.1f);
    }

    [Fact]
    public void The_floor_rises_between_rounds_only()
    {
        var rises = Record<FloorRose>();
        var duel = Start(new DuelRules { FloorRisesEveryRounds = 2 });

        Drop(duel);
        Drop(duel);
        Assert.Empty(rises);
        Drop(duel);
        Assert.Empty(rises);
        Drop(duel);

        Assert.Single(rises);
        Assert.Equal(3, duel.Round);
    }

    [Fact]
    public void Starting_rubble_and_danger_are_announced()
    {
        var dangers = Record<DangerChanged>();
        var duel = Start(new DuelRules { StartingRubbleRows = 7 });

        Assert.Equal(7, duel.Board.StackHeight);
        Assert.True(Assert.Single(dangers).InDanger);
    }

    [Fact]
    public void The_same_seed_gives_the_same_pieces()
    {
        Assert.Equal(Start(seed: 9).PreviewOf(Side.One), Start(seed: 9).PreviewOf(Side.One));
        Assert.Equal(Start(seed: 9).Piece, Start(seed: 9).Piece);
    }

    [Fact]
    public void A_forced_end_uses_the_normal_event_once()
    {
        var ends = Record<DuelEnded>();
        var duel = Start();

        duel.ForceEnd(Side.Two);
        duel.ForceEnd(Side.One);

        Assert.Equal(Side.Two, Assert.Single(ends).Result.Winner);
    }

    [Fact]
    public void Nobody_sees_the_upcoming_pieces_of_the_rival()
    {
        var duel = Start();
        var computer = DuelSetup.ForQuickDuel(new QuickDuelSettings { Rival = RivalKind.Easy }, null!);
        var human = DuelSetup.ForQuickDuel(new QuickDuelSettings { Rival = RivalKind.Human }, null!);

        for (var turn = 0; turn < 2; turn++)
        {
            Assert.True(DuelHud.IsPreviewVisible(duel, computer, Side.One));
            Assert.False(DuelHud.IsPreviewVisible(duel, computer, Side.Two));
            Assert.True(DuelHud.IsPreviewVisible(duel, human, duel.Turn));
            Assert.False(DuelHud.IsPreviewVisible(duel, human, duel.Turn.Opponent()));
            Drop(duel);
        }
    }
}

public class DuelMatchTests
{
    [Fact]
    public void Best_of_three_needs_two_wins_and_alternates_the_start()
    {
        var match = new DuelMatch(3);
        Assert.Equal(Side.One, match.NextStarter);
        match.Record(Side.Two);
        Assert.Equal(Side.Two, match.NextStarter);
        match.Record(Side.One);
        Assert.Null(match.Winner);
        match.Record(Side.Two);

        Assert.Equal(Side.Two, match.Winner);
        Assert.Throws<InvalidOperationException>(() => match.Record(Side.One));
    }

    [Fact]
    public void Even_matches_are_refused() => Assert.Throws<ArgumentOutOfRangeException>(() => new DuelMatch(2));
}

public class InputTests
{
    [Fact]
    public void A_tap_moves_once_and_holding_repeats_after_a_delay()
    {
        var repeat = new AutoRepeat();

        Assert.Equal(1, repeat.Update(1, 0.016f));
        Assert.Equal(0, repeat.Update(1, 0.1f));
        Assert.Equal(1, repeat.Update(1, 0.1f));
        Assert.Equal(-1, repeat.Update(-1, 0.016f));
        Assert.Equal(0, repeat.Update(0, 0.016f));
    }

    [Theory]
    [InlineData(ControlScheme.Keyboard, ControlScheme.Keyboard, true, KeySet.Left, KeySet.Right)]
    [InlineData(ControlScheme.Keyboard, ControlScheme.Keyboard, false, KeySet.Both, KeySet.Both)]
    [InlineData(ControlScheme.Mouse, ControlScheme.Keyboard, true, KeySet.Both, KeySet.Both)]
    public void The_keyboard_is_split_only_when_two_people_share_it(ControlScheme one, ControlScheme two, bool againstHuman, KeySet keysOne, KeySet keysTwo)
    {
        var settings = new GameSettings { Control = one, ControlTwo = two };

        Assert.Equal(keysOne, DuelControllerFactory.KeySetOf(Side.One, settings, againstHuman));
        Assert.Equal(keysTwo, DuelControllerFactory.KeySetOf(Side.Two, settings, againstHuman));
    }

    [Fact]
    public void The_mouse_points_at_the_middle_of_the_piece_and_stays_inside()
    {
        var layout = Rendering.BoardLayout.For(new Board(12, 12));

        Assert.Equal(5, layout.ColumnFor(640f, 2));
        Assert.Equal(0, layout.ColumnFor(0f, 3));
        Assert.Equal(9, layout.ColumnFor(1280f, 3));
    }
}
