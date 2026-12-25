using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedStackDuel.Core.Pieces;

/// <summary>All shapes and the sets a duel can use. New shapes and sets are new entries here.</summary>
public static class PieceCatalog
{
    private static readonly Dictionary<PieceKind, PieceShape> Shapes = new[]
    {
        new PieceShape(PieceKind.Domino, "##"),
        new PieceShape(PieceKind.Rod, "###"),
        new PieceShape(PieceKind.Elbow, "#.", "##"),
        new PieceShape(PieceKind.Beam, "####"),
        new PieceShape(PieceKind.Crate, "##", "##"),
        new PieceShape(PieceKind.Peg, ".#.", "###"),
        new PieceShape(PieceKind.HookRight, "..#", "###"),
        new PieceShape(PieceKind.HookLeft, "#..", "###"),
        new PieceShape(PieceKind.StairRight, ".##", "##."),
        new PieceShape(PieceKind.StairLeft, "##.", ".##"),
        new PieceShape(PieceKind.Bridge, "#.#", "###"),
        new PieceShape(PieceKind.Cross, ".#.", "###", ".#."),
        new PieceShape(PieceKind.Bracket, "#..", "#..", "###"),
    }.ToDictionary(shape => shape.Kind);

    private static readonly PieceKind[] SmallSet = { PieceKind.Domino, PieceKind.Rod, PieceKind.Elbow };

    private static readonly PieceKind[] StandardSet =
    {
        PieceKind.Rod, PieceKind.Elbow, PieceKind.Beam, PieceKind.Crate, PieceKind.Peg,
        PieceKind.HookRight, PieceKind.HookLeft, PieceKind.StairRight, PieceKind.StairLeft,
    };

    private static readonly PieceKind[] WildSet =
        StandardSet.Concat(new[] { PieceKind.Bridge, PieceKind.Cross, PieceKind.Bracket }).ToArray();

    /// <summary>Returns a shape.</summary>
    /// <param name="kind">Which one.</param>
    public static PieceShape Get(PieceKind kind) => Shapes[kind];

    /// <summary>The shapes of a set; each appears once per shuffled bag.</summary>
    /// <param name="set">Which set.</param>
    public static IReadOnlyList<PieceKind> KindsIn(PieceSetId set) => set switch
    {
        PieceSetId.Small => SmallSet,
        PieceSetId.Standard => StandardSet,
        PieceSetId.Wild => WildSet,
        _ => throw new ArgumentOutOfRangeException(nameof(set), set, "Unknown piece set."),
    };
}
