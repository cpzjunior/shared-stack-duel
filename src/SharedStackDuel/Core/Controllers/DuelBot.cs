using System;
using System.Collections.Generic;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core.Controllers;

/// <summary>A place to put a piece.</summary>
/// <param name="Rotation">Quarter turns clockwise.</param>
/// <param name="X">Column of the left side of the box.</param>
/// <param name="Grade">How good the bot thinks it is.</param>
public readonly record struct Placement(int Rotation, int X, float Grade);

/// <summary>
/// The computer player. Each turn it imagines every straight drop, grades the stack that would
/// remain, thinks about what the rival could do with it, and then plays the chosen placement
/// with human-like delays.
/// </summary>
public sealed class DuelBot : IDuelController
{
    /// <summary>Placements good enough to study the rival's answer; the others are not worth the time.</summary>
    private const int StudiedPlacements = 8;

    /// <summary>Grade per point: 100 points are worth a bit less than a hole in the stack.</summary>
    private const float PointGrade = 0.02f;

    /// <summary>Grade of ending the duel with a lead that the bonus cannot beat.</summary>
    private const float Victory = 10000f;

    /// <summary>Added to placements the bot has no time to reach: worse than any stack, better than losing for sure.</summary>
    private const float OutOfReach = -4000f;

    private readonly BotProfile _profile;
    private readonly Random _random;
    private int _plannedTurn = -1;
    private int _targetRotation;
    private int _targetX;
    private float _wait;
    private int _lastDistance;
    private bool _blocked;

    /// <summary>Creates a bot.</summary>
    /// <param name="profile">Its personality.</param>
    /// <param name="seed">Seed of its mistakes, so simulations can be repeated.</param>
    public DuelBot(BotProfile profile, int seed)
    {
        _profile = profile;
        _random = new Random(seed);
    }

    /// <inheritdoc />
    public DuelCommand GetCommand(IDuelView duel, float deltaSeconds)
    {
        if (duel.Piece is not { } piece || duel.Phase != DuelPhase.Falling)
        {
            return DuelCommand.None;
        }

        if (duel.TurnNumber != _plannedTurn)
        {
            Plan(duel, piece);
        }

        _wait -= deltaSeconds;
        if (_wait > 0f)
        {
            return DuelCommand.None;
        }

        _wait = _profile.StepSeconds;
        var turns = (_targetRotation - piece.Rotation + PieceShape.OrientationCount) % PieceShape.OrientationCount;
        if (turns != 0 && !_blocked)
        {
            // Three quarter turns to the right are one to the left.
            return new DuelCommand(Turn: turns == 3 ? -1 : 1);
        }

        var distance = _targetX - piece.X;
        if (distance != 0 && !_blocked)
        {
            // If the last push did not move the piece, the stack is in the way: accept the place.
            _blocked = distance == _lastDistance;
            _lastDistance = distance;
            if (!_blocked)
            {
                return new DuelCommand(Move: Math.Sign(distance));
            }
        }

        if (_profile.Finish == FinishStyle.Drop)
        {
            return new DuelCommand(Drop: true);
        }

        // From here on it only holds "faster": no more waiting between frames.
        _wait = 0f;
        return new DuelCommand(FallFaster: _profile.Finish == FinishStyle.Hurry);
    }

    /// <summary>Every straight drop of a shape, graded by the stack it leaves (without mistakes).</summary>
    /// <param name="board">The current stack.</param>
    /// <param name="shape">The shape to place.</param>
    /// <param name="overTheTop">Grade of landing above the top: a defeat, unless the player leads by a lot.</param>
    public static IReadOnlyList<Placement> GradePlacements(Board board, PieceShape shape, float overTheTop = StackEvaluator.Defeat)
    {
        var placements = new List<Placement>();
        ForEachDrop(board, shape, (rotation, x, after, lines, inside) =>
            placements.Add(new Placement(rotation, x, inside ? StackEvaluator.Grade(after) + PlayerStats.PointsFor(lines) * PointGrade : overTheTop)));
        return placements;
    }

    private void Plan(IDuelView duel, FallingPiece piece)
    {
        _plannedTurn = duel.TurnNumber;
        _wait = _profile.ReactionSeconds;
        _lastDistance = int.MaxValue;
        _blocked = false;

        var best = Choose(duel, piece.Shape);
        _targetRotation = best.Rotation;
        _targetX = best.X;

        // Fingers slip more often as the game gets faster, as they do for people.
        var rush = duel.Rules.StartSecondsPerRow / duel.Rules.SecondsPerRow(duel.Round);
        if (_random.NextDouble() < _profile.SlipChance * MathF.Sqrt(rush))
        {
            var width = piece.Shape.Orientation(_targetRotation).Width;
            _targetX = Math.Clamp(_targetX + (_random.Next(2) == 0 ? -1 : 1), 0, duel.Board.Width - width);
        }
    }

    private Placement Choose(IDuelView duel, PieceShape shape)
    {
        var graded = GradePlacements(duel.Board, shape, OverTheTopGrade(duel, duel.Turn));
        var placements = new List<Placement>();
        foreach (var placement in graded)
        {
            // Defeats and impossible trips are obvious even to a careless player; the rest may be misjudged.
            var grade = placement.Grade;
            if (grade > StackEvaluator.Defeat)
            {
                grade += CanReach(duel, shape, placement) ? (float)_random.NextDouble() * _profile.Sloppiness : OutOfReach;
            }

            placements.Add(placement with { Grade = grade });
        }

        placements.Sort((a, b) => b.Grade.CompareTo(a.Grade));
        if (_profile.Malice <= 0f || duel.Preview.Count == 0)
        {
            return placements[0];
        }

        var rivalShape = PieceCatalog.Get(duel.Preview[0]);
        var best = placements[0];
        var bestGrade = float.NegativeInfinity;
        for (var i = 0; i < Math.Min(StudiedPlacements, placements.Count); i++)
        {
            var placement = placements[i];
            if (i > 0 && placement.Grade < OutOfReach / 2f)
            {
                break;
            }

            var grade = placement.Grade - _profile.Malice * BestAnswer(duel.Board, shape, placement, rivalShape, OverTheTopGrade(duel, duel.Turn.Opponent()));
            if (grade > bestGrade)
            {
                bestGrade = grade;
                best = placement;
            }
        }

        return best;
    }

    /// <summary>
    /// Estimates if the piece arrives before gravity pushes it into a tower on the way. The
    /// bot follows its own trip: first the turns, then one column at a time, falling meanwhile.
    /// </summary>
    private bool CanReach(IDuelView duel, PieceShape shape, Placement placement)
    {
        var turns = placement.Rotation == 3 ? 1 : placement.Rotation;
        var seconds = _profile.ReactionSeconds + turns * _profile.StepSeconds;
        var piece = FallingPiece.Spawn(shape, duel.Board.Width);
        for (var i = 0; i < turns; i++)
        {
            piece = piece.Turned(placement.Rotation == 3 ? -1 : 1);
        }

        var secondsPerRow = duel.Rules.SecondsPerRow(duel.Round);
        while (true)
        {
            if (!duel.Board.Fits(piece.Moved(0, (int)(seconds / secondsPerRow))))
            {
                return false;
            }

            if (piece.X == placement.X)
            {
                return true;
            }

            piece = piece.Moved(Math.Sign(placement.X - piece.X), 0);
            seconds += _profile.StepSeconds;
        }
    }

    /// <summary>Going over the top gives the other rival a bonus; with a larger lead than that, it still wins.</summary>
    private static float OverTheTopGrade(IDuelView duel, Side side) =>
        duel.StatsOf(side).Score > duel.StatsOf(side.Opponent()).Score + duel.Rules.SurvivorBonus ? Victory : StackEvaluator.Defeat;

    /// <summary>The best grade the rival can reach after a placement. Low is good news for the bot.</summary>
    private static float BestAnswer(Board board, PieceShape shape, Placement placement, PieceShape rivalShape, float overTheTop)
    {
        var after = board.Clone();
        after.Place(after.Dropped(Above(shape, placement.Rotation, placement.X)), BlockOwner.Rubble);
        after.ClearFullRows();

        var best = StackEvaluator.Defeat;
        foreach (var answer in GradePlacements(after, rivalShape, overTheTop))
        {
            best = MathF.Max(best, answer.Grade);
        }

        return best;
    }

    private static void ForEachDrop(Board board, PieceShape shape, Action<int, int, Board, int, bool> visit)
    {
        for (var rotation = 0; rotation < shape.DistinctOrientations; rotation++)
        {
            var width = shape.Orientation(rotation).Width;
            for (var x = 0; x <= board.Width - width; x++)
            {
                var after = board.Clone();
                var inside = after.Place(after.Dropped(Above(shape, rotation, x)), BlockOwner.Rubble);
                var lines = after.ClearFullRows();
                visit(rotation, x, after, lines, inside);
            }
        }
    }

    /// <summary>A piece right above the board, ready to drop.</summary>
    private static FallingPiece Above(PieceShape shape, int rotation, int x) =>
        new(shape, rotation, x, -shape.Orientation(rotation).Height);
}
