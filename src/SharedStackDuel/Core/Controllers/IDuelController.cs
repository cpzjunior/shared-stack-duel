namespace SharedStackDuel.Core.Controllers;

/// <summary>
/// Whoever decides what a rival does: a keyboard, a mouse, a gamepad or the computer. The duel
/// does not know which one it is (the Strategy pattern).
/// </summary>
public interface IDuelController
{
    /// <summary>Called once per frame during this rival's turn.</summary>
    /// <param name="duel">The duel, to look at.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    DuelCommand GetCommand(IDuelView duel, float deltaSeconds);
}
