using System;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core;
using SharedStackDuel.Input;
using SharedStackDuel.Localization;
using SharedStackDuel.Rendering;
using SharedStackDuel.Settings;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>
/// Global preferences: language, volumes, controls, display and looks. Every change is
/// applied and saved immediately. Reachable from the main menu and from the pause menu
/// (it returns to whichever scene opened it).
/// </summary>
public sealed class OptionsScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly MenuItem _controlItem;
    private readonly MenuItem _controlTwoItem;
    private readonly MenuItem _effectsItem;

    /// <summary>Builds the options menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public OptionsScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var settings = services.Settings;

        _controlItem = new ChoiceItem<ControlScheme>(
            () => Text.Get("options.control"),
            services.Platform.ControlSchemes,
            () => settings.Control,
            scheme => Services.SetControl(Side.One, scheme),
            scheme => FormatScheme(Side.One, scheme));

        _controlTwoItem = new ChoiceItem<ControlScheme>(
            () => Text.Get("options.controlTwo"),
            services.Platform.ControlSchemes,
            () => settings.ControlTwo,
            scheme => Services.SetControl(Side.Two, scheme),
            scheme => FormatScheme(Side.Two, scheme));

        _effectsItem = new ChoiceItem<bool>(
            () => Text.Get("options.visualEffects"),
            OnOff,
            () => settings.VisualEffects,
            Services.SetVisualEffects,
            OnOffText);

        _menu = new Menu { Top = 125f, Width = services.Input.UsingTouch ? TouchLayout.MenuRoom : 960f, RowHeight = 47f, TextScale = services.Input.UsingTouch ? 0.77f : 0.85f, OnBack = GoBack }
            .Add(new ChoiceItem<Language>(
                () => Text.Get("options.language"),
                LanguageCatalog.All,
                () => Text.Current,
                language => Services.SetLanguage(language.Code),
                language => language.NativeName))
            .Add(new SliderItem(
                () => Text.Get("options.masterVolume"),
                () => settings.MasterVolume,
                value => Services.SetVolumes(value, settings.MusicVolume, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.musicVolume"),
                () => settings.MusicVolume,
                value => Services.SetVolumes(settings.MasterVolume, value, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.sfxVolume"),
                () => settings.SfxVolume,
                value => Services.SetVolumes(settings.MasterVolume, settings.MusicVolume, value)))
            .Add(_controlItem)
            .Add(_controlTwoItem);

        if (services.Platform.HasWindow)
        {
            _menu.Add(new ChoiceItem<bool>(
                () => Text.Get("options.display"),
                OnOff,
                () => settings.Fullscreen,
                Services.SetFullscreen,
                fullscreen => Text.Get(fullscreen ? "display.fullscreen" : "display.windowed")));
        }

        _menu.Add(new ChoiceItem<ThemeId>(
                () => Text.Get("options.theme"),
                Enum.GetValues<ThemeId>(),
                () => settings.Theme,
                Services.SetTheme,
                theme => Text.Get($"theme.{theme}")))
            .Add(_effectsItem)
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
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
        ScreenDrawing.DrawTitle(renderer, Text.Get("options.title"), 40f);
        _menu.Draw(renderer);

        ScreenDrawing.DrawFooter(renderer, ContextHelp(), 615f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Explains the highlighted row when it needs explaining; otherwise the controls.</summary>
    private string ContextHelp()
    {
        if (_menu.Selected == _effectsItem)
        {
            return Text.Get("options.visualEffects.help");
        }

        // Both rows show the keys used in a duel between two people; alone, any of the two sets works.
        return _menu.Selected == _controlTwoItem
            ? Text.Get(ControlSchemes.HelpKey(Services.Settings.ControlTwo, KeySet.Right))
            : Text.Get(ControlSchemes.HelpKey(Services.Settings.Control, _menu.Selected == _controlItem ? KeySet.Left : KeySet.Both));
    }

    /// <summary>Name of a control scheme, with a warning when the gamepad is unplugged.</summary>
    private string FormatScheme(Side side, ControlScheme scheme)
    {
        var name = Text.Get(ControlSchemes.NameKey(scheme));
        var index = DuelControllerFactory.GamePadOf(side, Services.Settings);
        var connected = index == PlayerIndex.Two ? Input.IsSecondGamePadConnected : Input.IsGamePadConnected;
        return scheme == ControlScheme.Gamepad && !connected
            ? Text.Format("control.disconnected", name)
            : name;
    }

    /// <summary>"On" or "Off" in the current language.</summary>
    private string OnOffText(bool value) => Text.Get(value ? "options.on" : "options.off");

    /// <summary>Returns to the scene that opened the options.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);
}
