using System;

namespace SharedStackDuel.Core.Controllers;

/// <summary>
/// Gives a stack a grade: 0 is an empty board, and the more negative, the harder it is to keep
/// playing on it.
/// </summary>
public static class StackEvaluator
{
    /// <summary>Grade of losing on the spot; far below any real stack.</summary>
    public const float Defeat = -10000f;

    private const float HeightWeight = 0.35f;
    private const float HoleWeight = 3.2f;
    private const float RoughnessWeight = 0.4f;
    private const float PeakWeight = 0.09f;

    private const float DoorWeight = 0.06f;

    /// <summary>Half the width of the "door": the middle columns every piece falls through.</summary>
    private const int DoorReach = 2;

    /// <summary>Grades a stack.</summary>
    /// <param name="board">The stack.</param>
    /// <remarks>
    /// Five measures, all bad: the sum of column heights, free squares with a block above
    /// (holes), the difference between neighbor columns (roughness), the square of the highest
    /// column, which makes the last rows before the top really scary, and the same for the
    /// middle columns (the door): a tower there blocks every piece that comes after.
    /// </remarks>
    public static float Grade(Board board)
    {
        var total = 0;
        var holes = 0;
        var roughness = 0;
        var peak = 0;
        var door = 0;
        var middle = board.Width / 2;
        var previous = -1;
        for (var x = 0; x < board.Width; x++)
        {
            var height = 0;
            for (var y = 0; y < board.Height; y++)
            {
                if (board[x, y] != BlockOwner.None)
                {
                    if (height == 0)
                    {
                        height = board.Height - y;
                    }
                }
                else if (height > 0)
                {
                    holes++;
                }
            }

            total += height;
            peak = Math.Max(peak, height);
            if (x >= middle - DoorReach && x < middle + DoorReach)
            {
                door = Math.Max(door, height);
            }

            if (previous >= 0)
            {
                roughness += Math.Abs(height - previous);
            }

            previous = height;
        }

        return -(total * HeightWeight + holes * HoleWeight + roughness * RoughnessWeight + peak * peak * PeakWeight + door * door * DoorWeight);
    }
}
