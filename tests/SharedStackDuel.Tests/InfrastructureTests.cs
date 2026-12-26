using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SharedStackDuel.Audio;
using SharedStackDuel.Core;
using SharedStackDuel.Core.Career;
using SharedStackDuel.Core.Events;
using SharedStackDuel.Core.Pieces;
using SharedStackDuel.Input;
using SharedStackDuel.Localization;
using SharedStackDuel.Rendering;
using SharedStackDuel.Scenes;
using SharedStackDuel.Settings;
using Xunit;

namespace SharedStackDuel.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Placeholders_match_in_every_language()
    {
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                Assert.True(Placeholders(text) == Placeholders(table[key]), $"{language.Code}: '{key}' has different placeholders.");
            }
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"rival.{kind}"), so a typo or a
        // new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string>();
        keys.AddRange(Enum.GetValues<OpponentId>().SelectMany(id => new[] { "name", "title", "rule", "intro", "win", "lose" }.Select(part => $"opponent.{id}.{part}")));
        keys.AddRange(Enum.GetValues<BanterMoment>().SelectMany(moment => Enumerable.Range(0, Banter.LinesPerMoment).Select(line => Banter.KeyOf(moment, line))));
        keys.AddRange(Enum.GetValues<RivalKind>().Select(kind => $"rival.{kind}"));
        keys.AddRange(Enum.GetValues<RivalKind>().Where(kind => kind != RivalKind.Human).Select(kind => $"level.{kind}"));
        keys.AddRange(Enum.GetValues<FallPace>().Select(pace => $"pace.{pace}"));
        keys.AddRange(Enum.GetValues<BoardSize>().Select(size => $"board.{size}"));
        keys.AddRange(Enum.GetValues<PieceSetId>().Select(set => $"pieces.{set}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(theme => $"theme.{theme}"));
        keys.AddRange(Enum.GetValues<ControlScheme>().Select(ControlSchemes.NameKey));
        keys.AddRange(Enum.GetValues<ControlScheme>().SelectMany(scheme => Enum.GetValues<KeySet>().Select(set => ControlSchemes.HelpKey(scheme, set))));
        keys.AddRange(new[] { "rival", "pace", "board", "pieces", "bestOf", "guide", "floor", "start", "back" }.Select(row => $"quick.{row}.help"));
        keys.AddRange(new[] { "capture.screenshotSaved", "capture.recordingStarted", "capture.videoSaved", "capture.ffmpegMissing", "capture.failed" });

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Append(GameInfo.Title);

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick duel", localizer.Get("menu.quickDuel"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Duelo rápido", localizer.Get("menu.quickDuel"));
        Assert.Equal("Linhas 3/8", localizer.Format("hud.goal.builder", 3, 8));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }

    [Fact]
    public void Long_texts_fit_their_boxes_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            foreach (var id in Enum.GetValues<OpponentId>())
            {
                var rule = text.Get($"opponent.{id}.rule");
                var intro = $"\"{text.Get($"opponent.{id}.intro")}\"";

                var name = $"{(int)id + 1}. {text.Get($"opponent.{id}.name")}";
                var room = CareerScene.TouchRowWidth - 2f * 24f - 12f - text.Get("career.locked").Length * UiCharacterWidth * CareerScene.TouchRowTextScale;
                Assert.True(name.Length * UiCharacterWidth * CareerScene.TouchRowTextScale <= room, $"{language.Code}: the narrow row of {id} is too long.");

                // Career panel: from 342 to the record line at 550.
                AssertHeight(rule, CareerScene.PanelTextWidth, 0.64f, 208f, $"{language.Code} {id} career panel");

                // Rival screen: from 165 to the goals at 418, with an 18 pixel gap between both texts.
                var height = Height(intro, OpponentScene.TextWidth, 0.72f) + 18f + Height(rule, OpponentScene.TextWidth, 0.7f);
                Assert.True(height <= 250f, $"{language.Code} {id}: the rival screen is too full.");

                // Result screen: last words above the stars.
                AssertHeight($"\"{text.Get($"opponent.{id}.win")}\"", 820f, 0.68f, 72f, $"{language.Code} {id} win");
                AssertHeight($"\"{text.Get($"opponent.{id}.lose")}\"", 820f, 0.68f, 72f, $"{language.Code} {id} lose");
            }

            foreach (var moment in Enum.GetValues<BanterMoment>())
            {
                for (var line = 0; line < Banter.LinesPerMoment; line++)
                {
                    AssertHeight(text.Get(Banter.KeyOf(moment, line)), DuelHud.TextWidth, 0.6f, 95f, $"{language.Code} {moment} {line}");
                }
            }
        }
    }

    [Fact]
    public void Menu_labels_do_not_touch_their_values_in_any_language()
    {
        // Rows leave 24 pixels at each side, plus a gap; values gain "<  " and "  >". With touch, menus are narrower and options smaller.
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            var rows = new List<(string Label, string Value, float Room, float Scale)>();
            rows.AddRange(Enum.GetValues<RivalKind>().Select(value => (text.Get("quick.rival"), text.Get($"rival.{value}"), 860f, 0.88f)));
            rows.AddRange(Enum.GetValues<BoardSize>().Select(value => (text.Get("quick.board"), text.Get($"board.{value}"), 860f, 0.88f)));
            rows.AddRange(Enum.GetValues<ThemeId>().Select(value => (text.Get("options.theme"), text.Get($"theme.{value}"), 860f, 0.77f)));
            rows.Add((text.Get("options.controlTwo"), text.Format("control.disconnected", text.Get("control.gamepad")), 860f, 0.77f));
            foreach (var (label, value, room, scale) in rows)
            {
                Assert.True((label.Length + value.Length + 6) * UiCharacterWidth * scale <= room - 72f, $"{language.Code}: '{label}' + '{value}' is too long.");
            }
        }
    }

    /// <summary>Width of every character of the UI font at scale 1: Anonymous Pro is monospaced.</summary>
    private const float UiCharacterWidth = 20f;

    /// <summary>Height of a line of the UI font at scale 1.</summary>
    private const float UiLineSpacing = 37f;

    private static int Lines(string text, float width, float scale) =>
        Renderer.WrapLines(text, width, line => line.Length * UiCharacterWidth * scale).Count;

    private static float Height(string text, float width, float scale) => Lines(text, width, scale) * UiLineSpacing * scale;

    private static void AssertHeight(string text, float width, float scale, float room, string where) =>
        Assert.True(Height(text, width, scale) <= room, $"{where}: the text is too long.");

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(value => value));
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "stack-duel-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
        Assert.Equal(ControlScheme.Keyboard, settings.Control);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Control = ControlScheme.Gamepad,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.ControlTwo = ControlScheme.Mouse;
        original.QuickDuel.Rival = RivalKind.Human;
        original.QuickDuel.BestOf = 5;
        original.QuickDuel.Pieces = PieceSetId.Wild;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ControlScheme.Gamepad, loaded.Control);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(ControlScheme.Mouse, loaded.ControlTwo);
        Assert.Equal(RivalKind.Human, loaded.QuickDuel.Rival);
        Assert.Equal(5, loaded.QuickDuel.BestOf);
        Assert.Equal(PieceSetId.Wild, loaded.QuickDuel.Pieces);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickDuel": { "BestOf": 4 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(1, settings.QuickDuel.BestOf);
    }

    [Fact]
    public void Career_round_trips()
    {
        var store = new JsonFileStore<CareerProgress>(Storage(), "career.json", career => career.Sanitize());
        var career = new CareerProgress();
        career.Record(OpponentId.Pip, new DuelResult(Side.One, Side.One, 0, 10, 60f, new PlayerStats(10, 9, 1500), new PlayerStats()));
        store.Save(career);

        var loaded = store.Load();

        Assert.Equal(3, loaded.RecordOf(OpponentId.Pip).Stars);
        Assert.True(loaded.IsUnlocked(OpponentId.Marla));
        Assert.Equal(1500, loaded.RecordOf(OpponentId.Pip).BestScore);
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "shared-stack-duel-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Fact]
    public void Samples_stay_within_the_requested_amplitude()
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, Waveform.Triangle, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }
}
