using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Localization;
using SharedStackDuel.Rendering;

namespace SharedStackDuel.Scenes;

/// <summary>
/// The two side panels and the round counter. Upcoming pieces appear in the panel of whoever
/// will receive them, so "what do I get next?" and "what will I leave for my rival?" are
/// answered with one look.
/// </summary>
public static class DuelHud
{
    /// <summary>Width of a side panel.</summary>
    internal const int PanelWidth = 340;

    /// <summary>Width of the texts in a panel.</summary>
    internal const float TextWidth = PanelWidth - 32f;

    private const int PanelTop = 30;
    private const int PanelHeight = 662;
    private const float PreviewSize = 20f;

    /// <summary>Draws the panels and the round counter.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="duel">The duel.</param>
    /// <param name="setup">What is being played.</param>
    /// <param name="banter">What the rival is saying.</param>
    /// <param name="time">Seconds, for animations.</param>
    public static void Draw(Renderer renderer, Localizer text, Duel duel, DuelSetup setup, Banter banter, float time)
    {
        DrawPanel(renderer, text, duel, setup, Side.One, new Rectangle(24, PanelTop, PanelWidth, PanelHeight), time);
        var right = new Rectangle(GameInfo.VirtualWidth - 24 - PanelWidth, PanelTop, PanelWidth, PanelHeight);
        DrawPanel(renderer, text, duel, setup, Side.Two, right, time);
        if (setup.Opponent is { } opponent)
        {
            DrawGoals(renderer, text, duel, opponent, new Vector2(24 + PanelWidth / 2f, 560f));
            var mood = duel.Result is { } result
                ? result.Winner == Side.Two ? Mood.Happy : Mood.Worried
                : duel.InDanger ? Mood.Worried : Mood.Neutral;
            PortraitArt.Draw(renderer, opponent.Id, new Vector2(right.Center.X, 500f), 40f, mood, time);
        }

        if (banter.Key is { } key)
        {
            renderer.DrawWrapped(renderer.UiFont, text.Get(key), right.Center.X, 590f, TextWidth, renderer.Theme.Text, 0.6f);
        }

        // How many times faster than in the first round: a number the player can feel.
        var speed = duel.Rules.StartSecondsPerRow / duel.Rules.SecondsPerRow(duel.Round);
        var status = text.Format("hud.round", duel.Round, speed.ToString("0.0", text.Culture));
        ScreenDrawing.DrawFitted(renderer, status, new Vector2(640f, 2f), 440f, renderer.Theme.TextDim, 0.62f);
    }

    private static void DrawPanel(Renderer renderer, Localizer text, Duel duel, DuelSetup setup, Side side, Rectangle area, float time)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var color = BlockArt.ColorOf(theme, side.ToBlock());
        var active = duel.Phase != DuelPhase.Over && duel.Phase != DuelPhase.Countdown && duel.Turn == side;
        renderer.FillRect(area, theme.Panel * (active ? 0.95f : 0.6f));
        renderer.DrawRectOutline(area, active ? color : theme.Line, active ? 4 : 2);

        float x = area.Center.X;
        ScreenDrawing.DrawFitted(renderer, setup.NameOf(side, text), new Vector2(x, 44f), TextWidth, color, 0.85f);
        if (active)
        {
            var pulse = 0.75f + 0.25f * MathF.Sin(time * 6f);
            ScreenDrawing.DrawFitted(renderer, text.Get("hud.turn"), new Vector2(x, 80f), TextWidth, theme.Accent * pulse, 0.62f);
        }

        DrawWins(renderer, setup.Match, side, new Vector2(x, 122f), color);
        DrawPreview(renderer, text, duel, side, area, 140f);

        var stats = duel.StatsOf(side);
        var rows = new[]
        {
            (text.Get("hud.score"), stats.Score),
            (text.Get("hud.lines"), stats.Lines),
            (text.Get("hud.pieces"), stats.Pieces),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 325f + i * 36f;

            // Points decide the duel, so the leader's score stands out.
            var leads = i == 0 && stats.Score > duel.StatsOf(side.Opponent()).Score;
            renderer.DrawText(font, rows[i].Item1, new Vector2(area.X + 20f, y), theme.TextDim, TextAlign.Left, 0.66f);
            renderer.DrawText(font, rows[i].Item2.ToString(CultureInfo.InvariantCulture), new Vector2(area.Right - 20f, y), leads ? theme.Accent : theme.Text, TextAlign.Right, 0.66f);
        }
    }

    /// <summary>One small square per win needed, filled when won. Single duels need none.</summary>
    private static void DrawWins(Renderer renderer, DuelMatch match, Side side, Vector2 center, Color color)
    {
        if (match.WinsNeeded == 1)
        {
            return;
        }

        const float step = 26f;
        var left = center.X - (match.WinsNeeded - 1) * step / 2f;
        for (var i = 0; i < match.WinsNeeded; i++)
        {
            renderer.FillRotatedRect(new Vector2(left + i * step, center.Y), new Vector2(15f), 0f, i < match.WinsOf(side) ? color : renderer.Theme.Line);
        }
    }

    private static void DrawPreview(Renderer renderer, Localizer text, Duel duel, Side side, Rectangle area, float top)
    {
        var theme = renderer.Theme;
        ScreenDrawing.DrawFitted(renderer, text.Get("hud.next"), new Vector2(area.Center.X, top), TextWidth, theme.TextDim, 0.62f);
        var box = new Rectangle(area.X + 30, (int)top + 28, area.Width - 60, 130);
        renderer.FillRect(box, theme.Background * 0.6f);

        var pieces = PiecesFor(duel, side);
        if (duel.Rules.PreviewCount == 0)
        {
            renderer.DrawTextCentered(renderer.UiFont, "?", box.Center.ToVector2(), theme.TextDim, 1.4f);
            return;
        }

        for (var i = 0; i < pieces.Count; i++)
        {
            // The first piece is big; the one after it is smaller and dimmer.
            var center = new Vector2(pieces.Count == 1 ? box.Center.X : box.X + box.Width * (i == 0 ? 0.33f : 0.76f), box.Center.Y);
            BlockArt.DrawShape(renderer, PieceCatalog.Get(pieces[i]), 0, center, i == 0 ? PreviewSize * 1.3f : PreviewSize, side.ToBlock(), i == 0 ? 1f : 0.6f);
        }
    }

    /// <summary>
    /// Upcoming pieces of one rival. The preview list alternates: during a turn, its first
    /// piece goes to the other rival, the second comes back, and so on.
    /// </summary>
    /// <param name="duel">The duel.</param>
    /// <param name="side">Which rival.</param>
    internal static IReadOnlyList<PieceKind> PiecesFor(Duel duel, Side side)
    {
        // Before the first turn nobody holds a piece yet, so the list starts with whoever plays first.
        var owner = duel.TurnNumber == 0 ? duel.Turn : duel.Turn.Opponent();
        var pieces = new List<PieceKind>();
        foreach (var kind in duel.Preview)
        {
            if (owner == side)
            {
                pieces.Add(kind);
            }

            owner = owner.Opponent();
        }

        return pieces;
    }

    /// <summary>Progress of the two extra stars, under the player's numbers.</summary>
    private static void DrawGoals(Renderer renderer, Localizer text, Duel duel, Core.Career.Opponent opponent, Vector2 top)
    {
        var theme = renderer.Theme;
        var lines = duel.StatsOf(Side.One).Lines;
        var goals = new[]
        {
            (text.Format("hud.goal.builder", Math.Min(lines, opponent.LinesForStar), opponent.LinesForStar), lines >= opponent.LinesForStar ? theme.Accent : theme.TextDim),
            (text.Format("hud.goal.quick", opponent.RoundsForStar), duel.Round <= opponent.RoundsForStar ? theme.Accent : theme.TextDim * 0.5f),
        };
        for (var i = 0; i < goals.Length; i++)
        {
            var y = top.Y + i * 40f;
            ScreenDrawing.DrawStar(renderer, new Vector2(top.X - PanelWidth / 2f + 30f, y + 12f), 11f, goals[i].Item2);
            renderer.DrawText(renderer.UiFont, goals[i].Item1, new Vector2(top.X - PanelWidth / 2f + 50f, y), theme.Text, TextAlign.Left, 0.6f);
        }
    }
}
