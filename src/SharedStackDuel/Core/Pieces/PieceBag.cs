using System;
using System.Collections.Generic;

namespace SharedStackDuel.Core.Pieces;

/// <summary>
/// Deals pieces from a shuffled bag: every shape of the set comes out once before any repeats.
/// Pure dice would sometimes deal the same awkward shape four times in a row, and losing to
/// that feels unfair. Both rivals draw from the same bag, one after the other.
/// </summary>
public sealed class PieceBag
{
    private readonly PieceKind[] _bag;
    private readonly Random _random;
    private readonly List<PieceKind> _upcoming = new();

    /// <summary>Creates a bag.</summary>
    /// <param name="set">Shapes to deal.</param>
    /// <param name="random">Seeded source of randomness: the same seed deals the same pieces.</param>
    public PieceBag(PieceSetId set, Random random)
    {
        _bag = new List<PieceKind>(PieceCatalog.KindsIn(set)).ToArray();
        _random = random;
    }

    /// <summary>Takes the next piece.</summary>
    public PieceKind Next()
    {
        Fill(1);
        var kind = _upcoming[0];
        _upcoming.RemoveAt(0);
        return kind;
    }

    /// <summary>Looks at a coming piece without taking it.</summary>
    /// <param name="index">0 for the next piece, 1 for the one after it...</param>
    public PieceKind Peek(int index)
    {
        Fill(index + 1);
        return _upcoming[index];
    }

    private void Fill(int count)
    {
        while (_upcoming.Count < count)
        {
            _random.Shuffle(_bag);
            _upcoming.AddRange(_bag);
        }
    }
}
