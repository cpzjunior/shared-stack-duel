using System;

namespace SharedStackDuel.Scenes;

/// <summary>Moments when a computer rival has something to say.</summary>
public enum BanterMoment
{
    /// <summary>The duel starts.</summary>
    Start,

    /// <summary>The rival completed rows.</summary>
    Proud,

    /// <summary>The player completed rows.</summary>
    Impressed,

    /// <summary>The stack is close to the top.</summary>
    Nervous,
}

/// <summary>
/// Picks what the rival says. The choice is made once, when something happens, and stored:
/// picking inside <c>Draw</c> would show a different line in every frame.
/// </summary>
public sealed class Banter
{
    /// <summary>Lines per moment in the translation files.</summary>
    public const int LinesPerMoment = 3;

    private const float ShowSeconds = 3.2f;

    private readonly Random _random = new();
    private int _lastLine = -1;
    private float _timer;

    /// <summary>Translation key of the current line, or null when the rival is quiet.</summary>
    public string? Key { get; private set; }

    /// <summary>Says something, never the same line number twice in a row.</summary>
    /// <param name="moment">What happened.</param>
    public void Say(BanterMoment moment)
    {
        int line;
        do
        {
            line = _random.Next(LinesPerMoment);
        }
        while (line == _lastLine);

        _lastLine = line;
        _timer = ShowSeconds;
        Key = KeyOf(moment, line);
    }

    /// <summary>Hides the line after a while.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _timer -= deltaSeconds;
        if (_timer <= 0f)
        {
            Key = null;
        }
    }

    /// <summary>Translation key of a line.</summary>
    /// <param name="moment">What happened.</param>
    /// <param name="line">Line number, from 0.</param>
    public static string KeyOf(BanterMoment moment, int line) => $"banter.{moment}.{line + 1}";
}
