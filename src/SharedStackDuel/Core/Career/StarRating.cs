namespace SharedStackDuel.Core.Career;

/// <summary>The three stars of a career duel. Without a win there are none: survival comes first.</summary>
/// <param name="Win">The duel was won.</param>
/// <param name="Builder">Enough rows were cleared.</param>
/// <param name="Quick">The rival fell early.</param>
public readonly record struct StarRating(bool Win, bool Builder, bool Quick)
{
    /// <summary>How many stars were earned.</summary>
    public int Count => (Win ? 1 : 0) + (Builder ? 1 : 0) + (Quick ? 1 : 0);

    /// <summary>Rates a duel played by player one against a rival.</summary>
    /// <param name="opponent">The rival.</param>
    /// <param name="result">How the duel ended.</param>
    public static StarRating Of(Opponent opponent, DuelResult result)
    {
        var win = result.Winner == Side.One;
        return new StarRating(
            win,
            win && result.One.Lines >= opponent.LinesForStar,
            win && result.Rounds <= opponent.RoundsForStar);
    }
}
