The game separates pure rules (`Core/`, no MonoGame) from presentation and infrastructure by folder inside one project. Dependencies only point into Core. Career, quick duel, human and computer rivals share the same `Duel` class; only `DuelRules` and the `IDuelController` implementations change. This makes duels testable without a window and simulatable by the hundreds.

Folders: `Core/` (Duel, Board, FallingPiece, DuelRules, DuelMatch), `Core/Pieces` (shapes, sets, bag), `Core/Controllers` (controller interface, DuelBot, StackEvaluator, BotProfile), `Core/Career` (OpponentCatalog, StarRating, CareerProgress), `Core/Simulation` (BalanceSimulator), `Core/Events` (EventBus and event records), `Scenes/` (one class per screen, DuelHud, DuelEffects, Banter, SceneManager), `UI/` (Menu), `Rendering/` (Renderer, BlockArt, PortraitArt, BoardLayout, Themes, FrameCapture), `Input/` (InputState and human controllers), `Audio/`, `Localization/`, `Settings/` (GameSettings, QuickDuelSettings, JsonFileStore). `SharedStackDuelGame.LoadContent` is the composition root.

Coordinates: Core counts board squares, (0,0) top-left, negative rows above the top. `Rendering/BoardLayout.cs` is the only converter to the 1280x720 virtual screen: 30-pixel squares, every board centered on the same floor.

Input path: `InputState` snapshot, controller of the current turn, `DuelCommand`, `Duel.Update`, events (`PieceMoved`, `PieceLanded`, `LinesCleared`...), reactions in `DuelScene` (sound, particles, banter). The bot enters at the controller step and has no other access; `IDuelView` is read-only.

Patterns: state machine (`DuelPhase`, `SceneManager` with deferred switch), event bus, strategy (`IDuelController`), command (`DuelCommand`), immutable values (`FallingPiece`, `DuelRules`, `BotProfile`), data-driven catalogs (`PieceCatalog`, `OpponentCatalog`), seeded randomness (same seed, same pieces and rubble).

Build rules: warnings as errors, no implicit usings, nullable enabled, mandatory XML documentation on public members (CS1591).
