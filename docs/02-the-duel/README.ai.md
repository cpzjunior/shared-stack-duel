The rules live in `Core/Duel.cs` and `Core/Board.cs`. `Duel.Update(dt, command)` receives the frame time (capped at 0.05 s) and the command of the rival whose turn it is; the other controller is not asked.

Phases: Countdown 3 s, Handoff 0.35 s (new piece visible, commands ignored, so a hurried second "drop" does not throw the next piece), Falling, Clearing 0.35 s when rows were completed, Over.

Gravity accumulates time and moves one row per `SecondsPerRow(round)` in a loop, checking collisions for each row. `SecondsPerRow = max(MinSecondsPerRow, StartSecondsPerRow * SpeedUpPerRound^(round-1))`. Defaults 0.7 s and 0.9: round 1 0.70 s (x1.0), round 5 0.46 s (x1.5), round 10 0.27 s (x2.6), round 20 0.09 s (x7.4). A round is one piece per rival.

Pieces spawn four rows above the board (`FallingPiece.SpawnRows`). With spawning at the edge, a weak bot won 55% against the easiest rival and 32% against the champion, because a central tower at the top left no time to react; with four free rows it won 88% and 5% (200 duels each, profiles of that moment). Defeat is one rule: a piece that lands with any block above the top loses, even if it completes a row.

Turning tries nudges in order: in place, 1 left, 1 right, 2 left, 2 right, 1 up. Orientations are computed: (x, y) goes to (height-1-y, x). `FallingPiece` is immutable, so candidates need no undo.

Landing time starts at 0.5 s, shrinks at half the pace of the fall down to 0.16 s, and restarts when the piece moves or turns, at most 6 times. `Duel.MoveInterval` (0.045 s per column) applies to every controller; the 0.17 s auto-repeat delay belongs to keyboard and gamepad controllers.

`PieceBag` deals each shape of the set once per shuffle; both rivals draw from the same bag.

`DuelBot`: grades every straight drop with `StackEvaluator` (sum of heights, holes, roughness, squared peak, squared height of the middle columns; all negative) plus 1.5 per cleared row; for its best 8 placements subtracts `Malice` times the best grade the rival could reach with the next visible piece; acts after `ReactionSeconds`, one move or turn per `StepSeconds`. `CanReach` rejects placements that gravity would block on the way. Human errors: `Sloppiness` (noise on grades, never on losing placements) and `SlipChance` (one column off, grows with the square root of the speed).
