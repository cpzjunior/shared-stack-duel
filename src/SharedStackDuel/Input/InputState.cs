using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace SharedStackDuel.Input;

/// <summary>
/// Snapshot of keyboard, mouse and gamepad for the current and the previous frame.
/// Comparing both frames tells "just pressed" apart from "being held".
/// It also exposes game-level actions (MenuUp, Confirm, Pause...), so scenes never check
/// raw keys and remapping controls later only touches this class.
/// </summary>
public sealed class InputState
{
    /// <summary>
    /// Systems also report a finger as a mouse, some of them only after it leaves the screen.
    /// The mouse is ignored this long after a touch (half a second), or a tap would count twice.
    /// </summary>
    private const int MouseSilenceFrames = 30;

    private readonly Queue<char> _pendingCharacters = new();
    private readonly List<char> _typedCharacters = new();
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private readonly List<TouchPoint> _touches = new();
    private MouseState _rawMouse;
    private bool _tapped;
    private int _framesSinceTouch = MouseSilenceFrames;
    private GamePadState _pad;
    private GamePadState _previousPad;
    private GamePadState _secondPad;
    private GamePadState _previousSecondPad;

    /// <summary>Fingers on the screen, in virtual-screen coordinates.</summary>
    public IReadOnlyList<TouchPoint> Touches => _touches;

    /// <summary>True while the player uses a finger: until the mouse, the keyboard or the gamepad is used.</summary>
    public bool UsingTouch { get; private set; }

    /// <summary>Mouse (or finger) position in virtual-screen coordinates (1280x720).</summary>
    public Vector2 MousePosition { get; private set; }

    /// <summary>True if the mouse moved since the previous frame.</summary>
    public bool MouseMoved { get; private set; }

    /// <summary>True if a gamepad is plugged in.</summary>
    public bool IsGamePadConnected => _pad.IsConnected;

    /// <summary>True if a second gamepad is plugged in.</summary>
    public bool IsSecondGamePadConnected => _secondPad.IsConnected;

    /// <summary>Printable characters typed this frame (for text fields), already filtered.</summary>
    public IReadOnlyList<char> TypedCharacters => _typedCharacters;

    /// <summary>Left mouse button (or a finger) went down this frame.</summary>
    public bool LeftClicked => _tapped ||
        (_mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released);

    /// <summary>Right mouse button went down this frame.</summary>
    public bool RightClicked =>
        _mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;

    /// <summary>Middle mouse button is held.</summary>
    public bool MiddleHeld => _mouse.MiddleButton == ButtonState.Pressed;

    /// <summary>Mouse wheel movement this frame (positive = up).</summary>
    public int ScrollDelta => _mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    /// <summary>Up in menus: arrow, W, D-pad or stick.</summary>
    public bool MenuUp => NavigateUp || Pressed(Keys.W);

    /// <summary>Down in menus: arrow, S, D-pad or stick.</summary>
    public bool MenuDown => NavigateDown || Pressed(Keys.S);

    /// <summary>Up without letter keys, for when a text field is being typed into.</summary>
    public bool NavigateUp => Pressed(Keys.Up) || Pressed(Buttons.DPadUp) || Pressed(Buttons.LeftThumbstickUp);

    /// <summary>Down without letter keys, for when a text field is being typed into.</summary>
    public bool NavigateDown => Pressed(Keys.Down) || Pressed(Buttons.DPadDown) || Pressed(Buttons.LeftThumbstickDown);

    /// <summary>Decrease a value in menus.</summary>
    public bool MenuLeft => Pressed(Keys.Left) || Pressed(Keys.A) || Pressed(Buttons.DPadLeft) || Pressed(Buttons.LeftThumbstickLeft);

    /// <summary>Increase a value in menus.</summary>
    public bool MenuRight => Pressed(Keys.Right) || Pressed(Keys.D) || Pressed(Buttons.DPadRight) || Pressed(Buttons.LeftThumbstickRight);

    /// <summary>Confirm: Enter, Space or the A button.</summary>
    public bool Confirm => ConfirmWithoutSpace || Pressed(Keys.Space);

    /// <summary>Confirm without Space, for when Space must type a space in a text field.</summary>
    public bool ConfirmWithoutSpace => Pressed(Keys.Enter) || Pressed(Buttons.A);

    /// <summary>Go back: Esc or the B / Back buttons.</summary>
    public bool Back => Pressed(Keys.Escape) || Pressed(Buttons.B) || Pressed(Buttons.Back);

    /// <summary>Pause a duel: Esc, P, Start or the "back" of a phone.</summary>
    public bool Pause => Pressed(Keys.Escape) || Pressed(Keys.P) || Pressed(Buttons.Start) || Pressed(Buttons.Start, PlayerIndex.Two) || (UsingTouch && Pressed(Buttons.Back));

    /// <summary>Erase the last typed character.</summary>
    public bool Erase => Pressed(Keys.Back);

    /// <summary>Debug only: win the duel at once (F9).</summary>
    public bool DebugForceWin => Pressed(Keys.F9);

    /// <summary>Debug only: lose the duel at once (F10).</summary>
    public bool DebugForceLoss => Pressed(Keys.F10);

    /// <summary>Save a screenshot of the game screen: F2.</summary>
    public bool Screenshot => Pressed(Keys.F2);

    /// <summary>Start or stop recording a video of the game screen: F3.</summary>
    public bool ToggleRecording => Pressed(Keys.F3);

    /// <summary>True while either Alt key is held.</summary>
    public bool IsAltDown => IsDown(Keys.LeftAlt) || IsDown(Keys.RightAlt);

    /// <summary>Toggle fullscreen: F11 or Alt+Enter.</summary>
    public bool FullscreenToggle =>
        Pressed(Keys.F11) || (IsAltDown && Pressed(Keys.Enter));

    /// <summary>
    /// Receives a character from the window's text input event. Characters arrive between
    /// frames, so they are queued and published on the next <see cref="Update"/>.
    /// </summary>
    /// <param name="character">The typed character.</param>
    public void EnqueueTypedCharacter(char character)
    {
        // Control characters (backspace, enter, tab) are handled as keys, not text.
        if (!char.IsControl(character))
        {
            _pendingCharacters.Enqueue(character);
        }
    }

    /// <summary>Starts in touch mode, on systems where a finger is the usual control.</summary>
    public void ExpectTouch() => UsingTouch = true;

    /// <summary>Reads the devices. Called once per frame, before the scenes update.</summary>
    /// <param name="windowIsActive">False while the window is in the background: input is then ignored.</param>
    /// <param name="screenToVirtual">Converts window pixels to virtual-screen coordinates.</param>
    public void Update(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        _previousPad = _pad;
        _previousSecondPad = _secondPad;
        _typedCharacters.Clear();
        ReadTouches(windowIsActive, screenToVirtual);

        if (windowIsActive)
        {
            _keyboard = Keyboard.GetState();
            ReadMouse();
            _pad = GamePad.GetState(PlayerIndex.One);
            _secondPad = GamePad.GetState(PlayerIndex.Two);
            _typedCharacters.AddRange(_pendingCharacters);
        }
        else
        {
            _keyboard = default;
            _pad = default;
            _secondPad = default;
        }

        _pendingCharacters.Clear();

        // The "back" of a phone arrives as a gamepad button, but there is no gamepad.
        var padUsed = _pad.DPad != default || (_pad.Buttons != default && !_pad.IsButtonDown(Buttons.Back));
        if (_keyboard.GetPressedKeyCount() > 0 || padUsed)
        {
            UsingTouch = false;
        }

        var position = _touches.Count > 0 ? _touches[0].Position
            : UsingTouch ? MousePosition
            : screenToVirtual(_mouse.Position);
        MouseMoved = position != MousePosition;
        MousePosition = position;
    }
    /// <summary>Reads the fingers. Only the ones that are down matter; a lifted finger just disappears.</summary>
    private void ReadTouches(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _touches.Clear();
        _tapped = false;
        _framesSinceTouch = Math.Min(_framesSinceTouch + 1, MouseSilenceFrames);

        // Read even in the background, so an old touch does not show up later as a new one.
        var state = TouchPanel.GetState();
        if (!windowIsActive)
        {
            return;
        }

        foreach (var touch in state)
        {
            if (touch.State is TouchLocationState.Pressed or TouchLocationState.Moved)
            {
                var started = touch.State == TouchLocationState.Pressed;
                _touches.Add(new TouchPoint(touch.Id, started, screenToVirtual(touch.Position.ToPoint())));
                _tapped |= started && _touches.Count == 1;
            }
        }

        if (_touches.Count > 0)
        {
            UsingTouch = true;
            _framesSinceTouch = 0;
        }
    }

    /// <summary>Reads the mouse, unless what it reports is really a finger.</summary>
    private void ReadMouse()
    {
        var raw = Mouse.GetState();
        var changed = raw != _rawMouse;
        _rawMouse = raw;

        if (_framesSinceTouch < MouseSilenceFrames)
        {
            _mouse = default;
            return;
        }

        _mouse = raw;
        UsingTouch &= !changed;
    }


    /// <summary>True while a key is held.</summary>
    /// <param name="key">The key.</param>
    public bool IsDown(Keys key) => _keyboard.IsKeyDown(key);

    /// <summary>True while a gamepad button is held.</summary>
    /// <param name="button">The button.</param>
    public bool IsDown(Buttons button) => _pad.IsButtonDown(button);

    /// <summary>True only on the frame a key goes down.</summary>
    /// <param name="key">The key.</param>
    public bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    /// <summary>True only on the frame a gamepad button goes down.</summary>
    /// <param name="button">The button.</param>
    public bool Pressed(Buttons button) => _pad.IsButtonDown(button) && !_previousPad.IsButtonDown(button);

    /// <summary>True while a button is held on one of the two gamepads.</summary>
    /// <param name="button">The button.</param>
    /// <param name="player">Which gamepad: one or two.</param>
    public bool IsDown(Buttons button, PlayerIndex player) =>
        (player == PlayerIndex.Two ? _secondPad : _pad).IsButtonDown(button);

    /// <summary>True only on the frame a button goes down on one of the two gamepads.</summary>
    /// <param name="button">The button.</param>
    /// <param name="player">Which gamepad: one or two.</param>
    public bool Pressed(Buttons button, PlayerIndex player) =>
        IsDown(button, player) && !(player == PlayerIndex.Two ? _previousSecondPad : _previousPad).IsButtonDown(button);
}
