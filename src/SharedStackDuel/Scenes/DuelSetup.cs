using SharedStackDuel.Core;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Localization;
using SharedStackDuel.Settings;

namespace SharedStackDuel.Scenes;

/// <summary>What to play and where to go afterwards.</summary>
/// <param name="Rules">Rules of every duel of the match.</param>
/// <param name="Match">Score of the match, shared by its duels.</param>
/// <param name="Rival">Personality of the computer, or null for a human rival.</param>
/// <param name="Opponent">The career rival, or null in a quick duel.</param>
/// <param name="RivalKind">Rival picked for a quick duel; only used for its name.</param>
/// <param name="ReturnTo">Scene the result screen goes back to.</param>
public sealed record DuelSetup(DuelRules Rules, DuelMatch Match, BotProfile? Rival, Opponent? Opponent, RivalKind RivalKind, IScene ReturnTo)
{
    /// <summary>True when two people play.</summary>
    public bool AgainstHuman => Rival is null;

    /// <summary>A career duel. The player starts, so a loss is never about who went first.</summary>
    /// <param name="opponent">The rival.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public static DuelSetup ForCareer(Opponent opponent, IScene returnTo) =>
        new(opponent.Rules, new DuelMatch(1), opponent.Profile, opponent, RivalKind.Medium, returnTo);

    /// <summary>A quick duel.</summary>
    /// <param name="settings">Choices of the player.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public static DuelSetup ForQuickDuel(QuickDuelSettings settings, IScene returnTo) =>
        new(settings.ToRules(), new DuelMatch(settings.BestOf), settings.RivalProfile, null, settings.Rival, returnTo);

    /// <summary>The same setup with the score back to zero. Whoever did not start last time starts now.</summary>
    public DuelSetup Rematch() => this with
    {
        Match = new DuelMatch(Match.BestOf, Opponent is null ? Match.FirstStarter.Opponent() : Side.One),
    };

    /// <summary>Who went over the top and who got the bonus: the reason behind the final score.</summary>
    /// <param name="result">How the duel ended.</param>
    /// <param name="text">Translations.</param>
    public string DescribeEnd(DuelResult result, Localizer text) =>
        text.Format("duel.reason", NameOf(result.Survivor.Opponent(), text), result.Bonus, NameOf(result.Survivor, text));

    /// <summary>Name of a rival, translated.</summary>
    /// <param name="side">Which one.</param>
    /// <param name="text">Translations.</param>
    public string NameOf(Side side, Localizer text)
    {
        if (side == Side.One)
        {
            return text.Get(AgainstHuman ? "player.one" : "player.you");
        }

        return AgainstHuman ? text.Get("player.two")
            : Opponent is not null ? text.Get($"opponent.{Opponent.Id}.name")
            : text.Format("player.computer", text.Get($"level.{RivalKind}"));
    }
}
