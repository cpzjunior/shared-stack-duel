using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedStackDuel.Core.Pieces;

/// <summary>One orientation of a shape: its blocks and the size of the box around them.</summary>
/// <param name="Cells">Blocks relative to the top-left corner of the box.</param>
/// <param name="Width">Columns the box takes.</param>
/// <param name="Height">Rows the box takes.</param>
public sealed record PieceOrientation(IReadOnlyList<Cell> Cells, int Width, int Height);

/// <summary>
/// A shape and its four orientations. Shapes are drawn as text and rotated by code, so a new
/// shape is two or three strings and nobody can get one of the four rotations wrong by hand.
/// </summary>
public sealed class PieceShape
{
    /// <summary>Number of orientations every shape has (some may look the same).</summary>
    public const int OrientationCount = 4;

    private readonly PieceOrientation[] _orientations;

    /// <summary>Builds the shape from text rows, where <c>#</c> is a block.</summary>
    /// <param name="kind">Which shape this is.</param>
    /// <param name="rows">Rows of the first orientation, all with the same length.</param>
    public PieceShape(PieceKind kind, params string[] rows)
    {
        Kind = kind;
        var orientation = Parse(rows);
        _orientations = new PieceOrientation[OrientationCount];
        for (var i = 0; i < OrientationCount; i++)
        {
            _orientations[i] = orientation;
            orientation = RotateClockwise(orientation);
        }

        DistinctOrientations = CountDistinct(_orientations);
    }

    /// <summary>Which shape this is.</summary>
    public PieceKind Kind { get; }

    /// <summary>
    /// How many orientations look different: 1 for a square, 2 for a bar, 4 for an L. The
    /// computer player uses it to avoid studying the same placement twice.
    /// </summary>
    public int DistinctOrientations { get; }

    /// <summary>Number of blocks.</summary>
    public int Size => _orientations[0].Cells.Count;

    /// <summary>Returns an orientation; any number is valid and wraps around.</summary>
    /// <param name="rotation">Quarter turns clockwise.</param>
    public PieceOrientation Orientation(int rotation) =>
        _orientations[((rotation % OrientationCount) + OrientationCount) % OrientationCount];

    private static PieceOrientation Parse(string[] rows)
    {
        var width = rows[0].Length;
        if (rows.Any(row => row.Length != width))
        {
            throw new ArgumentException("Every row of a shape needs the same length.", nameof(rows));
        }

        var cells = new List<Cell>();
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (rows[y][x] == '#')
                {
                    cells.Add(new Cell(x, y));
                }
            }
        }

        return new PieceOrientation(cells, width, rows.Length);
    }

    /// <summary>
    /// A quarter turn: the top row becomes the right column. The box is as tall as the old one
    /// was wide, so (x, y) goes to (height - 1 - y, x).
    /// </summary>
    private static PieceOrientation RotateClockwise(PieceOrientation from) => new(
        from.Cells.Select(cell => new Cell(from.Height - 1 - cell.Y, cell.X)).ToArray(),
        from.Height,
        from.Width);

    /// <summary>Orientations repeat in order (1, 2 or 4 different ones), so the first repeat gives the count.</summary>
    private static int CountDistinct(PieceOrientation[] orientations)
    {
        var first = orientations[0].Cells.ToHashSet();
        for (var i = 1; i < orientations.Length; i++)
        {
            if (first.SetEquals(orientations[i].Cells))
            {
                return i;
            }
        }

        return orientations.Length;
    }
}
