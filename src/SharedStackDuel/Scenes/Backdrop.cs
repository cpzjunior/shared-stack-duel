using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Rendering;

namespace SharedStackDuel.Scenes;

/// <summary>
/// Dim decoration behind the menus: a faint plan grid and pieces of both rivals drifting down.
/// They come from the same catalog as the game, so a new shape shows up here too.
/// </summary>
public sealed class Backdrop
{
    private const int PieceCount = 12;
    private const float BlockSize = 34f;
    private const float Margin = 160f;

    private readonly List<Drifter> _drifters = new();
    private readonly int _width;
    private readonly int _height;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;
        var kinds = Enum.GetValues<PieceKind>();
        for (var i = 0; i < PieceCount; i++)
        {
            // Evenly spread columns with scattered heights: random enough, and never a clump.
            _drifters.Add(new Drifter(
                PieceCatalog.Get(kinds[i % kinds.Length]),
                i % PieceShape.OrientationCount,
                (i + 0.5f) * width / PieceCount,
                i * 397f % (height + Margin * 2f) - Margin,
                18f + i * 7 % 22,
                i % 2 == 0 ? BlockOwner.One : BlockOwner.Two));
        }
    }

    /// <summary>Moves the decoration.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var drifter in _drifters)
        {
            drifter.Y += drifter.Speed * deltaSeconds;
            if (drifter.Y > _height + Margin)
            {
                drifter.Y = -Margin;
            }
        }
    }

    /// <summary>Draws the grid and the pieces.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var line = renderer.Theme.Line * 0.18f;
        for (var x = 0; x < _width; x += 40)
        {
            renderer.FillRect(x, 0f, x % 200 == 0 ? 2f : 1f, _height, line);
        }

        for (var y = 0; y < _height; y += 40)
        {
            renderer.FillRect(0f, y, _width, y % 200 == 0 ? 2f : 1f, line);
        }

        foreach (var drifter in _drifters)
        {
            BlockArt.DrawShape(renderer, drifter.Shape, drifter.Rotation, new Vector2(drifter.X, drifter.Y), BlockSize, drifter.Owner, 0.08f);
        }
    }

    /// <summary>A decorative piece.</summary>
    private sealed class Drifter
    {
        public Drifter(PieceShape shape, int rotation, float x, float y, float speed, BlockOwner owner)
        {
            Shape = shape;
            Rotation = rotation;
            X = x;
            Y = y;
            Speed = speed;
            Owner = owner;
        }

        public PieceShape Shape { get; }

        public int Rotation { get; }

        public float X { get; }

        public float Y { get; set; }

        public float Speed { get; }

        public BlockOwner Owner { get; }
    }
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawText(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, TextAlign.Center, 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f) =>
        DrawFitted(renderer, text, new Vector2(renderer.Width / 2f, y), 1220f, renderer.Theme.TextDim, 0.7f);

    /// <summary>Centered text that shrinks when a translation is wider than the room it has.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="top">Center of the top edge.</param>
    /// <param name="maxWidth">Room for the text.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size when it fits.</param>
    public static void DrawFitted(Renderer renderer, string text, Vector2 top, float maxWidth, Color color, float scale)
    {
        var width = renderer.MeasureWidth(renderer.UiFont, text, scale);
        renderer.DrawText(renderer.UiFont, text, top, color, TextAlign.Center, width > maxWidth ? scale * maxWidth / width : scale);
    }

    /// <summary>
    /// A five-pointed star. The fonts only have Latin-1 characters, so the stars on screen are
    /// drawn, not typed: five spikes, each one built from slices that get narrower.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the star.</param>
    /// <param name="radius">Distance from the center to a tip.</param>
    /// <param name="color">Fill color.</param>
    public static void DrawStar(Renderer renderer, Vector2 center, float radius, Color color)
    {
        const int slices = 12;
        const float innerRadius = 0.42f;
        var length = radius / slices;
        for (var i = 0; i < 5; i++)
        {
            var angle = -MathF.PI / 2f + i * MathF.Tau / 5f;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            for (var slice = 0; slice < slices; slice++)
            {
                var distance = (slice + 0.5f) / slices;

                // Two neighbor spikes meet at 36 degrees, so near the center the width follows that angle.
                var width = distance < innerRadius
                    ? distance * 2f * MathF.Tan(MathF.PI / 5f)
                    : (1f - distance) / (1f - innerRadius) * innerRadius * 2f * MathF.Tan(MathF.PI / 5f);
                renderer.FillRotatedRect(center + direction * distance * radius, new Vector2(length + 0.6f, width * radius), angle, color);
            }
        }
    }

    /// <summary>A row of stars: earned ones in the accent color, the rest dim.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="left">Center of the first star.</param>
    /// <param name="earned">Stars earned.</param>
    /// <param name="total">Stars in the row.</param>
    /// <param name="radius">Size of each star.</param>
    /// <param name="spacing">Distance between star centers; 0 packs them close together.</param>
    public static void DrawStarRow(Renderer renderer, Vector2 left, int earned, int total, float radius, float spacing = 0f)
    {
        var step = spacing > 0f ? spacing : radius * 2.4f;
        for (var i = 0; i < total; i++)
        {
            var color = i < earned ? renderer.Theme.Accent : renderer.Theme.Line;
            DrawStar(renderer, left + new Vector2(i * step, 0f), radius, color);
        }
    }

    /// <summary>A time as minutes and seconds, such as "1:05".</summary>
    /// <param name="seconds">Time in seconds.</param>
    public static string Clock(float seconds)
    {
        var whole = (int)MathF.Ceiling(MathF.Max(0f, seconds));
        return $"{whole / 60}:{(whole % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture)}";
    }
}
