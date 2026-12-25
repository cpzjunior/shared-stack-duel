using System;
using System.Collections.Generic;
using System.Linq;

namespace SharedStackDuel.Core.Career;

/// <summary>The best a player has done against a rival.</summary>
public sealed class OpponentRecord
{
    /// <summary>True once the builder star was earned.</summary>
    public bool Builder { get; set; }

    /// <summary>True once the quick star was earned.</summary>
    public bool Quick { get; set; }

    /// <summary>Best score in a won duel.</summary>
    public int BestScore { get; set; }

    /// <summary>Duels won.</summary>
    public int Wins { get; set; }

    /// <summary>Duels lost.</summary>
    public int Losses { get; set; }

    /// <summary>Stars earned so far, in one or more duels.</summary>
    public int Stars => (Wins > 0 ? 1 : 0) + (Builder ? 1 : 0) + (Quick ? 1 : 0);
}

/// <summary>What a finished duel changed in the career.</summary>
/// <param name="NewStars">Stars that were missing before.</param>
/// <param name="NewBestScore">True if the score beat the record.</param>
/// <param name="Unlocked">Rival opened by this win, if any.</param>
public sealed record CareerUpdate(int NewStars, bool NewBestScore, OpponentId? Unlocked);

/// <summary>
/// The career, saved as JSON. Beating a rival opens the next one. Stars add up over several
/// duels, so each one can be a goal of its own.
/// </summary>
public sealed class CareerProgress
{
    /// <summary>Records per rival; a missing entry means never played.</summary>
    public Dictionary<OpponentId, OpponentRecord> Records { get; set; } = new();

    /// <summary>Stars won against all rivals.</summary>
    public int TotalStars => Records.Values.Sum(record => record.Stars);

    /// <summary>True once the champion was beaten.</summary>
    public bool IsChampion => RecordOf(OpponentId.Keystone).Wins > 0;

    /// <summary>Record against a rival (an empty one if never played).</summary>
    /// <param name="id">Which rival.</param>
    public OpponentRecord RecordOf(OpponentId id) => Records.TryGetValue(id, out var record) ? record : new OpponentRecord();

    /// <summary>True if the rival can be challenged: the first one always, the others after beating the one before.</summary>
    /// <param name="id">Which rival.</param>
    public bool IsUnlocked(OpponentId id) => id == OpponentId.Pip || RecordOf(id - 1).Wins > 0;

    /// <summary>Stores a duel and reports what changed.</summary>
    /// <param name="id">The rival.</param>
    /// <param name="result">How it ended.</param>
    public CareerUpdate Record(OpponentId id, DuelResult result)
    {
        if (!Records.TryGetValue(id, out var record))
        {
            record = new OpponentRecord();
            Records[id] = record;
        }

        var rating = StarRating.Of(OpponentCatalog.Get(id), result);
        if (!rating.Win)
        {
            record.Losses++;
            return new CareerUpdate(0, false, null);
        }

        var starsBefore = record.Stars;
        var firstWin = record.Wins == 0;
        record.Wins++;
        record.Builder |= rating.Builder;
        record.Quick |= rating.Quick;
        var newBest = result.One.Score > record.BestScore;
        record.BestScore = Math.Max(record.BestScore, result.One.Score);
        return new CareerUpdate(record.Stars - starsBefore, newBest, firstWin ? OpponentCatalog.Next(id) : null);
    }

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    public void Sanitize()
    {
        Records = (Records ?? new Dictionary<OpponentId, OpponentRecord>())
            .Where(pair => Enum.IsDefined(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var record in Records.Values)
        {
            record.Wins = Math.Max(0, record.Wins);
            record.Losses = Math.Max(0, record.Losses);
            record.BestScore = Math.Max(0, record.BestScore);

            // Extra stars only exist together with a win.
            record.Builder &= record.Wins > 0;
            record.Quick &= record.Wins > 0;
        }
    }
}
