using System;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Input;
using SharedStackDuel.Rendering;
using SharedStackDuel.Settings;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>
/// Quick duel: against a person or the computer, with custom rules. The choices are remembered.
/// </summary>
public sealed class QuickDuelScene : Scene
{
    private static readonly bool[] OnOff = { false, true };
    private static readonly string[] HelpKeys = { "rival", "pace", "board", "pieces", "bestOf", "guide", "floor", "start", "back" };

    private readonly IScene _back;
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickDuelScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickDuel;
        _menu = new Menu { Top = 130f, Width = services.Input.UsingTouch ? TouchLayout.MenuRoom : 960f, RowHeight = 51f, TextScale = 0.88f, OnBack = GoBack }
            .Add(new ChoiceItem<RivalKind>(() => Text.Get("quick.rival"), Enum.GetValues<RivalKind>(), () => quick.Rival, value => Change(() => quick.Rival = value), value => Text.Get($"rival.{value}")))
            .Add(new ChoiceItem<FallPace>(() => Text.Get("quick.pace"), Enum.GetValues<FallPace>(), () => quick.Pace, value => Change(() => quick.Pace = value), value => Text.Get($"pace.{value}")))
            .Add(new ChoiceItem<BoardSize>(() => Text.Get("quick.board"), Enum.GetValues<BoardSize>(), () => quick.Board, value => Change(() => quick.Board = value), value => Text.Get($"board.{value}")))
            .Add(new ChoiceItem<PieceSetId>(() => Text.Get("quick.pieces"), Enum.GetValues<PieceSetId>(), () => quick.Pieces, value => Change(() => quick.Pieces = value), value => Text.Get($"pieces.{value}")))
            .Add(new ChoiceItem<int>(() => Text.Get("quick.bestOf"), QuickDuelSettings.MatchLengths, () => quick.BestOf, value => Change(() => quick.BestOf = value), value => value == 1 ? Text.Get("quick.oneDuel") : Text.Format("quick.bestOfValue", value)))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.guide"), OnOff, () => quick.LandingGuide, value => Change(() => quick.LandingGuide = value), OnOffText))
            .Add(new ChoiceItem<bool>(() => Text.Get("quick.floor"), OnOff, () => quick.RisingFloor, value => Change(() => quick.RisingFloor = value), OnOffText))
            .Add(new ButtonItem(() => Text.Get("common.start"), Start))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
        _menu.Select(Array.IndexOf(HelpKeys, "start"));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.quickDuel"), 40f);
        _menu.Draw(renderer);
        var help = HelpKeys[_menu.SelectedIndex];
        if (help == "start" && Services.Settings.QuickDuel.Rival == RivalKind.Human)
        {
            // Two people need to know who uses which keys before they start.
            DrawControls(renderer, Side.One, 598f);
            DrawControls(renderer, Side.Two, 626f);
        }
        else
        {
            ScreenDrawing.DrawFooter(renderer, Text.Get($"quick.{help}.help"), 610f);
        }

        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    private void DrawControls(Renderer renderer, Side side, float y)
    {
        var settings = Services.Settings;
        var keys = DuelControllerFactory.KeySetOf(side, settings, againstHuman: true);
        var controls = Text.Get(ControlSchemes.HelpKey(DuelControllerFactory.SchemeOf(side, settings), keys));
        var name = Text.Get(side == Side.One ? "player.one" : "player.two");
        ScreenDrawing.DrawFooter(renderer, $"{name}: {controls}", y);
    }

    private string OnOffText(bool value) => Text.Get(value ? "options.on" : "options.off");

    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start() => Services.Scenes.Switch(new DuelScene(Services, DuelSetup.ForQuickDuel(Services.Settings.QuickDuel, this)));

    private void GoBack() => Services.Scenes.Switch(_back);
}
