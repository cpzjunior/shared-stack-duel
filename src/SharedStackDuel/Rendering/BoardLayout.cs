using System;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core;

namespace SharedStackDuel.Rendering;

/// <summary>
/// Where the board is on the virtual screen. The only place that converts between board
/// squares and pixels, for drawing and for the mouse.
/// </summary>
/// <param name="Left">Left edge of column 0.</param>
/// <param name="Top">Top edge of row 0.</param>
/// <param name="Columns">Columns of the board.</param>
/// <param name="Rows">Rows of the board.</param>
public readonly record struct BoardLayout(int Left, int Top, int Columns, int Rows)
{
    /// <summary>Side of a square in pixels.</summary>
    public const int CellSize = 30;

    /// <summary>Bottom edge of every board, whatever its height.</summary>
    public const int FloorY = 692;

    /// <summary>Right edge of the board.</summary>
    public int Right => Left + Columns * CellSize;

    /// <summary>The board without the free rows above it.</summary>
    public Rectangle Bounds => new(Left, Top, Columns * CellSize, Rows * CellSize);

    /// <summary>The rows above the top edge, where pieces appear.</summary>
    public Rectangle AirBounds => new(Left, Top - FallingPiece.SpawnRows * CellSize, Columns * CellSize, FallingPiece.SpawnRows * CellSize);

    /// <summary>The layout of a board: centered, standing on the same floor.</summary>
    /// <param name="board">The board.</param>
    public static BoardLayout For(Board board) => new(
        (GameInfo.VirtualWidth - board.Width * CellSize) / 2,
        FloorY - board.Height * CellSize,
        board.Width,
        board.Height);

    /// <summary>Top-left corner of a square.</summary>
    /// <param name="cell">The square.</param>
    public Vector2 ToScreen(Cell cell) => new(Left + cell.X * CellSize, Top + cell.Y * CellSize);

    /// <summary>Center of a square.</summary>
    /// <param name="cell">The square.</param>
    public Vector2 CenterOf(Cell cell) => ToScreen(cell) + new Vector2(CellSize / 2f);

    /// <summary>Column where a piece should start so that its middle sits under the cursor.</summary>
    /// <param name="screenX">Cursor, in virtual pixels.</param>
    /// <param name="pieceWidth">Columns the piece takes.</param>
    public int ColumnFor(float screenX, int pieceWidth)
    {
        var column = (int)MathF.Round((screenX - Left) / CellSize - pieceWidth / 2f);
        return Math.Clamp(column, 0, Columns - pieceWidth);
    }
}
