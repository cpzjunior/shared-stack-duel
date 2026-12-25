using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core;

/// <summary>
/// The piece in play: a shape, its orientation and where its box is. It is immutable: moving
/// it creates another piece, so "try it and keep the old one if it does not fit" needs no undo.
/// </summary>
/// <param name="Shape">The shape.</param>
/// <param name="Rotation">Quarter turns clockwise (0 to 3).</param>
/// <param name="X">Column of the left side of the box.</param>
/// <param name="Y">Row of the top of the box; negative above the board.</param>
public sealed record FallingPiece(PieceShape Shape, int Rotation, int X, int Y)
{
    /// <summary>
    /// Rows above the top edge where pieces appear. This air is what keeps the last turns
    /// playable: with a tower up to the top, there is still time to steer around it.
    /// </summary>
    public const int SpawnRows = 4;

    /// <summary>The blocks and box of the current orientation.</summary>
    public PieceOrientation Orientation => Shape.Orientation(Rotation);

    /// <summary>The squares the piece covers now.</summary>
    public IEnumerable<Cell> Cells => Orientation.Cells.Select(cell => cell.Offset(X, Y));

    /// <summary>Row of the lowest block.</summary>
    public int Bottom => Y + Orientation.Height - 1;

    /// <summary>A new piece in the middle, at the top of the free rows above the board.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="boardWidth">Columns of the board.</param>
    public static FallingPiece Spawn(PieceShape shape, int boardWidth)
    {
        var box = shape.Orientation(0);
        return new FallingPiece(shape, 0, (boardWidth - box.Width) / 2, -SpawnRows);
    }

    /// <summary>The same piece somewhere else.</summary>
    /// <param name="x">Columns to the right.</param>
    /// <param name="y">Rows down.</param>
    public FallingPiece Moved(int x, int y) => this with { X = X + x, Y = Y + y };

    /// <summary>
    /// The same piece after a quarter turn around the middle of its box. Integer division
    /// rounds toward zero, so turning back always returns to the same column and row.
    /// </summary>
    /// <param name="direction">1 for clockwise, -1 for counterclockwise.</param>
    public FallingPiece Turned(int direction)
    {
        var from = Orientation;
        var rotation = (Rotation + direction + PieceShape.OrientationCount) % PieceShape.OrientationCount;
        var to = Shape.Orientation(rotation);
        return new FallingPiece(Shape, rotation, X + (from.Width - to.Width) / 2, Y + (from.Height - to.Height) / 2);
    }
}
