using System;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core.Career;

namespace SharedStackDuel.Rendering;

/// <summary>How a character feels.</summary>
public enum Mood
{
    /// <summary>Calm.</summary>
    Neutral,

    /// <summary>Things are going well.</summary>
    Happy,

    /// <summary>The stack is near the top, or the duel is lost.</summary>
    Worried,
}

/// <summary>Faces of the career rivals, made of circles and rectangles.</summary>
public static class PortraitArt
{
    private static readonly Color Ink = new(38, 32, 40);
    private static readonly Color DarkHair = new(48, 34, 38);

    /// <summary>Draws a face.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="id">Who.</param>
    /// <param name="center">Center of the head.</param>
    /// <param name="size">Radius of the head.</param>
    /// <param name="mood">Expression.</param>
    /// <param name="time">Seconds, for blinking.</param>
    public static void Draw(Renderer renderer, OpponentId id, Vector2 center, float size, Mood mood, float time)
    {
        var (skin, main, detail) = Look(id);
        Vector2 At(float x, float y) => center + new Vector2(x, y) * size;
        void Box(float x, float y, float width, float height, Color color, float angle = 0f) =>
            renderer.FillRotatedRect(At(x, y), new Vector2(width, height) * size, angle, color);
        void Dot(float x, float y, float radius, Color color) => renderer.FillCircle(At(x, y), radius * size, color);

        // Slices of a half disc: hats end in a straight line instead of covering the face.
        void Dome(float x, float baseline, float halfWidth, float height, Color color)
        {
            // One slice per pixel, for a smooth curve at any size.
            var slices = Math.Max(1, (int)MathF.Ceiling(height * size));
            for (var i = 0; i < slices; i++)
            {
                var up = (i + 0.5f) / slices;
                Box(x, baseline - up * height, halfWidth * 2f * MathF.Sqrt(1f - up * up), height / slices + 0.01f, color);
            }
        }

        // From back to front: what is behind the head must never cover the face.
        DrawBehindHead(id, main, detail, Box, Dot);
        Dot(-0.55f, 1.35f, 0.45f, main);
        Dot(0.55f, 1.35f, 0.45f, main);
        Box(0f, 1.37f, 1.2f, 0.86f, main);
        Box(0f, 0.95f, 0.5f, 0.4f, Color.Lerp(skin, Color.Black, 0.15f));
        if (id != OpponentId.Nyx)
        {
            // Her ears are inside the hood.
            Dot(-0.95f, 0.1f, 0.2f, skin);
            Dot(0.95f, 0.1f, 0.2f, skin);
        }

        Dot(0f, 0f, 1f, skin);

        DrawOnHead(id, main, detail, Box, Dot, Dome);
        DrawFace(mood, time, Box, Dot);
        DrawExtras(id, main, detail, Box, Dot);
    }

    private delegate void BoxPainter(float x, float y, float width, float height, Color color, float angle = 0f);

    private delegate void DotPainter(float x, float y, float radius, Color color);

    private delegate void DomePainter(float x, float baseline, float halfWidth, float height, Color color);

    /// <summary>Skin, main color (clothes, hat) and detail color.</summary>
    private static (Color Skin, Color Main, Color Detail) Look(OpponentId id) => id switch
    {
        OpponentId.Pip => (new Color(250, 214, 178), new Color(240, 196, 60), new Color(255, 236, 150)),
        OpponentId.Marla => (new Color(206, 150, 112), new Color(196, 84, 62), new Color(240, 220, 200)),
        OpponentId.Dusty => (new Color(232, 190, 150), new Color(126, 112, 92), new Color(190, 180, 160)),
        OpponentId.Vera => (new Color(150, 102, 76), new Color(70, 130, 170), new Color(240, 240, 250)),
        OpponentId.Bruno => (new Color(240, 196, 164), new Color(222, 116, 40), new Color(60, 56, 60)),
        OpponentId.Nyx => (new Color(214, 196, 214), new Color(62, 54, 112), new Color(246, 226, 130)),
        OpponentId.Otto => (new Color(246, 210, 180), new Color(70, 150, 110), new Color(210, 120, 220)),
        _ => (new Color(178, 126, 96), new Color(130, 44, 84), new Color(250, 206, 84)),
    };

    /// <summary>Hair and hoods: the head is drawn over them, so only their edge shows.</summary>
    private static void DrawBehindHead(OpponentId id, Color main, Color detail, BoxPainter box, DotPainter dot)
    {
        switch (id)
        {
            case OpponentId.Marla:
                // The knot of the headscarf.
                box(1.08f, -0.2f, 0.5f, 0.18f, main, 0.9f);
                box(1.16f, -0.42f, 0.42f, 0.16f, main, 0.2f);
                break;
            case OpponentId.Dusty:
                // Messy gray hair around the top of the head.
                for (var i = 0; i <= 8; i++)
                {
                    var angle = MathF.PI * (1.02f + i * 0.12f);
                    dot(MathF.Cos(angle) * 0.95f, MathF.Sin(angle) * 0.95f, i % 2 == 0 ? 0.3f : 0.24f, detail);
                }

                break;
            case OpponentId.Vera:
                // A neat bun with a pencil through it.
                box(0.05f, -1.32f, 1.2f, 0.09f, new Color(240, 190, 60), -0.35f);
                dot(0f, -1.22f, 0.36f, DarkHair);
                dot(0f, -0.08f, 1.08f, DarkHair);
                break;
            case OpponentId.Bruno:
                // The peak of a cap turned backwards.
                box(-1.05f, -0.48f, 0.6f, 0.14f, main, 0.15f);
                break;
            case OpponentId.Nyx:
                // A hood all around the head.
                box(0f, -1.08f, 0.62f, 0.62f, main, MathF.PI / 4f);
                dot(0f, 0f, 1.24f, main);
                break;
            case OpponentId.Otto:
                // Hair in every direction.
                for (var i = 0; i <= 8; i++)
                {
                    var angle = MathF.PI * (1.02f + i * 0.12f);
                    box(MathF.Cos(angle) * 1.08f, MathF.Sin(angle) * 1.08f, 0.6f, 0.24f, detail, angle);
                }

                break;
            case OpponentId.Keystone:
                dot(0f, 0.02f, 1.12f, DarkHair);
                dot(-0.92f, 0.55f, 0.32f, DarkHair);
                dot(0.92f, 0.55f, 0.32f, DarkHair);
                break;
        }
    }

    /// <summary>Hats and fringes: all of them end above the eyebrows.</summary>
    private static void DrawOnHead(OpponentId id, Color main, Color detail, BoxPainter box, DotPainter dot, DomePainter dome)
    {
        switch (id)
        {
            case OpponentId.Pip:
                // A hard hat one size too big.
                dome(0f, -0.42f, 1.02f, 0.86f, main);
                box(0f, -0.88f, 0.2f, 0.8f, detail);
                box(0f, -0.44f, 2.4f, 0.15f, main);
                break;
            case OpponentId.Marla:
                dome(0f, -0.4f, 0.97f, 0.7f, main);
                box(0f, -0.44f, 1.86f, 0.12f, detail);
                break;
            case OpponentId.Dusty:
                dome(0f, -0.62f, 0.8f, 0.42f, detail);
                break;
            case OpponentId.Vera:
                dome(0f, -0.5f, 0.89f, 0.56f, DarkHair);
                break;
            case OpponentId.Bruno:
                dome(0f, -0.42f, 0.97f, 0.68f, main);
                box(0f, -0.44f, 1.84f, 0.12f, detail);
                break;
            case OpponentId.Nyx:
                // A small moon on the hood.
                dot(0f, -1.12f, 0.17f, detail);
                dot(0.08f, -1.16f, 0.14f, main);
                break;
            case OpponentId.Otto:
                dome(0f, -0.6f, 0.82f, 0.46f, detail);
                break;
            default:
                // A crown shaped like a wall.
                dome(0f, -0.56f, 0.85f, 0.5f, DarkHair);
                box(0f, -0.92f, 1.4f, 0.34f, detail);
                box(-0.56f, -1.2f, 0.28f, 0.34f, detail);
                box(0f, -1.2f, 0.28f, 0.34f, detail);
                box(0.56f, -1.2f, 0.28f, 0.34f, detail);
                dot(0f, -0.92f, 0.11f, main);
                break;
        }
    }

    private static void DrawFace(Mood mood, float time, BoxPainter box, DotPainter dot)
    {
        var blinking = time % 3.7f < 0.12f;
        foreach (var side in new[] { -1f, 1f })
        {
            if (blinking)
            {
                box(side * 0.36f, 0.08f, 0.3f, 0.06f, Ink);
            }
            else
            {
                dot(side * 0.36f, 0.08f, 0.2f, Color.White);
                dot(side * 0.36f, 0.1f, 0.1f, Ink);
            }

            // Eyebrows carry most of the expression.
            var tilt = mood switch { Mood.Worried => side * 0.4f, Mood.Happy => side * 0.12f, _ => 0f };
            box(side * 0.38f, mood == Mood.Happy ? -0.27f : -0.2f, 0.36f, 0.08f, Ink, tilt);
        }

        switch (mood)
        {
            case Mood.Happy:
                dot(0f, 0.5f, 0.26f, Ink);
                box(0f, 0.36f, 0.56f, 0.2f, Color.White);
                break;
            case Mood.Worried:
                dot(0f, 0.55f, 0.15f, Ink);
                break;
            default:
                box(0f, 0.52f, 0.42f, 0.08f, Ink);
                break;
        }
    }

    private static void DrawExtras(OpponentId id, Color main, Color detail, BoxPainter box, DotPainter dot)
    {
        switch (id)
        {
            case OpponentId.Dusty:
                // A mustache that hides half of his opinions.
                box(-0.22f, 0.36f, 0.44f, 0.16f, detail, -0.25f);
                box(0.22f, 0.36f, 0.44f, 0.16f, detail, 0.25f);
                break;
            case OpponentId.Vera:
                box(0f, 0.08f, 0.24f, 0.06f, detail);
                box(-0.36f, 0.3f, 0.5f, 0.05f, detail);
                box(0.36f, 0.3f, 0.5f, 0.05f, detail);
                break;
            case OpponentId.Bruno:
                // Stubble.
                for (var i = -2; i <= 2; i++)
                {
                    dot(i * 0.2f, 0.82f - MathF.Abs(i) * 0.05f, 0.035f, detail);
                }

                break;
            case OpponentId.Otto:
                // Goggles pushed up the forehead.
                box(0f, -0.52f, 1.7f, 0.1f, main);
                dot(-0.3f, -0.56f, 0.21f, main);
                dot(0.3f, -0.56f, 0.21f, main);
                dot(-0.3f, -0.56f, 0.14f, new Color(180, 230, 240));
                dot(0.3f, -0.56f, 0.14f, new Color(180, 230, 240));
                break;
        }
    }
}
