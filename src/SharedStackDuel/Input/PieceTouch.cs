using System;
using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core;
using SharedStackDuel.Rendering;
using Microsoft.Xna.Framework;

namespace SharedStackDuel.Input;

/// <summary>
/// Turns fingers into moves of the piece. A drag to the side carries it, a tap turns it, a quick
/// flick down drops it and a slow pull down speeds up the fall. The drag counts from where the
/// finger landed, not from the piece, so the hand never has to cover the board. Each gesture
/// chooses one axis and keeps it: a crooked drag can't drop a piece by accident, which could not
/// be undone. Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class PieceTouch
{
    /// <summary>How far a finger goes to carry the piece by one column: a bit more than a square, for precision.</summary>
    public const float PixelsPerColumn = 42f;

    /// <summary>A finger that went less than this is still a tap.</summary>
    public const float TapRadius = 22f;

    /// <summary>Longest gesture that counts as a tap or a flick.</summary>
    public const float QuickSeconds = 0.3f;

    /// <summary>Shortest way down of a flick.</summary>
    public const float FlickLength = 60f;

    private readonly List<Finger> _fingers = new();

    private enum Axis
    {
        None,
        Side,
        Down,
    }

    /// <summary>Forgets the fingers: what is on the screen now belonged to another turn.</summary>
    public void Reset() => _fingers.Clear();

    /// <summary>Reads the fingers of one frame.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="column">Column of the piece now, or null if there is none.</param>
    /// <param name="lastColumn">Rightmost column where the piece fits.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public DuelCommand Read(IReadOnlyList<TouchPoint> touches, int? column, int lastColumn, float deltaSeconds)
    {
        var turn = 0;
        var drop = false;
        for (var i = _fingers.Count - 1; i >= 0; i--)
        {
            var finger = _fingers[i];

            // A finger that starts again with the same number is another finger.
            if (touches.Any(touch => touch.Id == finger.Id && !touch.Started))
            {
                continue;
            }

            _fingers.RemoveAt(i);
            var isQuick = finger.Seconds <= QuickSeconds;
            turn = isQuick && finger.Axis == Axis.None ? TouchLayout.TurnOf(finger.Start) : turn;
            drop |= isQuick && finger.Axis == Axis.Down && finger.Position.Y - finger.Start.Y >= FlickLength;
        }

        foreach (var touch in touches)
        {
            if (touch.Started && !TouchLayout.IsOnPause(touch.Position))
            {
                _fingers.Add(new Finger(touch.Id, touch.Position));
            }
            else if (_fingers.Find(finger => finger.Id == touch.Id) is { } finger)
            {
                finger.MoveTo(touch.Position, deltaSeconds);
            }
        }

        var move = 0;
        if (column is { } now && _fingers.Find(finger => finger.Axis == Axis.Side) is { } dragging)
        {
            move = Math.Sign(dragging.ColumnFor(now, lastColumn) - now);
        }

        var faster = _fingers.Exists(finger => finger.Axis == Axis.Down && finger.Seconds > QuickSeconds);
        return new DuelCommand(move, turn, faster, drop);
    }

    /// <summary>One finger, from the moment it lands.</summary>
    private sealed class Finger
    {
        private int? _firstColumn;
        private float _dragStart;

        public Finger(int id, Vector2 start)
        {
            Id = id;
            Start = Position = start;
            _dragStart = start.X;
        }

        public int Id { get; }

        public Vector2 Start { get; }

        public Vector2 Position { get; private set; }

        public float Seconds { get; private set; }

        public Axis Axis { get; private set; }

        public void MoveTo(Vector2 position, float deltaSeconds)
        {
            Position = position;
            Seconds += deltaSeconds;
            var way = position - Start;
            if (Axis == Axis.None && way.Length() >= TapRadius)
            {
                Axis = way.Y > MathF.Abs(way.X) ? Axis.Down : Axis.Side;
            }
        }

        /// <summary>
        /// Column where the finger wants the piece. Past a wall the start of the drag follows the
        /// finger, so turning back answers at once.
        /// </summary>
        public int ColumnFor(int column, int lastColumn)
        {
            _firstColumn ??= column;
            var first = _firstColumn.Value;
            var steps = Math.Clamp((Position.X - _dragStart) / PixelsPerColumn, -first, Math.Max(0, lastColumn - first));
            _dragStart = Position.X - steps * PixelsPerColumn;
            return first + (int)MathF.Round(steps);
        }
    }
}
