using Microsoft.Xna.Framework;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Rendering;
using SharedStackDuel.Settings;
using SharedStackDuel.UI;

namespace SharedStackDuel.Scenes;

/// <summary>Title screen: career, two players, quick duel, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 315f }
            .Add(new ButtonItem(() => Text.Get("menu.career"), () => Services.Scenes.Switch(new CareerScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.twoPlayers"), PlayWithTwo))
            .Add(new ButtonItem(() => Text.Get("menu.quickDuel"), () => Services.Scenes.Switch(new QuickDuelScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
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

        renderer.DrawText(renderer.TitleFont, GameInfo.Title, new Vector2(640f, 130f), renderer.Theme.Text, TextAlign.Center);
        renderer.DrawText(renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 225f), renderer.Theme.Accent, TextAlign.Center);

        _menu.Draw(renderer);

        ScreenDrawing.DrawStar(renderer, new Vector2(40f, 40f), 14f, renderer.Theme.Accent);
        renderer.DrawText(renderer.UiFont, $"{Services.Career.TotalStars}/{OpponentCatalog.MaxStars}", new Vector2(62f, 26f), renderer.Theme.Text, TextAlign.Left, 0.8f);

        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 695f), renderer.Theme.TextDim * 0.6f, TextAlign.Right, 0.55f);
    }

    /// <summary>The quick duel screen with "another person" already chosen: easy to find, same rules to set.</summary>
    private void PlayWithTwo()
    {
        Services.Settings.QuickDuel.Rival = RivalKind.Human;
        Services.SaveSettings();
        Services.Scenes.Switch(new QuickDuelScene(Services, this));
    }
}
