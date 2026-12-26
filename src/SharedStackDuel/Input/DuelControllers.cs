using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Rendering;
using SharedStackDuel.Settings;

namespace SharedStackDuel.Input;

/// <summary>Which half of the keyboard a player uses.</summary>
public enum KeySet
{
    /// <summary>WASD, Q and Space: player one when both share the keyboard.</summary>
    Left,

    /// <summary>Arrows, right Ctrl and Enter: player two.</summary>
    Right,

    /// <summary>Both halves: a player alone at the keyboard picks the favorite one.</summary>
    Both,
}

/// <summary>Creates the controller that matches the device a player chose.</summary>
public static class DuelControllerFactory
{
    /// <summary>Returns a controller for a human player.</summary>
    /// <param name="side">Which player.</param>
    /// <param name="settings">Chosen devices.</param>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="againstHuman">True if the rival is a person too.</param>
    public static IDuelController Create(Side side, GameSettings settings, InputState input, bool againstHuman) =>
        SchemeOf(side, settings) switch
        {
            ControlScheme.Mouse => new MouseDuelController(input),
            ControlScheme.Gamepad => new GamePadDuelController(input, againstHuman ? GamePadOf(side, settings) : PlayerIndex.One),
            ControlScheme.Touch => new TouchDuelController(input),
            _ => new KeyboardDuelController(input, KeySetOf(side, settings, againstHuman)),
        };

    /// <summary>The device of a player.</summary>
    /// <param name="side">Which player.</param>
    /// <param name="settings">Chosen devices.</param>
    public static ControlScheme SchemeOf(Side side, GameSettings settings) =>
        side == Side.One ? settings.Control : settings.ControlTwo;

    /// <summary>The keyboard is only split when two people use it.</summary>
    /// <param name="side">Which player.</param>
    /// <param name="settings">Chosen devices.</param>
    /// <param name="againstHuman">True if the rival is a person too.</param>
    public static KeySet KeySetOf(Side side, GameSettings settings, bool againstHuman)
    {
        var shared = againstHuman && settings.Control == ControlScheme.Keyboard && settings.ControlTwo == ControlScheme.Keyboard;
        return !shared ? KeySet.Both : side == Side.One ? KeySet.Left : KeySet.Right;
    }

    /// <summary>Player two only needs the second gamepad when player one holds the first.</summary>
    /// <param name="side">Which player.</param>
    /// <param name="settings">Chosen devices.</param>
    public static PlayerIndex GamePadOf(Side side, GameSettings settings) =>
        side == Side.Two && settings.Control == ControlScheme.Gamepad ? PlayerIndex.Two : PlayerIndex.One;
}

/// <summary>
/// Turns a held direction into moves: one at once, a short wait, then a steady stream. The
/// wait is what lets a quick tap move exactly one column. How fast the stream goes is a rule
/// (<see cref="Duel.MoveInterval"/>), the same for every device.
/// </summary>
public sealed class AutoRepeat
{
    /// <summary>Wait between the first move and the stream.</summary>
    public const float DelaySeconds = 0.17f;

    private int _direction;
    private float _held;

    /// <summary>Returns the move for this frame.</summary>
    /// <param name="direction">Direction held now: -1, 0 or 1.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public int Update(int direction, float deltaSeconds)
    {
        if (direction != _direction)
        {
            _direction = direction;
            _held = 0f;
            return direction;
        }

        _held += deltaSeconds;
        return _held >= DelaySeconds ? direction : 0;
    }
}

/// <summary>Plays with one or both halves of the keyboard.</summary>
public sealed class KeyboardDuelController : IDuelController
{
    private readonly InputState _input;
    private readonly bool _left;
    private readonly bool _right;
    private readonly AutoRepeat _repeat = new();

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="keys">Which keys to listen to.</param>
    public KeyboardDuelController(InputState input, KeySet keys)
    {
        _input = input;
        _left = keys != KeySet.Right;
        _right = keys != KeySet.Left;
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        var direction = (IsDown(Keys.D, Keys.Right) ? 1 : 0) - (IsDown(Keys.A, Keys.Left) ? 1 : 0);
        var turn = (Pressed(Keys.W, Keys.Up) ? 1 : 0) - (Pressed(Keys.Q, Keys.RightControl) ? 1 : 0);

        // Alt+Enter toggles fullscreen; it must not throw the piece down too.
        var drop = Pressed(Keys.Space, Keys.Enter) && !_input.IsAltDown;
        return new DuelCommand(_repeat.Update(direction, deltaSeconds), turn, IsDown(Keys.S, Keys.Down), drop);
    }

    private bool IsDown(Keys left, Keys right) => (_left && _input.IsDown(left)) || (_right && _input.IsDown(right));

    private bool Pressed(Keys left, Keys right) => (_left && _input.Pressed(left)) || (_right && _input.Pressed(right));
}

/// <summary>
/// The piece follows the cursor one column at a time. Left button drops, right button or the
/// wheel turns, and holding the middle button speeds up the fall.
/// </summary>
public sealed class MouseDuelController : IDuelController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public MouseDuelController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        if (duel.Piece is not { } piece)
        {
            return DuelCommand.None;
        }

        var width = piece.Orientation.Width;
        var target = BoardLayout.For(duel.Board).ColumnFor(_input.MousePosition.X, width);
        var turn = _input.RightClicked ? 1 : Math.Sign(_input.ScrollDelta);
        return new DuelCommand(Math.Sign(target - piece.X), turn, _input.MiddleHeld, _input.LeftClicked);
    }
}

/// <summary>D-pad or left stick to move, A or B to turn, X or up to drop, down to fall faster.</summary>
public sealed class GamePadDuelController : IDuelController
{
    private readonly InputState _input;
    private readonly PlayerIndex _player;
    private readonly AutoRepeat _repeat = new();

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="player">Which gamepad.</param>
    public GamePadDuelController(InputState input, PlayerIndex player)
    {
        _input = input;
        _player = player;
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        var direction = (IsDown(Buttons.DPadRight, Buttons.LeftThumbstickRight) ? 1 : 0)
            - (IsDown(Buttons.DPadLeft, Buttons.LeftThumbstickLeft) ? 1 : 0);
        var turn = (_input.Pressed(Buttons.A, _player) ? 1 : 0) - (_input.Pressed(Buttons.B, _player) ? 1 : 0);
        var drop = _input.Pressed(Buttons.X, _player) || _input.Pressed(Buttons.DPadUp, _player);
        return new DuelCommand(
            _repeat.Update(direction, deltaSeconds),
            turn,
            IsDown(Buttons.DPadDown, Buttons.LeftThumbstickDown),
            drop);
    }

    private bool IsDown(Buttons first, Buttons second) => _input.IsDown(first, _player) || _input.IsDown(second, _player);
}

/// <summary>Gestures anywhere on the screen. The gestures themselves are in <see cref="PieceTouch"/>.</summary>
public sealed class TouchDuelController : IDuelController
{
    private readonly InputState _input;
    private readonly PieceTouch _touch = new();
    private int _turnNumber;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public TouchDuelController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        if (duel.TurnNumber != _turnNumber)
        {
            // The finger that ended the last turn, or that of the other player, does not play this one.
            _turnNumber = duel.TurnNumber;
            _touch.Reset();
        }

        var width = duel.Piece?.Orientation.Width ?? 0;
        return _touch.Read(_input.Touches, duel.Piece?.X, duel.Board.Width - width, deltaSeconds);
    }
}

/// <summary>Helpers to describe a control scheme on screen.</summary>
public static class ControlSchemes
{
    /// <summary>Translation key of the scheme's name.</summary>
    /// <param name="scheme">The scheme.</param>
    public static string NameKey(ControlScheme scheme) => scheme switch
    {
        ControlScheme.Mouse => "control.mouse",
        ControlScheme.Gamepad => "control.gamepad",
        ControlScheme.Keyboard => "control.keyboard",
        ControlScheme.Touch => "control.touch",
        _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown control scheme."),
    };

    /// <summary>Translation key of the scheme's help line.</summary>
    /// <param name="scheme">The scheme.</param>
    /// <param name="keys">Which half of the keyboard, for the keyboard scheme.</param>
    public static string HelpKey(ControlScheme scheme, KeySet keys = KeySet.Both) =>
        scheme == ControlScheme.Keyboard ? $"control.keyboard.help.{keys}" : NameKey(scheme) + ".help";
}
