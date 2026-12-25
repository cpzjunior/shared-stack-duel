namespace SharedStackDuel.Core.Controllers;

/// <summary>How a bot ends its turn once the piece is above its place.</summary>
public enum FinishStyle
{
    /// <summary>Waits for gravity. No career rival does it: this one stands for people who never press "drop".</summary>
    Wait,

    /// <summary>Speeds up the fall, which a rival can watch.</summary>
    Hurry,

    /// <summary>Drops the piece at once.</summary>
    Drop,
}

/// <summary>
/// The personality of a computer rival, as numbers. It never cheats: it sees the same preview,
/// presses the same "buttons" and falls at the same speed as a human.
/// </summary>
/// <param name="ReactionSeconds">Time to think at the start of a turn, before the first move.</param>
/// <param name="StepSeconds">Time between two moves or turns: the speed of its fingers.</param>
/// <param name="Sloppiness">Random error added to each grade. 0 always finds its best placement.</param>
/// <param name="SlipChance">Chance (0 to 1) of ending one column off, at the starting speed.</param>
/// <param name="Malice">
/// How much it cares about hurting the next player, from 0 (just builds) to 1 (would leave a
/// terrible stack if the rival suffers more).
/// </param>
/// <param name="Finish">What it does once the piece is in place.</param>
public sealed record BotProfile(
    float ReactionSeconds,
    float StepSeconds,
    float Sloppiness,
    float SlipChance,
    float Malice,
    FinishStyle Finish)
{
    /// <summary>Reaction and step times are multiplied by this while the stack is close to the top.</summary>
    public const float DangerPace = 0.5f;

    /// <summary>A beginner: slow and careless.</summary>
    public static BotProfile Easy { get; } = new(0.8f, 0.2f, 7f, 0.12f, 0f, FinishStyle.Hurry);

    /// <summary>
    /// The beginner again, but letting every piece fall by itself. Bots that always drop made
    /// duels look much shorter than they were for people, so lengths are measured with this one.
    /// </summary>
    public static BotProfile Patient { get; } = Easy with { Finish = FinishStyle.Wait };

    /// <summary>A decent player.</summary>
    public static BotProfile Medium { get; } = new(0.5f, 0.13f, 3f, 0.06f, 0.3f, FinishStyle.Drop);

    /// <summary>A strong player who also plays against you, not only with the stack.</summary>
    public static BotProfile Hard { get; } = new(0.28f, 0.08f, 0.8f, 0.02f, 0.7f, FinishStyle.Drop);
}
