using System.Collections.Generic;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core.Events;

/// <summary>A second of the countdown before the duel (3, 2, 1).</summary>
/// <param name="SecondsLeft">Number shown.</param>
public readonly record struct CountdownTicked(int SecondsLeft);

/// <summary>The countdown ended and the first turn begins.</summary>
public readonly record struct DuelStarted;

/// <summary>A rival receives a piece.</summary>
/// <param name="Side">Whose turn it is.</param>
/// <param name="Piece">The piece.</param>
/// <param name="Round">Round number, starting at 1.</param>
public readonly record struct TurnStarted(Side Side, PieceKind Piece, int Round);

/// <summary>Both rivals placed a piece, so everything gets faster.</summary>
/// <param name="Round">The new round.</param>
public readonly record struct RoundStarted(int Round);

/// <summary>The piece moved one column.</summary>
/// <param name="Side">Who moved it.</param>
public readonly record struct PieceMoved(Side Side);

/// <summary>The piece turned.</summary>
/// <param name="Side">Who turned it.</param>
public readonly record struct PieceTurned(Side Side);

/// <summary>A piece became part of the stack.</summary>
/// <param name="Side">Who placed it.</param>
/// <param name="Cells">Squares it filled.</param>
/// <param name="Dropped">True if the player dropped it instead of letting it fall.</param>
/// <param name="RowsDropped">Rows skipped by the drop, for the strength of the effect.</param>
public readonly record struct PieceLanded(Side Side, IReadOnlyList<Cell> Cells, bool Dropped, int RowsDropped);

/// <summary>Rows were completed. They disappear shortly after, when the pause ends.</summary>
/// <param name="Side">Who completed them.</param>
/// <param name="Rows">The rows, from top to bottom.</param>
/// <param name="Points">Points earned.</param>
public readonly record struct LinesCleared(Side Side, IReadOnlyList<int> Rows, int Points);

/// <summary>A row of rubble pushed the stack up.</summary>
public readonly record struct FloorRose;

/// <summary>The stack came close to the top, or moved away from it.</summary>
/// <param name="InDanger">True when it is close.</param>
public readonly record struct DangerChanged(bool InDanger);

/// <summary>A piece landed above the top: the duel is over.</summary>
/// <param name="Result">Final numbers.</param>
public readonly record struct DuelEnded(DuelResult Result);
