using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Rendering;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>Before a career duel: who the rival is, what changes in the rules and how to earn each star.</summary>
public sealed class OpponentScene : Scene
{
    /// <summary>Width of the long texts.</summary>
    internal const float TextWidth = 740f;

    private readonly Opponent _opponent;
    private readonly IScene _back;
    private readonly Menu _menu;
    private float _time;

    /// <summary>Builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="id">The rival.</param>
    /// <param name="back">Scene to go back to.</param>
    public OpponentScene(GameServices services, OpponentId id, IScene back)
        : base(services)
    {
        _opponent = OpponentCatalog.Get(id);
        _back = back;
        _menu = new Menu { Top = 560f, RowHeight = 50f, TextScale = 0.9f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("common.start"), Start))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        ScreenDrawing.DrawTitle(renderer, Text.Get($"opponent.{_opponent.Id}.name"), 26f);
        ScreenDrawing.DrawFitted(renderer, Text.Get($"opponent.{_opponent.Id}.title"), new Vector2(640f, 98f), 900f, theme.Accent, 0.8f);

        var panel = new Rectangle(70, 145, 1140, 395);
        renderer.FillRect(panel, theme.Panel * 0.9f);
        renderer.DrawRectOutline(panel, theme.Line);
        PortraitArt.Draw(renderer, _opponent.Id, new Vector2(220f, 310f), 82f, Mood.Neutral, _time);

        const float centerX = 785f;
        var y = 165f;
        y += renderer.DrawWrapped(font, $"\"{Text.Get($"opponent.{_opponent.Id}.intro")}\"", centerX, y, TextWidth, theme.Text, 0.72f) + 18f;
        renderer.DrawWrapped(font, Text.Get($"opponent.{_opponent.Id}.rule"), centerX, y, TextWidth, theme.Accent, 0.7f);

        // The goals sit at the bottom, away from texts whose height changes with the language.
        var record = Services.Career.RecordOf(_opponent.Id);
        var goals = new List<(string Text, bool Done)>
        {
            (Text.Get("goal.win"), record.Wins > 0),
            (Text.Format("goal.builder", _opponent.LinesForStar), record.Builder),
            (Text.Format("goal.quick", _opponent.RoundsForStar), record.Quick),
        };
        for (var i = 0; i < goals.Count; i++)
        {
            var row = 418f + i * 36f;
            ScreenDrawing.DrawStar(renderer, new Vector2(440f, row + 13f), 12f, goals[i].Done ? theme.Accent : theme.Line);
            renderer.DrawText(font, goals[i].Text, new Vector2(466f, row), goals[i].Done ? theme.Accent : theme.TextDim, TextAlign.Left, 0.66f);
        }

        _menu.Draw(renderer);
        if (Input.UsingTouch)
        {
            // Between the buttons of the menu, which are low on this screen.
            ScreenDrawing.DrawFitted(renderer, Text.Get(HelpKey()), new Vector2(640f, 678f), TouchLayout.MenuRoom, theme.TextDim, 0.62f);
            return;
        }

        ScreenDrawing.DrawFooter(renderer, Text.Get(HelpKey()));
    }

    private string HelpKey() => SharedStackDuel.Input.ControlSchemes.HelpKey(Services.Settings.Control);

    private void Start() => Services.Scenes.Switch(new DuelScene(Services, DuelSetup.ForCareer(_opponent, _back)));

    private void GoBack() => Services.Scenes.Switch(_back);
}
