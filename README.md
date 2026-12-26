| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Shared Stack Duel: One Board, Two Rivals

Two rivals, one board. You place a piece, your rival places the next one, and everything falls
a little faster every round. The duel ends when a piece
lands above the top: the survivor gets 300 points, and the higher score wins. A turn-based falling
block duel built with MonoGame (C#/.NET), against another person or the computer.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **One shared stack:** you live in the mess your rival leaves, and your rival in yours. The
  only weapon is where you put your piece.
- **Faster every round:** a round is one piece for each rival.
- **Your upcoming pieces are yours:** nobody sees what the other rival will get, the computer
  included.
- **Two players on one keyboard:** straight from the main menu.
- **Career with eight rivals:** each one plays differently and changes a rule: rubble, a narrow
  board, no landing guide, hidden pieces, shapes of five blocks, a rising floor.
- **Three stars per rival:** win, clear lines, win early.
- **Quick duel:** against a person on the same computer or three computer levels, with your own
  speed, board, pieces, match length (one duel, best of 3 or 5) and rising floor.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); master, music and
  effects volumes; keyboard, mouse or gamepad for each player; fullscreen; 4 color themes; a
  switch for motion effects.
- **Blocks have marks, not only colors**, so the game does not depend on telling two colors apart.
- **No asset files besides the fonts:** art is primitive shapes, and effects and menu music are
  synthesized in code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/career.png" alt="Career"><br><sub>Career</sub></td>
<td align="center"><img src="docs/media/images/rival.png" alt="The champion, before the duel"><br><sub>The champion, before the duel</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/duel.png" alt="A duel in round 6"><br><sub>A duel in round 6</sub></td>
<td align="center"><img src="docs/media/images/quick-duel.png" alt="Quick duel"><br><sub>Quick duel</sub></td>
<td align="center"><img src="docs/media/images/two-players.png" alt="Two people on one keyboard"><br><sub>Two people on one keyboard</sub></td>
</tr>
</table>

## Videos

Click a picture to open the video. They have no sound.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-235429.mp4"><img src="docs/media/images/video-pip.png" alt="Video: a duel against Pip"></a><br><sub>▶ A duel against Pip (1:24)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-235559.mp4"><img src="docs/media/images/video-marla.png" alt="Video: a duel against Marla"></a><br><sub>▶ A duel against Marla (1:19)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-235724.mp4"><img src="docs/media/images/video-dusty.png" alt="Video: a duel against Dusty"></a><br><sub>▶ A duel against Dusty (1:06)</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/SharedStackDuel` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/SharedStackDuel.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/SharedStackDuel.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/SharedStackDuel
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds
the fonts.

## How to play

| | Keyboard, player 1 | Keyboard, player 2 | Mouse | Gamepad | Touch |
|---|---|---|---|---|---|
| Move | A, D | Left, Right | Move the mouse | D-pad or left stick | Drag anywhere |
| Turn | W (Q: other way) | Up (right Ctrl: other way) | Right button or wheel | A (B: other way) | Tap (left half of the screen: other way) |
| Fall faster | S | Down | Hold the middle button | Down | Pull down and hold |
| Drop and end the turn | Space | Enter | Left button | X or D-pad up | Quick flick down |

When only one person uses the keyboard, both halves work. Turns alternate, so two people can
also share one mouse, one gamepad or one phone. Between two people, who share the screen, upcoming pieces only
appear while their owner has the turn.

| | Key |
|---|---|
| Pause | Esc, P or Start; button above the board on touch screens |
| Menus | Arrows, Enter, Esc; mouse; D-pad, A, B |
| Fullscreen | F11 or Alt+Enter |
| Screenshot | F2 |
| Record video (needs ffmpeg) | F3 |

Complete a row to remove it: rows give points and room. When a piece lands above the dashed line
the duel ends, the other rival gets **300 points**, and the higher score wins (the survivor wins a
tie). A big lead can pay for going over the top; a small one cannot. Remember who moves next
before you clean up.

In Debug builds, **F9** wins and **F10** loses at once, handy for exploring the career. To start
over, use **Reset career progress** on the career screen.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, patterns |
| [2. The duel](docs/02-the-duel/README.md) | Game loop, turns, gravity, turning next to walls, landing time, the computer player |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, a text, a language, an option, a shape, a rival, a sound; capture; publish |
| [4. Career and balance](docs/04-career-and-balance/README.md) | Stages as data, stars, and tuning by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference types
and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Shared Stack Duel: One Board, Two Rivals](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/shared-stack-duel-one-board-two-rivals),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro (Mark
Simonson), both under the SIL Open Font License (see `src/SharedStackDuel/Content/Fonts`).
Music and sound effects: original, generated by the game's code.
