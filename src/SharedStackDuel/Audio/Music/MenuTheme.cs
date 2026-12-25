using System.Collections.Generic;

namespace SharedStackDuel.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game. Two short phrases take
/// turns, one low and one high, like two rivals placing a piece each.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>A steady 96 BPM in G major, warm and unhurried: G - Em - C - D, with an Am - C - G - D
/// contrast in the third section.</item>
/// <item>Melody only on the G major pentatonic scale (G A B D E): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>The bass plays root and fifth like a hammer, once and once again; the contrast
/// section drops the drum to give the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the G major pentatonic scale (D=2, E=4, G=7, A=9, B=11).</summary>
    public static readonly int[] MelodyScale = { 2, 4, 7, 9, 11 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) G = (43, new[] { 55, 59, 62, 67 });
    private static readonly (int Bass, int[] Arp) Em = (40, new[] { 52, 55, 59, 64 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 48, 52, 55, 60 });
    private static readonly (int Bass, int[] Arp) D = (38, new[] { 50, 54, 57, 62 });
    private static readonly (int Bass, int[] Arp) Am = (45, new[] { 57, 60, 64, 69 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            G, Em, C, D, // A
            G, Em, C, G, // A'
            Am, C, G, D, // B: contrast, no kick drum
            G, Em, C, G, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        // Low phrases (one rival) and high answers (the other) alternate bar by bar.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (55, 1f), (59, 0.5f), (62, 0.5f), (59, 1f), (0, 1f) },
            new[] { (71, 0.5f), (69, 0.5f), (67, 1f), (71, 1f), (0, 1f) },
            new[] { (57, 1f), (59, 0.5f), (64, 0.5f), (62, 1f), (0, 1f) },
            new[] { (74, 0.5f), (71, 0.5f), (69, 2f), (0, 1f) },

            new[] { (55, 1f), (59, 0.5f), (62, 0.5f), (59, 1f), (0, 1f) },
            new[] { (71, 0.5f), (74, 0.5f), (76, 1f), (74, 1f), (0, 1f) },
            new[] { (64, 0.5f), (67, 0.5f), (69, 1f), (67, 1f), (64, 1f) },
            new[] { (67, 3f), (0, 1f) },

            new[] { (0, 1f), (69, 1f), (71, 1f), (76, 1f) },
            new[] { (74, 2f), (67, 1f), (69, 1f) },
            new[] { (71, 2f), (62, 1f), (67, 1f) },
            new[] { (69, 3f), (0, 1f) },

            new[] { (55, 1f), (59, 0.5f), (62, 0.5f), (59, 1f), (0, 1f) },
            new[] { (76, 0.5f), (79, 0.5f), (76, 1f), (74, 1f), (0, 1f) },
            new[] { (71, 0.5f), (69, 0.5f), (67, 1f), (64, 1f), (62, 1f) },
            new[] { (67, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2f, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(96f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>Two hammer strokes on the root, then two on the fifth.</summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        notes.Add(new Note(Instrument.Bass, root, barStart, 0.7f));
        notes.Add(new Note(Instrument.Bass, root, barStart + 1f, 0.35f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 2f, 0.7f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 3f, 0.35f));
    }

    /// <summary>Broken chords that climb and come back, like steps.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 1, 2, 3, 2, 1, 2, 1 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.45f));
        }
    }
}
