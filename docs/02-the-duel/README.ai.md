The rules live in `Core/Duel.cs` and `Core/Board.cs`. `Duel.Update(dt, command)` receives the frame time (capped at 0.05 s) and the command of the rival whose turn it is; the other controller is not asked.

Phases: Countdown 3 s, Handoff 0.35 s (new piece visible, commands ignored, so a hurried second "drop" does not throw the next piece), Falling, Clearing 0.35 s when rows were completed, Over.

Gravity accumulates time and moves one row per `SecondsPerRow(round)` in a loop, checking collisions for each row. `SecondsPerRow = max(MinSecondsPerRow, StartSecondsPerRow * SpeedUpPerRound^(round-1))`. Defaults 0.45 s and 0.84: round 1 0.45 s (x1.0), round 5 0.22 s (x2.0), round 10 0.09 s (x4.8), round 15 0.04 s (x11.5). While the stack is in danger (4 free rows or fewer), rows above the top edge take 0.6 s each in any round (`DangerAirSecondsPerRow`) and bots halve their reaction and step times (`BotProfile.DangerPace`), so a tower in the middle can be avoided. A round is one piece per rival.

Pieces spawn four rows above the board (`FallingPiece.SpawnRows`). With spawning at the edge, a weak bot won 55% against the easiest rival and 32% against the champion, because a central tower at the top left no time to react; with four free rows it won 88% and 5% (200 duels each, profiles of that moment). The duel ends when a piece lands with any block above the top, even if it completes a row. `Duel.End` then gives the survivor `SurvivorBonus` (300 points) and the higher score wins; the survivor wins a tie. A lead larger than the bonus makes going over the top a winning move, for people and bots.

Turning tries nudges in order: in place, 1 left, 1 right, 2 left, 2 right, 1 up. Orientations are computed: (x, y) goes to (height-1-y, x). `FallingPiece` is immutable, so candidates need no undo.

Landing time starts at 0.5 s, shrinks at half the pace of the fall down to 0.16 s, and restarts when the piece moves or turns, at most 6 times. `Duel.MoveInterval` (0.045 s per column) applies to every controller; the 0.17 s auto-repeat delay belongs to keyboard and gamepad controllers.

`PieceBag` deals each shape of the set once per shuffle; both rivals draw from the same bag.

`DuelBot`: grades every straight drop with `StackEvaluator` (sum of heights, holes, roughness, squared peak, squared height of the middle columns; all negative) plus 0.02 per point earned; landing above the top is graded as a defeat, or as a victory when its lead exceeds the bonus; for its best 8 placements subtracts `Malice` times the average, over every shape of the set, of the best grade the rival could reach (upcoming pieces are hidden from it: `IDuelView` does not expose them); acts after `ReactionSeconds`, one move or turn per `StepSeconds`. `CanReach` rejects placements that gravity would block on the way. Human errors: `Sloppiness` (noise on grades, never on losing placements) and `SlipChance` (one column off, grows with the square root of the speed).
