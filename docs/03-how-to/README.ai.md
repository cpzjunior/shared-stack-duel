Recipes for common changes.

Scene: derive from `Scene`, build a `Menu`, implement `Update` and `Draw`, open with `Services.Scenes.Switch`. Text: add a line to the table in `scripts/generate-texts.cs` (en, pt-BR, es, it, de), run `dotnet run scripts/generate-texts.cs`, use `Text.Get` or `Text.Format`; never edit the JSON files. Language: add a column and its code, register it in `LanguageCatalog`, extend the `.spritefont` regions beyond Latin-1 if needed. Option: property in `GameSettings` plus `Sanitize`, method in `GameServices`, row in `OptionsScene`, text. Quick duel options: `QuickDuelSettings.ToRules` and `QuickDuelScene`.

Shape: value in `PieceKind`, text rows in `PieceCatalog`, membership in a set; orientations, previews and the bot need nothing else. Rule: property in `DuelRules` with a neutral default, use in `Duel`, test in `DuelTests`, then give it to a rival or to the quick duel. Rival: value in `OpponentId` (order is career order), entry in `OpponentCatalog` (rules, `BotProfile`, `LinesForStar`, `RoundsForStar`), texts `opponent.{Id}.name|title|rule|intro|win|lose`, face in `PortraitArt` (`Look`, `DrawBehindHead` for hair, `DrawOnHead` for hats); the career screen fits eight rows.

Difficulty: `BalanceSimulator.Measure(opponent, BotProfile.Medium, duels: 300)` from a test or console project. Knobs: `ReactionSeconds` and `StepSeconds`, `Sloppiness` and `SlipChance`, `Malice`, board size and speed-up. `BalanceTests` guards the first and last rival, that duels end and that `MiddlePlayer` (drops everything in the middle) does not beat normal play.

Sound: value in `SoundCue`, synthesis in the `AudioService` constructor, play in a `DuelScene` handler. Music: `Audio/Music/MenuTheme.cs`, guarded by `MusicTests`. Icon: `dotnet run scripts/make-icon.cs`.

Capture: F2 saves a 1280x720 PNG to `Pictures/Shared Stack Duel/`; F3 toggles a silent H.264 60 fps MP4 in `Videos/Shared Stack Duel/` through an external ffmpeg on the PATH (Windows: `winget install Gyan.FFmpeg`, then reopen the terminal or IDE). Messages and the red dot are drawn on the window only. Stop with F3 or by closing the window; killing the process can leave a broken file. Implementation: `Rendering/FrameCapture.cs`.

Release: change `<Version>` in the csproj and `GameInfo.Version`, run `./scripts/publish.ps1` (PowerShell 7.4+, copied unchanged from the skill; tests, one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64), SHA-256), tag `v<version>` and attach the packages.
