using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Pieces;

namespace SharedStackDuel.Rendering;

/// <summary>
/// Draws blocks, pieces and the board. Blocks show who placed them, by color and by mark (a
/// stud, a bar, a crack), so the game does not depend on telling two colors apart.
/// </summary>
public static class BlockArt
{
    /// <summary>Color of the blocks of an owner.</summary>
    /// <param name="theme">Current theme.</param>
    /// <param name="owner">Who placed the block.</param>
    public static Color ColorOf(Theme theme, BlockOwner owner) => owner switch
    {
        BlockOwner.One => theme.PlayerOne,
        BlockOwner.Two => theme.PlayerTwo,
        _ => theme.Rubble,
    };

    /// <summary>Draws one block.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="position">Top-left corner.</param>
    /// <param name="size">Side in pixels.</param>
    /// <param name="owner">Who placed it.</param>
    /// <param name="opacity">From 0 to 1.</param>
    public static void DrawBlock(Renderer renderer, Vector2 position, float size, BlockOwner owner, float opacity = 1f)
    {
        var color = ColorOf(renderer.Theme, owner);
        var dark = Color.Lerp(color, Color.Black, 0.35f) * opacity;
        var light = Color.Lerp(color, Color.White, 0.35f) * opacity;
        var gap = MathF.Max(1f, size / 30f);
        var edge = MathF.Max(1f, size / 10f);
        var x = position.X + gap;
        var y = position.Y + gap;
        var side = size - gap * 2f;

        renderer.FillRect(x, y, side, side, dark);
        renderer.FillRect(x, y, side - edge, side - edge, light);
        renderer.FillRect(x + edge, y + edge, side - edge * 2f, side - edge * 2f, color * opacity);

        var center = position + new Vector2(size / 2f);
        switch (owner)
        {
            case BlockOwner.One:
                renderer.FillCircle(center, size * 0.2f, dark);
                renderer.FillCircle(center - new Vector2(gap), size * 0.17f, light);
                break;
            case BlockOwner.Two:
                renderer.FillRect(x + side * 0.22f, center.Y - size * 0.17f, side * 0.56f, size * 0.1f, dark);
                renderer.FillRect(x + side * 0.22f, center.Y + size * 0.07f, side * 0.56f, size * 0.1f, dark);
                break;
            default:
                renderer.DrawLine(position + new Vector2(size * 0.3f, size * 0.2f), center, edge * 0.7f, dark);
                renderer.DrawLine(center, position + new Vector2(size * 0.42f, size * 0.8f), edge * 0.7f, dark);
                break;
        }
    }

    /// <summary>Draws a shape centered on a point (previews, menus).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="rotation">Quarter turns clockwise.</param>
    /// <param name="center">Center of the box around it.</param>
    /// <param name="size">Side of a block.</param>
    /// <param name="owner">Whose blocks.</param>
    /// <param name="opacity">From 0 to 1.</param>
    public static void DrawShape(Renderer renderer, PieceShape shape, int rotation, Vector2 center, float size, BlockOwner owner, float opacity = 1f)
    {
        var orientation = shape.Orientation(rotation);
        var corner = center - new Vector2(orientation.Width, orientation.Height) * size / 2f;
        foreach (var cell in orientation.Cells)
        {
            DrawBlock(renderer, corner + new Vector2(cell.X, cell.Y) * size, size, owner, opacity);
        }
    }

    /// <summary>Draws the empty board: air above, grid below, and the line nobody may build over.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="layout">Where the board is.</param>
    /// <param name="shake">Shake offset.</param>
    /// <param name="danger">True when the stack is close to the top.</param>
    /// <param name="time">Seconds, for the pulse.</param>
    public static void DrawFrame(Renderer renderer, BoardLayout layout, Vector2 shake, bool danger, float time)
    {
        var theme = renderer.Theme;
        var bounds = layout.Bounds;
        bounds.Offset(shake);
        var air = layout.AirBounds;
        air.Offset(shake);

        renderer.FillRect(air, theme.Panel * 0.45f);
        renderer.FillRect(bounds, Color.Lerp(theme.Panel, theme.Background, 0.35f));
        for (var x = 1; x < layout.Columns; x++)
        {
            renderer.FillRect(bounds.X + x * BoardLayout.CellSize, bounds.Y, 1f, bounds.Height, theme.Line * 0.3f);
        }

        for (var y = 1; y < layout.Rows; y++)
        {
            renderer.FillRect(bounds.X, bounds.Y + y * BoardLayout.CellSize, bounds.Width, 1f, theme.Line * 0.3f);
        }

        // Side walls and floor.
        renderer.FillRect(bounds.X - 6f, air.Y, 6f, air.Height + bounds.Height + 6f, theme.Line);
        renderer.FillRect(bounds.Right, air.Y, 6f, air.Height + bounds.Height + 6f, theme.Line);
        renderer.FillRect(bounds.X, bounds.Bottom, bounds.Width, 6f, theme.Line);

        // The limit: a dashed line that pulses when the stack is near.
        var pulse = danger ? 0.65f + 0.35f * MathF.Sin(time * 8f) : 0.55f;
        const int dash = 15;
        for (var x = 0; x < bounds.Width; x += dash * 2)
        {
            renderer.FillRect(bounds.X + x, bounds.Y - 2f, dash, 4f, theme.Bad * pulse);
        }
    }

    /// <summary>Draws the stack; rows being cleared flash and shrink.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="layout">Where the board is.</param>
    /// <param name="board">The stack.</param>
    /// <param name="clearing">Rows being cleared.</param>
    /// <param name="progress">How far the clearing went, from 0 to 1.</param>
    /// <param name="shake">Shake offset.</param>
    public static void DrawStack(Renderer renderer, BoardLayout layout, Board board, IReadOnlyList<int> clearing, float progress, Vector2 shake)
    {
        for (var y = 0; y < board.Height; y++)
        {
            for (var x = 0; x < board.Width; x++)
            {
                var owner = board[x, y];
                if (owner != BlockOwner.None)
                {
                    DrawBlock(renderer, layout.ToScreen(new Cell(x, y)) + shake, BoardLayout.CellSize, owner);
                }
            }
        }

        foreach (var row in clearing)
        {
            var height = BoardLayout.CellSize * (1f - progress * 0.8f);
            var top = layout.Top + row * BoardLayout.CellSize + (BoardLayout.CellSize - height) / 2f;
            var area = layout.Bounds;
            renderer.FillRect(area.X + shake.X, layout.Top + row * BoardLayout.CellSize + shake.Y, area.Width, BoardLayout.CellSize, renderer.Theme.Panel * progress);
            renderer.FillRect(area.X + shake.X, top + shake.Y, area.Width, height, Color.White * (0.85f - progress * 0.4f));
        }
    }

    /// <summary>Draws the piece in play.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="layout">Where the board is.</param>
    /// <param name="piece">The piece.</param>
    /// <param name="owner">Whose turn it is.</param>
    /// <param name="shake">Shake offset.</param>
    public static void DrawPiece(Renderer renderer, BoardLayout layout, FallingPiece piece, BlockOwner owner, Vector2 shake)
    {
        foreach (var cell in piece.Cells)
        {
            DrawBlock(renderer, layout.ToScreen(cell) + shake, BoardLayout.CellSize, owner);
        }
    }

    /// <summary>Draws the outline of where the piece will land.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="layout">Where the board is.</param>
    /// <param name="landing">The piece at its landing place.</param>
    /// <param name="owner">Whose turn it is.</param>
    public static void DrawGuide(Renderer renderer, BoardLayout layout, FallingPiece landing, BlockOwner owner)
    {
        // Red when landing there ends the duel and pays the rival: the guide teaches the rule too.
        var color = landing.Y < 0 ? renderer.Theme.Bad : ColorOf(renderer.Theme, owner);
        foreach (var cell in landing.Cells)
        {
            var corner = layout.ToScreen(cell);
            var area = new Rectangle((int)corner.X + 2, (int)corner.Y + 2, BoardLayout.CellSize - 4, BoardLayout.CellSize - 4);
            renderer.FillRect(area, color * 0.15f);
            renderer.DrawRectOutline(area, color * 0.75f);
        }
    }
}
