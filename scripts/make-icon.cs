#:property PublishAot=false
// Draws the application icon in code and writes src/SharedStackDuel/Icon.ico (window and .exe
// icon, several sizes) and src/SharedStackDuel/Icon.bmp (window icon on Linux and macOS).
// Run from the repository root:
//
//     dotnet run scripts/make-icon.cs
//
// The picture is a stack of blue and orange blocks with one piece about to land, on a dark
// blue tile. Shapes are
// drawn at four times the final size and averaged down, which smooths the edges.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "SharedStackDuel");
var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };

var pngs = new List<byte[]>();
foreach (var size in sizes)
{
    pngs.Add(Png.Encode(Icon.Render(size), size));
}

File.WriteAllBytes(Path.Combine(folder, "Icon.ico"), Ico.Pack(sizes, pngs));
File.WriteAllBytes(Path.Combine(folder, "Icon.bmp"), Bmp.Encode(Icon.Render(128), 128));
Console.WriteLine($"Wrote {Path.Combine(folder, "Icon.ico")} and Icon.bmp");

/// <summary>The drawing itself, in a unit square (0 to 1).</summary>
internal static class Icon
{
    private const int Supersample = 4;

    public static Vector4[] Render(int size)
    {
        var big = size * Supersample;
        var canvas = new Canvas(big);

        // Background: a rounded tile.
        canvas.RoundedRect(0.02f, 0.02f, 0.98f, 0.98f, 0.2f, Rgb(12, 22, 44));
        canvas.RoundedRect(0.06f, 0.06f, 0.94f, 0.94f, 0.17f, Rgb(26, 44, 82));

        // Four columns of blocks, as text: B is a blue block, O an orange one. The gap in the
        // stack fits the falling piece: the whole game in one picture.
        var picture = new[]
        {
            "..O.",
            "....",
            "BB.O",
            "OBBO",
        };
        const float block = 0.18f;
        const float left = 0.14f;
        const float top = 0.14f;
        for (var y = 0; y < picture.Length; y++)
        {
            for (var x = 0; x < picture[y].Length; x++)
            {
                if (picture[y][x] != '.')
                {
                    Block(canvas, left + x * block, top + y * block, block, picture[y][x] == 'B');
                }
            }
        }

        // An arrow between the piece and its place.
        var center = left + 2.5f * block;
        canvas.Line(new Vector2(center, top + 1.2f * block), new Vector2(center, top + 1.75f * block), 0.03f, Rgb(255, 206, 84));
        canvas.Line(new Vector2(center - 0.045f, top + 1.52f * block), new Vector2(center, top + 1.8f * block), 0.03f, Rgb(255, 206, 84));
        canvas.Line(new Vector2(center + 0.045f, top + 1.52f * block), new Vector2(center, top + 1.8f * block), 0.03f, Rgb(255, 206, 84));

        return canvas.Downsample(Supersample);
    }

    private static void Block(Canvas canvas, float x, float y, float size, bool blue)
    {
        var color = blue ? Rgb(66, 170, 235) : Rgb(245, 134, 72);
        var dark = blue ? Rgb(40, 108, 156) : Rgb(168, 84, 40);
        const float gap = 0.008f;
        canvas.RoundedRect(x + gap, y + gap, x + size - gap, y + size - gap, 0.025f, dark);
        canvas.RoundedRect(x + gap, y + gap, x + size - gap * 3f, y + size - gap * 3f, 0.025f, color);
        var center = new Vector2(x + size / 2f, y + size / 2f);
        if (blue)
        {
            canvas.Circle(center, 0.036f, dark);
        }
        else
        {
            canvas.Line(center - new Vector2(0.045f, 0.022f), center + new Vector2(0.045f, -0.022f), 0.02f, dark);
            canvas.Line(center - new Vector2(0.045f, -0.022f), center + new Vector2(0.045f, 0.022f), 0.02f, dark);
        }
    }

    private static Vector4 Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);
}

/// <summary>A tiny software painter: shapes are tested pixel by pixel, the last one drawn wins.</summary>
internal sealed class Canvas
{
    private readonly int _size;
    private readonly Vector4[] _pixels;

    public Canvas(int size)
    {
        _size = size;
        _pixels = new Vector4[size * size];
    }

    public void Circle(Vector2 center, float radius, Vector4 color) =>
        Fill(center - new Vector2(radius), center + new Vector2(radius), point => Vector2.Distance(point, center) <= radius, color);

    public void Ring(Vector2 center, float radius, float width, Vector4 color) =>
        Fill(center - new Vector2(radius + width), center + new Vector2(radius + width), point => MathF.Abs(Vector2.Distance(point, center) - radius) <= width / 2f, color);

    public void Line(Vector2 from, Vector2 to, float width, Vector4 color)
    {
        var min = Vector2.Min(from, to) - new Vector2(width);
        var max = Vector2.Max(from, to) + new Vector2(width);
        Fill(min, max, point => DistanceToSegment(point, from, to) <= width / 2f, color);
    }

    public void RoundedRect(float left, float top, float right, float bottom, float corner, Vector4 color) =>
        Fill(new Vector2(left, top), new Vector2(right, bottom), point =>
        {
            var x = Math.Clamp(point.X, left + corner, right - corner);
            var y = Math.Clamp(point.Y, top + corner, bottom - corner);
            return Vector2.Distance(point, new Vector2(x, y)) <= corner;
        }, color);

    public Vector4[] Downsample(int factor)
    {
        var size = _size / factor;
        var result = new Vector4[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var sum = Vector4.Zero;
                for (var dy = 0; dy < factor; dy++)
                {
                    for (var dx = 0; dx < factor; dx++)
                    {
                        sum += _pixels[(y * factor + dy) * _size + x * factor + dx];
                    }
                }

                result[y * size + x] = sum / (factor * factor);
            }
        }

        return result;
    }

    private void Fill(Vector2 min, Vector2 max, Func<Vector2, bool> inside, Vector4 color)
    {
        var x0 = Math.Max(0, (int)(min.X * _size));
        var y0 = Math.Max(0, (int)(min.Y * _size));
        var x1 = Math.Min(_size - 1, (int)(max.X * _size) + 1);
        var y1 = Math.Min(_size - 1, (int)(max.Y * _size) + 1);
        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                if (inside(new Vector2((x + 0.5f) / _size, (y + 0.5f) / _size)))
                {
                    _pixels[y * _size + x] = color;
                }
            }
        }
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Math.Clamp(Vector2.Dot(point - a, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector2.Distance(point, a + ab * t);
    }
}

/// <summary>Minimal PNG writer: 8-bit RGBA, no filtering, zlib-compressed.</summary>
internal static class Png
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(Vector4[] pixels, int size)
    {
        var raw = new MemoryStream();
        for (var y = 0; y < size; y++)
        {
            raw.WriteByte(0);
            for (var x = 0; x < size; x++)
            {
                var p = pixels[y * size + x];
                raw.WriteByte(ToByte(p.W > 0f ? p.X / p.W : 0f));
                raw.WriteByte(ToByte(p.W > 0f ? p.Y / p.W : 0f));
                raw.WriteByte(ToByte(p.W > 0f ? p.Z / p.W : 0f));
                raw.WriteByte(ToByte(p.W));
            }
        }

        var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        var output = new MemoryStream();
        output.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        var header = new byte[13];
        WriteBigEndian(header, 0, (uint)size);
        WriteBigEndian(header, 4, (uint)size);
        header[8] = 8;
        header[9] = 6;
        Chunk(output, "IHDR", header);
        Chunk(output, "IDAT", compressed.ToArray());
        Chunk(output, "IEND", Array.Empty<byte>());
        return output.ToArray();
    }

    internal static byte ToByte(float value) => (byte)Math.Clamp((int)MathF.Round(value * 255f), 0, 255);

    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        WriteBigEndian(length, 0, (uint)data.Length);
        output.Write(length);
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(data);
        var crc = 0xFFFFFFFFu;
        foreach (var b in typeBytes)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        var crcBytes = new byte[4];
        WriteBigEndian(crcBytes, 0, crc ^ 0xFFFFFFFFu);
        output.Write(crcBytes);
    }

    private static void WriteBigEndian(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (var n = 0u; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

/// <summary>An .ico file is a small directory of images; modern Windows accepts PNG images inside.</summary>
internal static class Ico
{
    public static byte[] Pack(int[] sizes, List<byte[]> pngs)
    {
        var output = new MemoryStream();
        var writer = new BinaryWriter(output);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            // A size of 256 is written as 0: the field is one byte.
            writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(pngs[i].Length);
            writer.Write(offset);
            offset += pngs[i].Length;
        }

        foreach (var png in pngs)
        {
            writer.Write(png);
        }

        return output.ToArray();
    }
}

/// <summary>24-bit BMP (bottom row first, rows padded to 4 bytes), what MonoGame loads as the window icon.</summary>
internal static class Bmp
{
    public static byte[] Encode(Vector4[] pixels, int size)
    {
        var rowBytes = (size * 3 + 3) / 4 * 4;
        var imageBytes = rowBytes * size;
        var output = new MemoryStream();
        var writer = new BinaryWriter(output);
        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(54 + imageBytes);
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(size);
        writer.Write(size);
        writer.Write((ushort)1);
        writer.Write((ushort)24);
        writer.Write(0);
        writer.Write(imageBytes);
        writer.Write(3780);
        writer.Write(3780);
        writer.Write(0);
        writer.Write(0);
        for (var y = size - 1; y >= 0; y--)
        {
            for (var x = 0; x < size; x++)
            {
                // No alpha in a 24-bit BMP: transparent corners become the window's dark blue.
                var p = pixels[y * size + x];
                var background = new Vector3(12f, 22f, 44f) / 255f;
                var color = new Vector3(p.X, p.Y, p.Z) + background * (1f - p.W);
                writer.Write(Png.ToByte(color.Z));
                writer.Write(Png.ToByte(color.Y));
                writer.Write(Png.ToByte(color.X));
            }

            for (var pad = size * 3; pad < rowBytes; pad++)
            {
                writer.Write((byte)0);
            }
        }

        return output.ToArray();
    }
}
