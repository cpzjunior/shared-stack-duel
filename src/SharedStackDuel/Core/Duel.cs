using System;
using System.Collections.Generic;
using System.Linq;
using SharedStackDuel.Core.Events;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Core;

/// <summary>What a duel is doing at a moment.</summary>
public enum DuelPhase
{
    /// <summary>3, 2, 1.</summary>
    Countdown,

    /// <summary>The next player sees the new piece, but cannot act yet.</summary>
    Handoff,

    /// <summary>The piece falls and its player controls it.</summary>
    Falling,

    /// <summary>Completed rows flash before they disappear.</summary>
    Clearing,

    /// <summary>A piece landed above the top.</summary>
    Over,
}

/// <summary>Read-only view of a duel, for controllers: they can look, but not change anything.</summary>
public interface IDuelView
{
    /// <summary>The rules in play.</summary>
    DuelRules Rules { get; }

    /// <summary>The shared stack.</summary>
    Board Board { get; }

    /// <summary>What the duel is doing.</summary>
    DuelPhase Phase { get; }

    /// <summary>Whose turn it is.</summary>
    Side Turn { get; }

    /// <summary>Round number, starting at 1. A round is one piece for each rival.</summary>
    int Round { get; }

    /// <summary>Number of turns started, which tells one turn from another.</summary>
    int TurnNumber { get; }

    /// <summary>The piece in play, or null between pieces.</summary>
    FallingPiece? Piece { get; }

    /// <summary>True while the stack is close to the top.</summary>
    bool InDanger { get; }

    /// <summary>Numbers of a rival so far.</summary>
    /// <param name="side">Which one.</param>
    PlayerStats StatsOf(Side side);
}

/// <summary>
/// The rules of the game: two rivals, one board, one piece per turn, faster every round. The
/// duel ends when a piece lands above the top edge: the other rival gets a bonus, and the higher
/// score wins.
/// </summary>
/// <remarks>
/// The class advances with <see cref="Update"/> and announces what happens through events. It
/// has no idea of screens, sounds or devices, so tests and simulations run it without them.
/// </remarks>
public sealed class Duel : IDuelView
{
    /// <summary>Longest step accepted; longer frames (a dragged window) are cut to this.</summary>
    public const float MaxStepSeconds = 0.05f;

    /// <summary>Length of the countdown.</summary>
    public const float CountdownSeconds = 3f;

    /// <summary>Pause between turns: time to notice that it is your turn.</summary>
    public const float HandoffSeconds = 0.35f;

    /// <summary>How long completed rows flash.</summary>
    public const float ClearingSeconds = 0.35f;

    /// <summary>Shortest time between two sideways moves, for every controller, human or not.</summary>
    public const float MoveInterval = 0.045f;

    /// <summary>Seconds per row while the player speeds up the fall.</summary>
    public const float FastSecondsPerRow = 0.035f;

    /// <summary>The stack is dangerous when this many rows or fewer are free.</summary>
    public const int DangerRows = 4;

    /// <summary>
    /// Where a turning piece may slide when it does not fit: in place, then one or two columns
    /// to a side, then one row up. Without this, pieces next to a wall would refuse to turn.
    /// </summary>
    private static readonly Cell[] TurnNudges =
    {
        new(0, 0), new(-1, 0), new(1, 0), new(-2, 0), new(2, 0), new(0, -1),
    };

    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly PieceBag _bag;
    private readonly PlayerStats[] _stats = { new(), new() };
    private float _phaseTime;
    private float _fallTime;
    private float _landedTime;
    private float _moveWait;
    private int _landingResets;
    private int _lowestRow;
    private bool _inDanger;

    /// <summary>Prepares a duel; nothing moves until <see cref="Update"/> is called.</summary>
    /// <param name="rules">Rules in play.</param>
    /// <param name="events">Where events are announced.</param>
    /// <param name="seed">Seed of the pieces and the rubble: the same seed gives the same duel.</param>
    /// <param name="firstTurn">Who plays the first piece.</param>
    public Duel(DuelRules rules, IEventBus events, int seed, Side firstTurn = Side.One)
    {
        Rules = rules;
        _events = events;
        _random = new Random(seed);
        _bag = new PieceBag(rules.Pieces, _random);
        Board = new Board(rules.BoardWidth, rules.BoardHeight);
        FirstTurn = firstTurn;
        Turn = firstTurn;
        for (var i = 0; i < rules.StartingRubbleRows; i++)
        {
            Board.RaiseFloor(_random.Next(Board.Width));
        }
    }

    /// <inheritdoc />
    public DuelRules Rules { get; }

    /// <inheritdoc />
    public Board Board { get; }

    /// <inheritdoc />
    public DuelPhase Phase { get; private set; } = DuelPhase.Countdown;

    /// <inheritdoc />
    public Side Turn { get; private set; }

    /// <summary>Who played the first piece.</summary>
    public Side FirstTurn { get; }

    /// <inheritdoc />
    public int Round { get; private set; } = 1;

    /// <inheritdoc />
    public int TurnNumber { get; private set; }

    /// <inheritdoc />
    public FallingPiece? Piece { get; private set; }

    /// <summary>Playing time, without the countdown.</summary>
    public float ElapsedSeconds { get; private set; }

    /// <summary>Seconds left in the countdown.</summary>
    public float CountdownLeft => Phase == DuelPhase.Countdown ? CountdownSeconds - _phaseTime : 0f;

    /// <summary>Rows completed by the last piece, while they flash.</summary>
    public IReadOnlyList<int> ClearingRows { get; private set; } = Array.Empty<int>();

    /// <summary>How much of the current pause has passed, from 0 to 1.</summary>
    public float ClearingProgress => Phase == DuelPhase.Clearing ? _phaseTime / ClearingSeconds : 0f;

    /// <inheritdoc />
    public bool InDanger => _inDanger;

    /// <summary>Final numbers, once the duel is over.</summary>
    public DuelResult? Result { get; private set; }

    /// <inheritdoc />
    public PlayerStats StatsOf(Side side) => _stats[(int)side];

    /// <summary>
    /// The upcoming pieces of one rival, which only that rival should see. They are not in
    /// <see cref="IDuelView"/>, so a controller has no way to peek at the other side.
    /// </summary>
    /// <param name="side">Which rival.</param>
    public IReadOnlyList<PieceKind> PreviewOf(Side side)
    {
        // The bag alternates between both rivals. Before the first turn it starts with whoever
        // plays first; during a turn that piece is already out, so it starts with the other one.
        var isNext = TurnNumber == 0 ? side == Turn : side != Turn;
        var first = isNext ? 0 : 1;
        return Enumerable.Range(0, Rules.PreviewCount).Select(i => _bag.Peek(first + i * 2)).ToArray();
    }

    /// <summary>Advances the duel.</summary>
    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="command">What the player whose turn it is wants. Ignored outside <see cref="DuelPhase.Falling"/>.</param>
    public void Update(float deltaSeconds, DuelCommand command)
    {
        var dt = MathF.Min(deltaSeconds, MaxStepSeconds);
        switch (Phase)
        {
            case DuelPhase.Countdown:
                UpdateCountdown(dt);
                break;
            case DuelPhase.Handoff:
                ElapsedSeconds += dt;
                _phaseTime += dt;
                if (_phaseTime >= HandoffSeconds)
                {
                    Phase = DuelPhase.Falling;
                }

                break;
            case DuelPhase.Falling:
                ElapsedSeconds += dt;
                UpdateFalling(dt, command);
                break;
            case DuelPhase.Clearing:
                ElapsedSeconds += dt;
                _phaseTime += dt;
                if (_phaseTime >= ClearingSeconds)
                {
                    Board.ClearFullRows();
                    ClearingRows = Array.Empty<int>();
                    NextTurn();
                }

                break;
        }
    }

    /// <summary>Ends the duel at once, through the normal event (debug keys and tests).</summary>
    /// <param name="winner">Who wins.</param>
    public void ForceEnd(Side winner)
    {
        if (Phase != DuelPhase.Over)
        {
            End(winner, winner);
        }
    }

    private void UpdateCountdown(float dt)
    {
        var before = _phaseTime;
        _phaseTime += dt;

        // Announces a number when it first appears: 3 at 0 s, 2 at 1 s, 1 at 2 s.
        for (var second = 0; second < (int)CountdownSeconds; second++)
        {
            if (before <= second && _phaseTime > second)
            {
                _events.Publish(new CountdownTicked((int)CountdownSeconds - second));
            }
        }

        if (_phaseTime >= CountdownSeconds)
        {
            _events.Publish(new DuelStarted());
            CheckDanger();
            StartTurn();
        }
    }

    private void StartTurn()
    {
        TurnNumber++;
        var kind = _bag.Next();
        Piece = FallingPiece.Spawn(PieceCatalog.Get(kind), Board.Width);
        _phaseTime = 0f;
        _fallTime = 0f;
        _landedTime = 0f;
        _moveWait = 0f;
        _landingResets = 0;
        _lowestRow = Piece.Bottom;
        Phase = DuelPhase.Handoff;
        _events.Publish(new TurnStarted(Turn, kind, Round));
    }

    private void UpdateFalling(float dt, DuelCommand command)
    {
        // The player acts first and gravity comes after: a key pressed in time always counts.
        ApplyTurn(command.Turn);
        ApplyMove(dt, command.Move);
        if (command.Drop)
        {
            var landed = Board.Dropped(Piece!);
            Land(landed, dropped: true, landed.Y - Piece!.Y);
            return;
        }

        Fall(dt, command.FallFaster);
    }

    private void ApplyTurn(int turn)
    {
        if (turn == 0)
        {
            return;
        }

        var turned = Piece!.Turned(Math.Sign(turn));
        foreach (var nudge in TurnNudges)
        {
            var candidate = turned.Moved(nudge.X, nudge.Y);
            if (Board.Fits(candidate))
            {
                Piece = candidate;
                RestartLanding();
                _events.Publish(new PieceTurned(Turn));
                return;
            }
        }
    }

    private void ApplyMove(float dt, int move)
    {
        _moveWait = MathF.Max(0f, _moveWait - dt);
        if (move == 0 || _moveWait > 0f)
        {
            return;
        }

        var moved = Piece!.Moved(Math.Sign(move), 0);
        if (!Board.Fits(moved))
        {
            return;
        }

        Piece = moved;
        _moveWait = MoveInterval;
        RestartLanding();
        _events.Publish(new PieceMoved(Turn));
    }

    private void Fall(float dt, bool faster)
    {
        _fallTime += dt;

        // More than one row may pass in a frame at high speed, so this is a loop, one row at a
        // time. The time per row is read again for each one: it changes at the top edge.
        while (_fallTime >= SecondsForNextRow(faster))
        {
            var secondsPerRow = SecondsForNextRow(faster);
            var next = Piece!.Moved(0, 1);
            if (!Board.Fits(next))
            {
                // Waiting on the stack must not save up rows for a later fall off an edge.
                _fallTime = 0f;
                break;
            }

            Piece = next;
            _fallTime -= secondsPerRow;
            if (Piece.Bottom > _lowestRow)
            {
                // New ground: the piece earns its full landing time again.
                _lowestRow = Piece.Bottom;
                _landedTime = 0f;
            }
        }

        if (Board.Fits(Piece!.Moved(0, 1)))
        {
            return;
        }

        _landedTime += dt;
        if (_landedTime >= Rules.LandingSeconds(Round))
        {
            Land(Piece, dropped: false, 0);
        }
    }

    /// <summary>The speed of the round, slower above the top edge in danger, and quick if the player asks.</summary>
    private float SecondsForNextRow(bool faster)
    {
        var seconds = Piece!.Bottom < 0 ? Rules.SecondsPerAirRow(Round, InDanger) : Rules.SecondsPerRow(Round);
        return faster ? MathF.Min(seconds, FastSecondsPerRow) : seconds;
    }

    /// <summary>Moving a landed piece gives it more time, but only a few times.</summary>
    private void RestartLanding()
    {
        if (_landedTime > 0f && _landingResets < Rules.MaxLandingResets)
        {
            _landingResets++;
            _landedTime = 0f;
        }
    }

    private void Land(FallingPiece piece, bool dropped, int rowsDropped)
    {
        var inside = Board.Place(piece, Turn.ToBlock());
        Piece = null;
        _events.Publish(new PieceLanded(Turn, piece.Cells.ToArray(), dropped, rowsDropped));

        if (!inside)
        {
            // Even if it completes a row: the rule is "above the top, the duel ends", with no small print.
            End(Turn.Opponent());
            return;
        }

        var rows = Board.FullRows();
        _stats[(int)Turn] = StatsOf(Turn).AfterPiece(rows.Count);
        if (rows.Count == 0)
        {
            NextTurn();
            return;
        }

        ClearingRows = rows;
        Phase = DuelPhase.Clearing;
        _phaseTime = 0f;
        _events.Publish(new LinesCleared(Turn, rows, PlayerStats.PointsFor(rows.Count)));
    }

    private void NextTurn()
    {
        Turn = Turn.Opponent();
        if (Turn == FirstTurn)
        {
            Round++;
            RaiseFloorIfDue();
            _events.Publish(new RoundStarted(Round));
        }

        CheckDanger();
        StartTurn();
    }

    /// <summary>The floor rises between rounds only, so both rivals always play the same number of pieces on it.</summary>
    private void RaiseFloorIfDue()
    {
        var every = Rules.FloorRisesEveryRounds;
        if (every > 0 && (Round - 1) % every == 0 && Board.RaiseFloor(_random.Next(Board.Width)))
        {
            _events.Publish(new FloorRose());
        }
    }

    private void CheckDanger()
    {
        var danger = Board.Height - Board.StackHeight <= DangerRows;
        if (danger != _inDanger)
        {
            _inDanger = danger;
            _events.Publish(new DangerChanged(danger));
        }
    }

    /// <summary>
    /// Pays the survivor and compares the scores. A leader can go over the top and still win,
    /// but only with an advantage larger than the bonus.
    /// </summary>
    private void End(Side survivor, Side? forcedWinner = null)
    {
        Phase = DuelPhase.Over;
        Piece = null;
        var loser = survivor.Opponent();
        _stats[(int)survivor] = StatsOf(survivor).WithBonus(Rules.SurvivorBonus);
        var winner = forcedWinner ?? (StatsOf(loser).Score > StatsOf(survivor).Score ? loser : survivor);
        Result = new DuelResult(winner, survivor, Rules.SurvivorBonus, Round, ElapsedSeconds, _stats[0], _stats[1]);
        _events.Publish(new DuelEnded(Result));
    }
}
