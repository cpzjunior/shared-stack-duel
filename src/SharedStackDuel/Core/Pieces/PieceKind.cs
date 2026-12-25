namespace SharedStackDuel.Core.Pieces;

/// <summary>Every shape in the game, from two to five blocks.</summary>
public enum PieceKind
{
    /// <summary>Two blocks in a row.</summary>
    Domino,

    /// <summary>Three blocks in a row.</summary>
    Rod,

    /// <summary>Three blocks around a corner.</summary>
    Elbow,

    /// <summary>Four blocks in a row.</summary>
    Beam,

    /// <summary>A two by two square.</summary>
    Crate,

    /// <summary>Three in a row with one on top of the middle.</summary>
    Peg,

    /// <summary>Three in a row with one on top of the right end.</summary>
    HookRight,

    /// <summary>Three in a row with one on top of the left end.</summary>
    HookLeft,

    /// <summary>Two steps going up to the right.</summary>
    StairRight,

    /// <summary>Two steps going up to the left.</summary>
    StairLeft,

    /// <summary>Five blocks in the shape of a U.</summary>
    Bridge,

    /// <summary>Five blocks in the shape of a plus sign.</summary>
    Cross,

    /// <summary>Five blocks around a large corner.</summary>
    Bracket,
}

/// <summary>Which shapes fall during a duel.</summary>
public enum PieceSetId
{
    /// <summary>Two and three blocks: small shapes that fit almost anywhere.</summary>
    Small,

    /// <summary>Three and four blocks.</summary>
    Standard,

    /// <summary>Three to five blocks, including shapes that never fit nicely.</summary>
    Wild,
}
