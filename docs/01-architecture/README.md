| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

This chapter explains **how the code is organized and why**. The goal is a structure simple
enough to follow from `Program.cs` down to the last rule, without a framework to learn first.

## The one rule: Core does not know MonoGame

```mermaid
flowchart TD
    Program --> SharedStackDuelGame
    SharedStackDuelGame -->|creates| Services[GameServices]
    SharedStackDuelGame --> Scenes
    Scenes --> UI
    Scenes --> Rendering
    Scenes --> Input
    Scenes --> Audio
    Scenes --> Localization
    Scenes --> Settings
    Scenes --> Core
    Input --> Core
    Rendering --> Core
    Settings --> Core
    subgraph Core [Core: pure C#, no MonoGame]
        Duel
        Board
        FallingPiece
        DuelBot
        OpponentCatalog
        EventBus
    end
```

Everything in `Core/` is plain C#. The arrows only point **into** Core, never out of it.

- **Testable.** `DuelTests` plays whole duels in milliseconds, without a window.
- **Reusable.** Career, quick duel, two people or the computer: all use the same `Duel` class.
  Only `DuelRules` and the controllers change.
- **Simulatable.** Bots play hundreds of duels per rival in seconds. That is how the career was
  tuned (see [chapter 4](../04-career-and-balance/README.md#balance-by-simulation)).

## Folder by folder

| Folder | What lives there | Business-app equivalent |
|---|---|---|
| `Core/` | `Duel`, `Board`, `FallingPiece`, `DuelRules`, `DuelMatch` | Domain |
| `Core/Pieces/` | The shapes, the sets and the shuffled bag | Domain |
| `Core/Controllers/` | The controller interface and the computer player | Domain services |
| `Core/Career/` | The rivals, the stars and the saved progress | Domain (another aggregate) |
| `Core/Simulation/` | The balance simulator | Test tooling that ships with the domain |
| `Core/Events/` | The event bus and the duel events | Domain events |
| `Scenes/` | One class per screen, the HUD, effects, the scene state machine | Application / controllers |
| `UI/` | The `Menu` widget used by every screen | UI components |
| `Rendering/` | Primitives, block and portrait art, themes, frame capture | Infrastructure (output) |
| `Input/` | Keyboard, mouse and gamepad, and the controllers that read them | Infrastructure (input) |
| `Platform/` | What changes between desktop, browser and Android | MonoGame |
| `Audio/`, `Audio/Music/` | Effects and music synthesized in code | Infrastructure |
| `Localization/` | Translations loaded from `Content/Lang/*.json` | Infrastructure |
| `Settings/` | Preferences, quick duel choices, `JsonFileStore<T>` | Infrastructure (persistence) |
| `SharedStackDuelGame.cs` | Creates and wires everything | Composition root |

There is a single game project: layers are separated by folder and namespace, not by assembly.
That is enough for a game this size.

## Squares and pixels

Core counts in **squares**: (0, 0) is the top-left square of the board, and rows above the top
have a negative number. The screen is a fixed virtual area of 1280 x 720, scaled to the window.
`Rendering/BoardLayout.cs` is the only place that converts between both, for drawing and for the
mouse. A square is 30 pixels and every board stands on the same floor, so a board of another
size needs no other change.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, which controls exist.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/SharedStackDuel` | `DesktopPlatform` | Files | — |
| `src/SharedStackDuel.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/SharedStackDuel.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch enters at the same place as the other devices. `PieceTouch` turns fingers into a `DuelCommand` and
knows nothing about boards: it only hears the column of the piece and the last column where it fits. The
limits of `Duel` hold for a finger too, so a fast drag is not faster than a held key.

## The path of a key press

1. `InputState` takes a snapshot of the devices once per frame.
2. The controller of whoever has the turn turns it into a `DuelCommand`: "one column left".
3. `Duel.Update` checks the rules, moves the piece and publishes `PieceMoved`.
4. `DuelScene` hears the event and plays a tick. The duel does not know that sounds exist.

The computer follows the same path from step 2 on. It has no secret door.

## What is different from a business application

| Business application | This game | Why |
|---|---|---|
| Requests come and go | A **loop** runs 60 times per second | The piece falls even when nobody presses a key |
| Async I/O everywhere | Everything is **synchronous** inside a frame | A frame must finish in about 16 ms |
| Repositories, ORMs | One JSON file per object (`JsonFileStore<T>`) | Tiny, local data |
| Services call each other | The duel **publishes events**; others react | Adding a sound never touches the rules |
| Dependency injection container | A hand-written **composition root** | Few services; explicit wiring is easier to follow |
| Random IDs and timestamps | **Seeded randomness** | The same seed deals the same pieces, in tests too |

## Patterns, and where to find them

| Pattern | Where | In one sentence |
|---|---|---|
| State machine | `DuelPhase`, `Scenes/SceneManager.cs` | One state at a time; transitions are explicit |
| Observer / event bus | `Core/Events/` | Publishers don't know their listeners |
| Strategy | `IDuelController`: keyboard, mouse, gamepad, touch, bot | Same interface, interchangeable players |
| Command | `DuelCommand` | Controllers say what they want; the rules decide |
| Immutable values | `FallingPiece`, `DuelRules`, `BotProfile` | "Try it and keep the old one" needs no undo |
| Data-driven design | `PieceCatalog`, `OpponentCatalog` | New variants are new data, not new code paths |
| Read-only view | `IDuelView` | A controller can look but change nothing, and hidden pieces are not even there |

## Quality rules enforced by the build

They live in `Directory.Build.props` and `SharedStackDuel.csproj`: warnings are errors, no
implicit usings, nullable reference types, and a public member without `/// <summary>` breaks
the build (`CS1591`).

Next: [2. The duel](../02-the-duel/README.md)
