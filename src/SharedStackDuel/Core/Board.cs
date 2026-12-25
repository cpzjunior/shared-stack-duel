using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedStackDuel.Core;

/// <summary>
/// The shared stack: a grid where each square remembers who filled it. It knows about
/// squares and rows only; turns, speed and defeat belong to <see cref="Duel"/>.
/// </summary>
public sealed class Board
{
    private readonly BlockOwner[,] _blocks;

    /// <summary>Creates an empty board.</summary>
    /// <param name="width">Columns.</param>
    /// <param name="height">Rows.</param>
    public Board(int width, int height)
    {
        Width = width;
        Height = height;
        _blocks = new BlockOwner[width, height];
    }

    /// <summary>Columns.</summary>
    public int Width { get; }

    /// <summary>Rows.</summary>
    public int Height { get; }

    /// <summary>What fills a square. Everything above the top edge is free.</summary>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    public BlockOwner this[int x, int y] => y < 0 ? BlockOwner.None : _blocks[x, y];

    /// <summary>Rows between the floor and the highest block; 0 when the board is empty.</summary>
    public int StackHeight
    {
        get
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (_blocks[x, y] != BlockOwner.None)
                    {
                        return Height - y;
                    }
                }
            }

            return 0;
        }
    }

    /// <summary>
    /// True if a piece can be where it is: between the walls, above the floor and on free
    /// squares. Being above the top edge is allowed while falling; it only matters on landing.
    /// </summary>
    /// <param name="piece">The piece.</param>
    public bool Fits(FallingPiece piece)
    {
        // A plain loop instead of LINQ: the computer player calls this thousands of times per turn.
        var cells = piece.Orientation.Cells;
        for (var i = 0; i < cells.Count; i++)
        {
            var x = cells[i].X + piece.X;
            var y = cells[i].Y + piece.Y;
            if (x < 0 || x >= Width || y >= Height || (y >= 0 && _blocks[x, y] != BlockOwner.None))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Where a piece lands if it falls straight down from where it is.</summary>
    /// <param name="piece">The piece.</param>
    public FallingPiece Dropped(FallingPiece piece)
    {
        while (true)
        {
            var next = piece.Moved(0, 1);
            if (!Fits(next))
            {
                return piece;
            }

            piece = next;
        }
    }

    /// <summary>Turns a piece into blocks. Blocks above the top edge are not stored.</summary>
    /// <param name="piece">The landed piece.</param>
    /// <param name="owner">Who placed it.</param>
    /// <returns>False if part of the piece was above the top edge, which ends the duel.</returns>
    public bool Place(FallingPiece piece, BlockOwner owner)
    {
        var inside = true;
        foreach (var cell in piece.Cells)
        {
            if (cell.Y < 0)
            {
                inside = false;
                continue;
            }

            _blocks[cell.X, cell.Y] = owner;
        }

        return inside;
    }

    /// <summary>Fills one square directly (rubble, tests).</summary>
    /// <param name="x">Column.</param>
    /// <param name="y">Row.</param>
    /// <param name="owner">What to put there.</param>
    public void Set(int x, int y, BlockOwner owner) => _blocks[x, y] = owner;

    /// <summary>Rows without a single free square, from top to bottom.</summary>
    public IReadOnlyList<int> FullRows() => Enumerable.Range(0, Height).Where(IsFull).ToArray();

    /// <summary>Removes every full row and drops what was above them.</summary>
    /// <returns>How many rows were removed.</returns>
    public int ClearFullRows()
    {
        if (!HasFullRow())
        {
            return 0;
        }

        // Copies the rows to keep from bottom to top, skipping the full ones.
        var target = Height - 1;
        for (var y = Height - 1; y >= 0; y--)
        {
            if (IsFull(y))
            {
                continue;
            }

            CopyRow(y, target);
            target--;
        }

        var cleared = target + 1;
        for (var y = 0; y < cleared; y++)
        {
            ClearRow(y);
        }

        return cleared;
    }

    /// <summary>
    /// Pushes the stack one row up and adds a row of rubble with one gap at the bottom.
    /// Nothing happens when the top row is taken: the floor must never decide a duel, only
    /// a piece placed by a player can.
    /// </summary>
    /// <param name="gap">Column left free.</param>
    /// <returns>True if the floor rose.</returns>
    public bool RaiseFloor(int gap)
    {
        if (StackHeight == Height)
        {
            return false;
        }

        for (var y = 0; y < Height - 1; y++)
        {
            CopyRow(y + 1, y);
        }

        for (var x = 0; x < Width; x++)
        {
            _blocks[x, Height - 1] = x == gap ? BlockOwner.None : BlockOwner.Rubble;
        }

        return true;
    }

    /// <summary>Copies the board, so the computer player can try placements without touching the real one.</summary>
    public Board Clone()
    {
        var copy = new Board(Width, Height);
        Array.Copy(_blocks, copy._blocks, _blocks.Length);
        return copy;
    }

    private bool HasFullRow()
    {
        for (var y = 0; y < Height; y++)
        {
            if (IsFull(y))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsFull(int y)
    {
        for (var x = 0; x < Width; x++)
        {
            if (_blocks[x, y] == BlockOwner.None)
            {
                return false;
            }
        }

        return true;
    }

    private void CopyRow(int from, int to)
    {
        if (from == to)
        {
            return;
        }

        for (var x = 0; x < Width; x++)
        {
            _blocks[x, to] = _blocks[x, from];
        }
    }

    private void ClearRow(int y)
    {
        for (var x = 0; x < Width; x++)
        {
            _blocks[x, y] = BlockOwner.None;
        }
    }
}
