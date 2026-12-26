using System;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Rendering;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>The career: one row per rival with its stars, and a panel about the highlighted one.</summary>
public sealed class CareerScene : Scene
{
    /// <summary>Width of a rival row.</summary>
    internal const float RowWidth = 640f;

    /// <summary>Text size of a rival row.</summary>
    internal const float RowTextScale = 0.78f;

    /// <summary>Width of the texts in the panel.</summary>
    internal const float PanelTextWidth = 380f;

    private const float MenuTop = 122f;
    private const float RowHeight = 51f;

    /// <summary>With a finger, the list and the panel leave both sides to the buttons.</summary>
    internal const float TouchRowWidth = 440f;

    /// <summary>Text size of a row of the narrow list.</summary>
    internal const float TouchRowTextScale = 0.72f;

    private const float ConfirmSeconds = 3f;

    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly bool _isNarrow;
    private float _resetConfirm;
    private float _time;

    /// <summary>Builds the list of rivals.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public CareerScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        _isNarrow = services.Input.UsingTouch;
        _menu = new Menu
        {
            CenterX = _isNarrow ? TouchLayout.RowsStart + TouchRowWidth / 2f : 400f,
            Top = MenuTop,
            Width = _isNarrow ? TouchRowWidth : RowWidth,
            RowHeight = RowHeight,
            TextScale = _isNarrow ? TouchRowTextScale : RowTextScale,
            OnBack = GoBack,
        };

        // Starts on the last open rival: the one the player most likely came for.
        var start = 0;
        for (var i = 0; i < OpponentCatalog.All.Count; i++)
        {
            var id = OpponentCatalog.All[i].Id;
            _menu.Add(new ButtonItem(
                () => $"{(int)id + 1}. {Text.Get($"opponent.{id}.name")}",
                () => Services.Scenes.Switch(new OpponentScene(Services, id, this)),
                () => Services.Career.IsUnlocked(id) ? (_isNarrow ? " " : string.Empty) : Text.Get("career.locked"),
                () => Services.Career.IsUnlocked(id)));
            if (Services.Career.IsUnlocked(id))
            {
                start = i;
            }
        }

        _menu.Add(new ButtonItem(() => Text.Get(_resetConfirm > 0f ? "career.resetConfirm" : "career.reset"), Reset));
        _menu.Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
        _menu.Select(start);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        _resetConfirm = MathF.Max(0f, _resetConfirm - deltaSeconds);
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("career.title"), 32f);
        _menu.Draw(renderer);

        // The fonts have no star character, so the stars are drawn over the rows.
        for (var i = 0; i < OpponentCatalog.All.Count; i++)
        {
            var id = OpponentCatalog.All[i].Id;
            if (Services.Career.IsUnlocked(id))
            {
                var y = MenuTop + i * RowHeight + (RowHeight - 8f) / 2f;
                ScreenDrawing.DrawStarRow(renderer, new Vector2(_isNarrow ? TouchLayout.RowsStart + TouchRowWidth - 62f : 630f, y), Services.Career.RecordOf(id).Stars, OpponentCatalog.StarsPerOpponent, _isNarrow ? 9f : 11f);
            }
        }

        DrawPanel(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    private void DrawPanel(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var panel = _isNarrow ? new Rectangle(664, 122, 406, 500) : new Rectangle(830, 122, 420, 500);
        renderer.FillRect(panel, theme.Panel * 0.9f);
        renderer.DrawRectOutline(panel, theme.Line);
        float centerX = panel.Center.X;

        var index = _menu.SelectedIndex;
        if (index >= OpponentCatalog.All.Count)
        {
            var key = index == OpponentCatalog.All.Count ? "career.reset.help" : Services.Career.IsChampion ? "career.champion" : "career.help";
            renderer.DrawWrapped(font, Text.Get(key), centerX, 250f, PanelTextWidth, theme.TextDim, 0.7f);
            return;
        }

        var opponent = OpponentCatalog.All[index];
        if (!Services.Career.IsUnlocked(opponent.Id))
        {
            renderer.DrawTextCentered(renderer.TitleFont, "?", new Vector2(centerX, 210f), theme.TextDim);
            renderer.DrawWrapped(font, Text.Format("career.locked.help", Text.Get($"opponent.{opponent.Id - 1}.name")), centerX, 300f, PanelTextWidth, theme.TextDim, 0.7f);
            return;
        }

        PortraitArt.Draw(renderer, opponent.Id, new Vector2(centerX, 210f), 46f, Mood.Neutral, _time);
        ScreenDrawing.DrawFitted(renderer, Text.Get($"opponent.{opponent.Id}.title"), new Vector2(centerX, 300f), PanelTextWidth, theme.Accent, 0.8f);
        renderer.DrawWrapped(font, Text.Get($"opponent.{opponent.Id}.rule"), centerX, 342f, PanelTextWidth, theme.Text, 0.64f);

        var record = Services.Career.RecordOf(opponent.Id);
        ScreenDrawing.DrawFitted(renderer, Text.Format("career.record", record.Wins, record.Losses), new Vector2(centerX, 550f), PanelTextWidth, theme.TextDim, 0.62f);
        ScreenDrawing.DrawFitted(renderer, Text.Format("career.best", record.BestScore), new Vector2(centerX, 580f), PanelTextWidth, theme.TextDim, 0.62f);
    }

    /// <summary>First press asks for confirmation; the second, within a few seconds, erases the career.</summary>
    private void Reset()
    {
        if (_resetConfirm <= 0f)
        {
            _resetConfirm = ConfirmSeconds;
            return;
        }

        Services.ResetCareer();
        Services.Scenes.Switch(new CareerScene(Services, _back));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
