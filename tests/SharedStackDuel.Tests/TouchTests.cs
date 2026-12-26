using System;
using SharedStackDuel.Core;
using SharedStackDuel.Input;
using SharedStackDuel.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace SharedStackDuel.Tests;

public class PieceTouchTests
{
    private const int LastColumn = 9;
    private const float Frame = 1f / 60f;
    private static readonly Vector2 Right = new(1000f, 400f);

    private readonly PieceTouch _touch = new();

    private DuelCommand Read(Vector2 position, bool started = false, int column = 4, float seconds = Frame, int id = 1) =>
        _touch.Read(new[] { new TouchPoint(id, started, position) }, column, LastColumn, seconds);

    private DuelCommand Lift(int column = 4) => _touch.Read(Array.Empty<TouchPoint>(), column, LastColumn, Frame);

    [Theory]
    [InlineData(1000f, 1)]
    [InlineData(200f, -1)]
    public void A_tap_turns_and_the_half_of_the_screen_says_which_way(float x, int turn)
    {
        Assert.Equal(DuelCommand.None, Read(new Vector2(x, 400f), started: true));
        Assert.Equal(DuelCommand.None, Read(new Vector2(x + 8f, 405f)));
        Assert.Equal(new DuelCommand(Turn: turn), Lift());
        Assert.Equal(DuelCommand.None, Lift());
    }

    [Fact]
    public void A_drag_carries_the_piece_until_it_reaches_the_column_of_the_finger()
    {
        Read(Right, started: true);
        var finger = Right + new Vector2(PieceTouch.PixelsPerColumn * 2f, 0f);

        Assert.Equal(1, Read(finger, column: 4).Move);
        Assert.Equal(1, Read(finger, column: 5).Move);
        Assert.Equal(0, Read(finger, column: 6).Move);
        Assert.Equal(-1, Read(Right, column: 6).Move);
        Assert.Equal(DuelCommand.None, Lift());
    }

    [Fact]
    public void Past_the_wall_turning_back_answers_at_once()
    {
        Read(Right, started: true);
        var far = Right + new Vector2(PieceTouch.PixelsPerColumn * 6f, 0f);
        Assert.Equal(1, Read(far, column: 4).Move);
        Assert.Equal(0, Read(far, column: LastColumn).Move);

        Assert.Equal(-1, Read(far - new Vector2(PieceTouch.PixelsPerColumn, 0f), column: LastColumn).Move);
    }

    [Fact]
    public void A_quick_flick_down_drops_and_a_slow_pull_only_speeds_up()
    {
        Read(Right, started: true);
        Assert.False(Read(Right + new Vector2(5f, 90f)).FallFaster);
        Assert.Equal(new DuelCommand(Drop: true), Lift());

        Read(Right, started: true);
        Assert.True(Read(Right + new Vector2(5f, 90f), seconds: 0.4f).FallFaster);
        Assert.Equal(DuelCommand.None, Lift());
    }

    [Fact]
    public void A_crooked_drag_never_drops()
    {
        Read(Right, started: true);
        Read(Right + new Vector2(40f, 10f));
        Assert.False(Read(Right + new Vector2(45f, 200f)).FallFaster);
        Assert.False(Lift().Drop);
    }

    [Fact]
    public void A_finger_from_another_turn_does_nothing()
    {
        Read(Right, started: true);
        _touch.Reset();

        Assert.Equal(DuelCommand.None, Read(Right + new Vector2(0f, 90f)));
        Assert.Equal(DuelCommand.None, Lift());
    }

    [Fact]
    public void The_other_hand_can_turn_during_a_drag()
    {
        Read(Right, started: true);
        Read(Right + new Vector2(50f, 0f));
        var drag = new TouchPoint(1, false, Right + new Vector2(50f, 0f));
        _touch.Read(new[] { drag, new TouchPoint(2, true, new Vector2(200f, 500f)) }, 5, LastColumn, Frame);

        Assert.Equal(new DuelCommand(Turn: -1), _touch.Read(new[] { drag }, 5, LastColumn, Frame));
    }

    [Fact]
    public void The_pause_button_does_not_turn_the_piece()
    {
        Read(TouchLayout.Pause, started: true);

        Assert.Equal(DuelCommand.None, Lift());
    }
}

public class TouchMenuButtonTests
{
    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart + TouchLayout.MenuRoom, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}
