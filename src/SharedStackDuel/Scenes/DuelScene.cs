using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using SharedStackDuel.Audio;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Controllers;
using SharedStackDuel.Core.Events;
using SharedStackDuel.Input;
using SharedStackDuel.Rendering;
using SharedStackDuel.Settings;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>
/// Hosts one <see cref="Duel"/>: gives it the commands of whoever has the turn, listens to its
/// events for sound and visual feedback, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class DuelScene : Scene
{
    private const float EndDelaySeconds = 2.4f;

    private readonly DuelSetup _setup;
    private readonly EventBus _events = new();
    private readonly Duel _duel;
    private readonly BoardLayout _layout;
    private readonly Menu _pauseMenu;
    private readonly DuelEffects _effects = new();
    private readonly Banter _banter = new();
    private readonly List<IDisposable> _subscriptions = new();
    private readonly IDuelController[] _controllers = new IDuelController[2];
    private readonly DuelBot? _bot;

    private bool _paused;
    private float _time;
    private float _endTimer;

    /// <summary>Creates the next duel of a match.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public DuelScene(GameServices services, DuelSetup setup)
        : base(services)
    {
        _setup = setup;
        var seed = GameServices.NewSeed();
        _duel = new Duel(setup.Rules, _events, seed, setup.Match.NextStarter);
        _layout = BoardLayout.For(_duel.Board);
        _bot = setup.Rival is null ? null : new DuelBot(setup.Rival, seed);

        _pauseMenu = new Menu { Top = 300f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), () => Services.Scenes.Switch(new DuelScene(Services, _setup.Rematch()))))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_setup.ReturnTo)));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <inheritdoc />
    public override void Enter()
    {
        // Re-read on every entry: the players may have changed controls in pause > options.
        var settings = Services.Settings;
        _controllers[(int)Side.One] = DuelControllerFactory.Create(Side.One, settings, Input, _setup.AgainstHuman);
        _controllers[(int)Side.Two] = (IDuelController?)_bot ?? DuelControllerFactory.Create(Side.Two, settings, Input, _setup.AgainstHuman);
        _effects.MotionEnabled = settings.VisualEffects;

        Listen<CountdownTicked>(_ => Services.Audio.Play(SoundCue.Countdown));
        Listen<DuelStarted>(_ =>
        {
            Services.Audio.Play(SoundCue.Go);
            Say(BanterMoment.Start);
        });
        Listen<PieceMoved>(moved => Services.Audio.Play(SoundCue.Move, pan: PanOf(moved.Side)));
        Listen<PieceTurned>(turned => Services.Audio.Play(SoundCue.Turn, pan: PanOf(turned.Side)));
        Listen<PieceLanded>(OnLanded);
        Listen<LinesCleared>(OnLinesCleared);
        Listen<FloorRose>(_ =>
        {
            Services.Audio.Play(SoundCue.Rumble);
            _effects.Shake(6f);
        });
        Listen<DangerChanged>(danger =>
        {
            if (danger.InDanger)
            {
                Services.Audio.Play(SoundCue.Danger);
                Say(BanterMoment.Nervous);
            }
        });
        Listen<DuelEnded>(OnEnded);
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if ((Input.Pause || PauseButtonTapped()) && _duel.Phase != DuelPhase.Over)
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _duel.ForceEnd(Input.DebugForceWin ? Side.One : Side.Two);
        }

        var dt = MathF.Min(deltaSeconds, Duel.MaxStepSeconds);
        _time += dt;
        _duel.Update(dt, _controllers[(int)_duel.Turn].GetCommand(_duel, dt));
        _effects.Update(dt);
        _banter.Update(dt);

        if (_duel.Phase == DuelPhase.Over)
        {
            _endTimer += dt;
            if (_endTimer > EndDelaySeconds)
            {
                Leave();
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var shake = _effects.ShakeOffset;
        BlockArt.DrawFrame(renderer, _layout, shake, _duel.InDanger, _time);
        BlockArt.DrawStack(renderer, _layout, _duel.Board, _duel.ClearingRows, _duel.ClearingProgress, shake);

        if (_duel.Piece is { } piece)
        {
            var owner = _duel.Turn.ToBlock();
            if (_duel.Rules.ShowLandingGuide)
            {
                BlockArt.DrawGuide(renderer, _layout, _duel.Board.Dropped(piece), owner);
            }

            BlockArt.DrawPiece(renderer, _layout, piece, owner, shake);
        }

        _effects.DrawParticles(renderer);
        DuelHud.Draw(renderer, Text, _duel, _setup, _banter, _time);
        _effects.DrawTexts(renderer);
        DrawCenterMessages(renderer);
        DrawPauseButton(renderer);

        if (GameInfo.IsDebugBuild)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(1272f, 700f), renderer.Theme.TextDim, TextAlign.Right, 0.45f);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 170f), renderer.Theme.Accent, TextAlign.Center, 0.8f);
            _pauseMenu.Draw(renderer);
        }
    }

    /// <summary>Opens the pause menu, unless the duel is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _duel.Phase == DuelPhase.Over)
        {
            return;
        }

        _paused = true;
        _pauseMenu.Select(0);
        Services.Audio.Play(SoundCue.MenuBack);
    }

    /// <summary>True on the frame a finger taps the pause button.</summary>
    private bool PauseButtonTapped() => Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));

    private void DrawPauseButton(Renderer renderer)
    {
        if (!Input.UsingTouch)
        {
            return;
        }

        var theme = renderer.Theme;
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Line);
        renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
        renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
    }

    private void DrawCenterMessages(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (_duel.Phase == DuelPhase.Countdown)
        {
            var number = ((int)MathF.Ceiling(_duel.CountdownLeft)).ToString(CultureInfo.InvariantCulture);
            renderer.FillRect(0f, 300f, 1280f, _setup.AgainstHuman ? 210f : 180f, Color.Black * 0.72f);
            renderer.DrawTextCentered(renderer.ScoreFont, number, new Vector2(640f, 365f), theme.Accent);
            DrawControls(renderer, Side.One, 430f);
            if (_setup.AgainstHuman)
            {
                DrawControls(renderer, Side.Two, 464f);
            }

            return;
        }

        if (_duel.Result is { } result)
        {
            // A dark strip keeps the message readable on every theme, the light one included.
            renderer.FillRect(0f, 320f, 1280f, 145f, Color.Black * 0.72f);
            var (key, color) = _setup.AgainstHuman
                ? ("duel.sideWins", BlockArt.ColorOf(theme, result.Winner.ToBlock()))
                : result.Winner == Side.One ? ("duel.youWin", theme.Good) : ("duel.youLose", theme.Bad);
            var message = Text.Format(key, _setup.NameOf(result.Winner, Text));
            var width = renderer.MeasureWidth(renderer.TitleFont, message);
            renderer.DrawTextCentered(renderer.TitleFont, message, new Vector2(640f, 375f), color, MathF.Min(1f, 1200f / width));
            ScreenDrawing.DrawFitted(renderer, _setup.DescribeEnd(result, Text), new Vector2(640f, 422f), 1220f, Color.White, 0.7f);
        }
    }

    /// <summary>The keys of a player, during the countdown, when there is time to read them.</summary>
    private void DrawControls(Renderer renderer, Side side, float y)
    {
        var settings = Services.Settings;
        var scheme = DuelControllerFactory.SchemeOf(side, settings);
        var help = Text.Get(ControlSchemes.HelpKey(scheme, DuelControllerFactory.KeySetOf(side, settings, _setup.AgainstHuman)));
        var line = _setup.AgainstHuman ? $"{_setup.NameOf(side, Text)}: {help}" : help;
        ScreenDrawing.DrawFitted(renderer, line, new Vector2(640f, y), 1220f, Color.White, 0.68f);
    }

    private void OnLanded(PieceLanded landed)
    {
        Services.Audio.Play(landed.Dropped ? SoundCue.Drop : SoundCue.Land, pan: PanOf(landed.Side));
        if (!landed.Dropped)
        {
            return;
        }

        _effects.Shake(MathF.Min(5f, 1f + landed.RowsDropped * 0.25f));
        var color = BlockArt.ColorOf(Services.Renderer.Theme, landed.Side.ToBlock());
        foreach (var cell in landed.Cells)
        {
            _effects.Burst(_layout.CenterOf(cell), color, 2, 90f);
        }
    }

    private void OnLinesCleared(LinesCleared cleared)
    {
        Services.Audio.Play(SoundCue.Clear, pitch: (cleared.Rows.Count - 1) * 0.2f, pan: PanOf(cleared.Side));
        _effects.Shake(2f + cleared.Rows.Count * 2f);
        var color = BlockArt.ColorOf(Services.Renderer.Theme, cleared.Side.ToBlock());
        foreach (var row in cleared.Rows)
        {
            for (var x = 0; x < _duel.Board.Width; x++)
            {
                _effects.Burst(_layout.CenterOf(new Cell(x, row)), color, 3, 170f);
            }
        }

        var middle = new Cell(_duel.Board.Width / 2, cleared.Rows[0]);
        _effects.Float(_layout.ToScreen(middle), $"+{cleared.Points}", Services.Renderer.Theme.Accent);
        Say(cleared.Side == Side.Two ? BanterMoment.Proud : BanterMoment.Impressed);
    }

    private void OnEnded(DuelEnded ended)
    {
        _setup.Match.Record(ended.Result.Winner);
        var good = _setup.AgainstHuman || ended.Result.Winner == Side.One;
        Services.Audio.Play(good ? SoundCue.Win : SoundCue.Lose);
        _effects.Shake(12f);
    }

    /// <summary>To the next duel of the match, or to the result once it is decided.</summary>
    private void Leave()
    {
        if (_setup.Match.Winner is null)
        {
            Services.Scenes.Switch(new DuelScene(Services, _setup));
            return;
        }

        Services.Scenes.Switch(new ResultScene(Services, _setup, _duel.Result!));
    }

    private void Listen<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    /// <summary>Only the computer talks: two people in front of the screen do that by themselves.</summary>
    private void Say(BanterMoment moment)
    {
        if (!_setup.AgainstHuman)
        {
            _banter.Say(moment);
        }
    }

    /// <summary>Sounds come slightly from the side of whoever made them.</summary>
    private static float PanOf(Side side) => side == Side.One ? -0.35f : 0.35f;

    private void Resume()
    {
        _paused = false;
        Services.Audio.Play(SoundCue.MenuConfirm);
    }
}
