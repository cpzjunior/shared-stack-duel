Eight rivals are data in `Core/Career/OpponentCatalog.cs`, each with one new idea: Pip (8x7 board, 2-3 block pieces), Marla (12x10, 3-4 blocks), Dusty (2 rubble rows), Vera (9 columns, no landing guide), Bruno (0.33 s start, 19% faster per round), Nyx (3 rubble rows, no preview), Otto (adds three 5-block shapes), Keystone (floor rises every 3 rounds, high `Malice`). Beating a rival opens the next. The rising floor never ends a duel: it does nothing when the top row is taken.

Stars: win; win with at least `LinesForStar` rows; win by round `RoundsForStar`. They accumulate over several duels in `CareerProgress` (saved in `career.json`); a defeat gives none.

Balance, 300 duels per cell, alternating starters; share won by a bot standing for the human (weak, medium, strong), then average rounds and time with the medium player:

| Rival | Weak | Medium | Strong | Medium, only the middle | Rounds | Time | Time, patient weak player |
|---|---|---|---|---|---|---|---|
| Pip | 75% | 83% | 89% | 77% | 11 | 0:47 | 1:25 |
| Marla | 72% | 83% | 89% | 83% | 14 | 0:54 | 1:30 |
| Dusty | 56% | 71% | 77% | 66% | 15 | 0:53 | 1:25 |
| Vera | 39% | 63% | 69% | 57% | 14 | 0:34 | 1:01 |
| Bruno | 36% | 60% | 70% | 63% | 15 | 0:38 | 0:57 |
| Nyx | 38% | 59% | 80% | 51% | 19 | 0:44 | 1:12 |
| Otto | 29% | 47% | 52% | 50% | 14 | 0:29 | 0:56 |
| Keystone | 23% | 42% | 52% | 43% | 12 | 0:22 | 0:46 |

Findings: a weak player wins 75% against the first rival and 23% against the champion; a strong one wins 52% against the champion; the starter won 43% to 53%; every simulated duel ended. The medium player won 5% to 32% of its duels by going over the top with a lead larger than the 300-point bonus.

Dominant strategy found by a player: dropping every piece in the middle, where pieces spawn, built a tower that slow bots could not steer around (medium player 55% to 85% against Vera, 48% to 86% against Bruno; 300 duels without the trick, 150 with it). `Core/Simulation/MiddlePlayer.cs` reproduces it, `DangerAirSecondsPerRow` and `BotProfile.DangerPace` fix it, and `BalanceTests` guards it.

On a shared stack careless play hurts both rivals, so skill only showed in the last turns, which needed four free rows above the top to be playable (see chapter 2). Sensitivity with Marla against the medium player (base 83%): no errors 81%, double errors 85%, half reaction and step time 75%, 50% more time 95%.

Length history: doubling only the speed gain shortened duels but turned the end into luck; lowering the board as well kept skill in charge. Bots that always drop pieces still underestimated human duels, so `BotProfile.Patient` (never drops) is used to measure length: the first duel took almost 4 minutes with it before the start speed was raised and the boards lowered again. Simulations show the shape of the curve, not fun; a human playtest is still needed.

Videos of the first three rivals, in `docs/media/videos/`: `video-20261224-235429.mp4` (Pip, 1:24), `video-20261224-235559.mp4` (Marla, 1:19), `video-20261224-235724.mp4` (Dusty, 1:06).

Debug builds: F9 wins and F10 loses through the normal `DuelEnded` event, so stars and unlocks apply.
