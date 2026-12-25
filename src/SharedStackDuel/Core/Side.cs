using System;

namespace SharedStackDuel.Core;

/// <summary>The two rivals.</summary>
public enum Side
{
    /// <summary>Player one: the human against the computer, always shown on the left.</summary>
    One,

    /// <summary>Player two: another human or the computer, always shown on the right.</summary>
    Two,
}

/// <summary>What fills a square of the board. One byte each: the computer player copies thousands of boards per turn.</summary>
public enum BlockOwner : byte
{
    /// <summary>Nothing: the square is free.</summary>
    None,

    /// <summary>A block placed by player one.</summary>
    One,

    /// <summary>A block placed by player two.</summary>
    Two,

    /// <summary>Rubble: blocks nobody placed (starting clutter and the rising floor).</summary>
    Rubble,
}

/// <summary>Small conversions between sides and blocks.</summary>
public static class SideExtensions
{
    /// <summary>The other rival.</summary>
    /// <param name="side">One of the rivals.</param>
    public static Side Opponent(this Side side) => side == Side.One ? Side.Two : Side.One;

    /// <summary>The kind of block a rival leaves on the board.</summary>
    /// <param name="side">One of the rivals.</param>
    public static BlockOwner ToBlock(this Side side) => side switch
    {
        Side.One => BlockOwner.One,
        Side.Two => BlockOwner.Two,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Unknown side."),
    };
}
