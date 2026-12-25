using Microsoft.Xna.Framework;
using SharedStackDuel.Settings;

namespace SharedStackDuel.Rendering;

/// <summary>
/// Colors of the menus and the HUD. Scenes ask the <see cref="Renderer"/> for its current
/// theme instead of hard-coding colors, so switching themes is instant.
/// </summary>
/// <param name="Background">Screen background.</param>
/// <param name="Panel">Boxes drawn over everything else (HUD panels, the board).</param>
/// <param name="Line">Quiet decorations and outlines.</param>
/// <param name="Text">Main text.</param>
/// <param name="TextDim">Secondary text (hints, locked rivals).</param>
/// <param name="Accent">Highlights: selected menu row, titles, stars.</param>
/// <param name="Good">Good news: a win, a cleared row, an unlocked rival.</param>
/// <param name="Bad">Bad news: a defeat, the stack near the top.</param>
/// <param name="PlayerOne">Blocks of player one.</param>
/// <param name="PlayerTwo">Blocks of player two.</param>
/// <param name="Rubble">Blocks nobody placed.</param>
public sealed record Theme(
    Color Background,
    Color Panel,
    Color Line,
    Color Text,
    Color TextDim,
    Color Accent,
    Color Good,
    Color Bad,
    Color PlayerOne,
    Color PlayerTwo,
    Color Rubble);

/// <summary>The available themes, indexed by <see cref="ThemeId"/>.</summary>
public static class ThemeCatalog
{
    /// <summary>Returns the colors of a theme.</summary>
    /// <param name="id">Which theme.</param>
    public static Theme Get(ThemeId id) => id switch
    {
        ThemeId.RetroGreen => new Theme(
            new Color(6, 18, 10), new Color(14, 34, 20), new Color(40, 90, 52), new Color(170, 255, 170),
            new Color(90, 150, 100), new Color(220, 255, 120), new Color(120, 255, 140), new Color(255, 150, 90),
            new Color(70, 200, 110), new Color(214, 214, 90), new Color(66, 92, 72)),
        ThemeId.Sunset => new Theme(
            new Color(38, 16, 46), new Color(56, 26, 66), new Color(110, 64, 120), new Color(255, 232, 220),
            new Color(190, 150, 170), new Color(255, 176, 84), new Color(140, 230, 150), new Color(255, 92, 122),
            new Color(120, 130, 250), new Color(255, 150, 70), new Color(112, 86, 120)),
        ThemeId.Paper => new Theme(
            new Color(238, 233, 220), new Color(250, 247, 238), new Color(196, 186, 166), new Color(40, 40, 48),
            new Color(118, 110, 100), new Color(214, 90, 36), new Color(40, 140, 70), new Color(196, 44, 72),
            new Color(48, 118, 190), new Color(226, 120, 40), new Color(156, 148, 134)),
        _ => new Theme(
            new Color(12, 22, 44), new Color(20, 34, 64), new Color(58, 86, 134), new Color(228, 238, 252),
            new Color(134, 156, 194), new Color(255, 206, 84), new Color(110, 220, 130), new Color(255, 107, 107),
            new Color(66, 170, 235), new Color(245, 134, 72), new Color(104, 114, 134)),
    };
}
