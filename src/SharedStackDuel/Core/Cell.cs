namespace SharedStackDuel.Core;

/// <summary>
/// A square of the board, in board coordinates: (0, 0) is the top-left square and Y grows
/// downward. Squares with a negative Y are above the top edge, where pieces appear.
/// </summary>
/// <param name="X">Column.</param>
/// <param name="Y">Row.</param>
public readonly record struct Cell(int X, int Y)
{
    /// <summary>Moves a square by a number of columns and rows.</summary>
    /// <param name="x">Columns to the right.</param>
    /// <param name="y">Rows down.</param>
    public Cell Offset(int x, int y) => new(X + x, Y + y);
}
