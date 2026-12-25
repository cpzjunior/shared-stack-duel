using System;
using SharedStackDuel.Core.Controllers;

namespace SharedStackDuel.Core.Simulation;

/// <summary>
/// A player with a trick: drops every piece in the middle, where new pieces come in, and plays
/// normally only when that would go over the top. A real player beat every rival like this, so
/// the simulator now checks that the trick is not better than playing well.
/// </summary>
public sealed class MiddlePlayer : IDuelController
{
    private readonly DuelBot _fallback;

    /// <summary>Creates the player.</summary>
    /// <param name="profile">How it plays when the middle is full.</param>
    /// <param name="seed">Seed of its mistakes.</param>
    public MiddlePlayer(BotProfile profile, int seed)
    {
        _fallback = new DuelBot(profile, seed);
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        // Asked on every frame, so its plan is ready when it is needed.
        var normal = _fallback.GetCommand(duel, deltaSeconds);
        if (duel.Piece is not { } piece || duel.Phase != DuelPhase.Falling)
        {
            return DuelCommand.None;
        }

        var middle = piece with { X = (duel.Board.Width - piece.Orientation.Width) / 2 };
        if (duel.Board.Dropped(middle).Y < 0)
        {
            return normal;
        }

        return piece.X == middle.X ? new DuelCommand(Drop: true) : new DuelCommand(Move: Math.Sign(middle.X - piece.X));
    }
}
