using System;
using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Pieces;
using Xunit;

namespace SharedStackDuel.Tests;

public class PieceTests
{
    [Fact]
    public void Every_kind_has_a_shape_and_belongs_to_a_set()
    {
        var used = Enum.GetValues<PieceSetId>().SelectMany(PieceCatalog.KindsIn).ToHashSet();
        foreach (var kind in Enum.GetValues<PieceKind>())
        {
            Assert.Equal(kind, PieceCatalog.Get(kind).Kind);
            Assert.Contains(kind, used);
        }
    }

    [Theory]
    [InlineData(PieceKind.Crate, 1)]
    [InlineData(PieceKind.Cross, 1)]
    [InlineData(PieceKind.Beam, 2)]
    [InlineData(PieceKind.StairLeft, 2)]
    [InlineData(PieceKind.HookLeft, 4)]
    public void Counts_orientations_that_look_different(PieceKind kind, int expected) =>
        Assert.Equal(expected, PieceCatalog.Get(kind).DistinctOrientations);

    [Fact]
    public void Turning_clockwise_moves_the_top_to_the_right()
    {
        // The peg points up; after a quarter turn it points right.
        var turned = PieceCatalog.Get(PieceKind.Peg).Orientation(1);

        Assert.Equal((2, 3), (turned.Width, turned.Height));
        Assert.Equal(
            new HashSet<Cell> { new(0, 0), new(0, 1), new(0, 2), new(1, 1) },
            turned.Cells.ToHashSet());
    }

    [Fact]
    public void Four_turns_bring_every_piece_back_to_where_it_was()
    {
        foreach (var kind in Enum.GetValues<PieceKind>())
        {
            var start = FallingPiece.Spawn(PieceCatalog.Get(kind), 12);

            Assert.Equal(start, start.Turned(1).Turned(1).Turned(1).Turned(1));
            Assert.Equal(start, start.Turned(1).Turned(-1));
        }
    }

    [Fact]
    public void A_bag_deals_every_shape_once_before_repeating()
    {
        var bag = new PieceBag(PieceSetId.Standard, new Random(5));
        var kinds = PieceCatalog.KindsIn(PieceSetId.Standard);

        for (var round = 0; round < 3; round++)
        {
            var dealt = Enumerable.Range(0, kinds.Count).Select(_ => bag.Next()).ToHashSet();
            Assert.Equal(kinds.Count, dealt.Count);
        }
    }

    [Fact]
    public void Peeking_tells_the_truth()
    {
        var bag = new PieceBag(PieceSetId.Wild, new Random(8));
        var peeked = Enumerable.Range(0, 20).Select(bag.Peek).ToArray();

        Assert.Equal(peeked, Enumerable.Range(0, 20).Select(_ => bag.Next()).ToArray());
    }
}

public class BoardTests
{
    private static FallingPiece At(PieceKind kind, int x, int y, int rotation = 0) => new(PieceCatalog.Get(kind), rotation, x, y);

    [Fact]
    public void A_piece_may_be_above_the_board_but_not_beyond_the_walls_or_the_floor()
    {
        var board = new Board(6, 8);

        Assert.True(board.Fits(At(PieceKind.Crate, 0, -5)));
        Assert.False(board.Fits(At(PieceKind.Crate, -1, 0)));
        Assert.False(board.Fits(At(PieceKind.Crate, 5, 0)));
        Assert.False(board.Fits(At(PieceKind.Crate, 0, 7)));
    }

    [Fact]
    public void A_dropped_piece_rests_on_the_stack()
    {
        var board = new Board(6, 8);
        board.Set(2, 7, BlockOwner.Two);

        Assert.Equal(5, board.Dropped(At(PieceKind.Crate, 1, -2)).Y);
        Assert.Equal(6, board.Dropped(At(PieceKind.Crate, 3, -2)).Y);
    }

    [Fact]
    public void Placing_above_the_top_reports_the_defeat()
    {
        var board = new Board(6, 8);

        Assert.True(board.Place(At(PieceKind.Crate, 0, 0), BlockOwner.One));
        Assert.False(board.Place(At(PieceKind.Crate, 0, -1), BlockOwner.One));
    }

    [Fact]
    public void Clearing_separate_rows_keeps_the_order_of_the_others()
    {
        var board = new Board(4, 5);
        for (var x = 0; x < 4; x++)
        {
            board.Set(x, 4, BlockOwner.One);
            board.Set(x, 2, BlockOwner.Two);
        }

        board.Set(0, 3, BlockOwner.Two);
        board.Set(1, 1, BlockOwner.One);

        Assert.Equal(new[] { 2, 4 }, board.FullRows());
        Assert.Equal(2, board.ClearFullRows());

        Assert.Equal(BlockOwner.Two, board[0, 4]);
        Assert.Equal(BlockOwner.One, board[1, 3]);
        Assert.Equal(2, board.StackHeight);
    }

    [Fact]
    public void The_rising_floor_leaves_one_gap_and_never_pushes_blocks_out()
    {
        var board = new Board(4, 3);
        Assert.True(board.RaiseFloor(1));
        Assert.Equal(BlockOwner.None, board[1, 2]);
        Assert.Equal(BlockOwner.Rubble, board[0, 2]);
        Assert.True(board.RaiseFloor(0));
        Assert.True(board.RaiseFloor(0));

        Assert.False(board.RaiseFloor(0));
        Assert.Equal(3, board.StackHeight);
    }
}
