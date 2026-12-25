namespace SharedStackDuel.Core;

/// <summary>What a rival did during a duel. Points are for records and bragging: only survival wins.</summary>
/// <param name="Pieces">Pieces placed inside the board.</param>
/// <param name="Lines">Rows cleared.</param>
/// <param name="Score">Points.</param>
public sealed record PlayerStats(int Pieces = 0, int Lines = 0, int Score = 0)
{
    /// <summary>Points for each piece that landed safely.</summary>
    public const int PointsPerPiece = 10;

    private static readonly int[] PointsPerClear = { 0, 100, 250, 450, 700, 1000 };

    /// <summary>Points for clearing rows with one piece; clearing several at once pays more than one by one.</summary>
    /// <param name="lines">Rows cleared together (0 to 5, the tallest piece has 4 blocks).</param>
    public static int PointsFor(int lines) => PointsPerClear[lines];

    /// <summary>The stats after one more piece.</summary>
    /// <param name="lines">Rows it cleared.</param>
    public PlayerStats AfterPiece(int lines) =>
        new(Pieces + 1, Lines + lines, Score + PointsPerPiece + PointsFor(lines));
}
