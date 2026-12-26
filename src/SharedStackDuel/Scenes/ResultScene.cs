using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using SharedStackDuel.Audio;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Rendering;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>
/// After a match: who won, the numbers of the last duel side by side and, in the career, the
/// stars and what was unlocked. Career progress is recorded and saved when the screen opens.
/// </summary>
public sealed class ResultScene : Scene
{
    /// <summary>Pause between two stars appearing.</summary>
    private const float StarInterval = 0.45f;

    /// <summary>The menu ignores input at first: whoever was still hitting "drop" must not skip the screen.</summary>
    private const float InputDelay = 0.6f;

    private readonly DuelSetup _setup;
    private readonly DuelResult _result;
    private readonly Menu _menu;
    private readonly StarRating _rating;
    private readonly CareerUpdate? _update;
    private float _time;
    private int _starsShown;

    /// <summary>Records the result and builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="result">How the last duel ended.</param>
    public ResultScene(GameServices services, DuelSetup setup, DuelResult result)
        : base(services)
    {
        _setup = setup;
        _result = result;
        _menu = new Menu { Top = 530f, RowHeight = 48f, TextScale = 0.85f, OnBack = GoBack };
        if (setup.Opponent is { } opponent)
        {
            _rating = StarRating.Of(opponent, result);
            _update = Services.Career.Record(opponent.Id, result);
            Services.SaveCareer();
            if (_rating.Win && OpponentCatalog.Next(opponent.Id) is { } next)
            {
                _menu.Add(new ButtonItem(
                    () => Text.Format("result.next", Text.Get($"opponent.{next}.name")),
                    () => Services.Scenes.Switch(new OpponentScene(Services, next, new CareerScene(Services, new MainMenuScene(Services))))));
            }
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.rematch"), () => Services.Scenes.Switch(new DuelScene(Services, _setup.Rematch()))))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);
        var due = Math.Min(_rating.Count, (int)(_time / StarInterval));
        if (due > _starsShown)
        {
            _starsShown = due;
            Services.Audio.Play(SoundCue.Star, pitch: 0.15f * _starsShown);
        }

        if (_time >= InputDelay)
        {
            _menu.Update(Input, Services.Audio);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var winner = _setup.Match.Winner ?? _result.Winner;
        var (key, color) = _setup.AgainstHuman
            ? ("duel.sideWins", BlockArt.ColorOf(theme, winner.ToBlock()))
            : winner == Side.One ? ("duel.youWin", theme.Good) : ("duel.youLose", theme.Bad);
        renderer.DrawText(renderer.TitleFont, Text.Format(key, _setup.NameOf(winner, Text)), new Vector2(640f, 24f), color, TextAlign.Center, 0.8f);

        if (_setup.Opponent is { } opponent)
        {
            DrawCareer(renderer, opponent, winner);
        }
        else if (_setup.Match.BestOf > 1)
        {
            var score = $"{_setup.Match.WinsOf(Side.One)} : {_setup.Match.WinsOf(Side.Two)}";
            renderer.DrawTextCentered(renderer.TitleFont, score, new Vector2(640f, 160f), theme.Text);
        }

        DrawNumbers(renderer);
        _menu.Draw(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"), 685f);
    }

    /// <summary>The rival's last words, the stars and the news.</summary>
    private void DrawCareer(Renderer renderer, Opponent opponent, Side winner)
    {
        var theme = renderer.Theme;
        var lost = winner == Side.One;
        PortraitArt.Draw(renderer, opponent.Id, new Vector2(150f, 150f), 50f, lost ? Mood.Worried : Mood.Happy, _time);
        var words = Text.Get($"opponent.{opponent.Id}.{(lost ? "lose" : "win")}");
        renderer.DrawWrapped(renderer.UiFont, $"\"{words}\"", 680f, 104f, 820f, theme.Text, 0.68f);
        ScreenDrawing.DrawStarRow(renderer, new Vector2(610f, 200f), _starsShown, OpponentCatalog.StarsPerOpponent, 20f, 70f);

        var news = new List<string>();
        if (_update is { NewBestScore: true })
        {
            news.Add(Text.Get("result.newBest"));
        }

        if (_update?.Unlocked is { } unlocked)
        {
            news.Add(Text.Format("result.unlocked", Text.Get($"opponent.{unlocked}.name")));
        }
        else if (_rating.Win && opponent.Id == OpponentId.Keystone)
        {
            news.Add(Text.Get("career.champion"));
        }

        ScreenDrawing.DrawFitted(renderer, string.Join("  ·  ", news), new Vector2(640f, 236f), 1160f, theme.Accent, 0.66f);
    }

    /// <summary>Both rivals side by side, and what they built together.</summary>
    private void DrawNumbers(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var area = new Rectangle(290, 272, 700, 236);
        renderer.FillRect(area, theme.Panel * 0.9f);
        renderer.DrawRectOutline(area, theme.Line);

        const float left = 440f;
        const float right = 840f;
        ScreenDrawing.DrawFitted(renderer, _setup.NameOf(Side.One, Text), new Vector2(left, 286f), 280f, theme.PlayerOne, 0.76f);
        ScreenDrawing.DrawFitted(renderer, _setup.NameOf(Side.Two, Text), new Vector2(right, 286f), 280f, theme.PlayerTwo, 0.76f);

        var rows = new[]
        {
            (Text.Get("hud.score"), _result.One.Score, _result.Two.Score),
            (Text.Get("hud.lines"), _result.One.Lines, _result.Two.Lines),
            (Text.Get("hud.pieces"), _result.One.Pieces, _result.Two.Pieces),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 326f + i * 38f;
            ScreenDrawing.DrawFitted(renderer, rows[i].Item1, new Vector2(640f, y), 220f, theme.TextDim, 0.68f);
            renderer.DrawText(font, rows[i].Item2.ToString(CultureInfo.InvariantCulture), new Vector2(left, y), theme.Text, TextAlign.Center, 0.72f);
            renderer.DrawText(font, rows[i].Item3.ToString(CultureInfo.InvariantCulture), new Vector2(right, y), theme.Text, TextAlign.Center, 0.72f);
        }

        ScreenDrawing.DrawFitted(renderer, _setup.DescribeEnd(_result, Text), new Vector2(640f, 448f), 660f, theme.Text, 0.62f);
        ScreenDrawing.DrawFitted(renderer, Text.Format("result.length", _result.Rounds, ScreenDrawing.Clock(_result.Seconds)), new Vector2(640f, 475f), 660f, theme.TextDim, 0.62f);
    }

    private void GoBack() => Services.Scenes.Switch(_setup.Opponent is null ? _setup.ReturnTo : new CareerScene(Services, new MainMenuScene(Services)));
}
