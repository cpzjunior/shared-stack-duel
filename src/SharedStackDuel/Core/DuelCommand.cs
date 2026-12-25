namespace SharedStackDuel.Core;

/// <summary>
/// What a controller wants this frame. Keyboard, mouse, gamepad and the computer all speak
/// this language, and <see cref="Duel"/> applies the same limits to all of them.
/// </summary>
/// <param name="Move">-1 for one column left, 1 for right, 0 to stay.</param>
/// <param name="Turn">1 to turn clockwise, -1 counterclockwise, 0 for no turn.</param>
/// <param name="FallFaster">True while the player wants the piece to come down quicker.</param>
/// <param name="Drop">True to send the piece straight to the bottom and end the turn.</param>
public readonly record struct DuelCommand(int Move = 0, int Turn = 0, bool FallFaster = false, bool Drop = false)
{
    /// <summary>No action: the piece just falls.</summary>
    public static DuelCommand None => default;
}
