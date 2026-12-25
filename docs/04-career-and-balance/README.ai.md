Eight rivals are data in `Core/Career/OpponentCatalog.cs`, each with one new idea: Pip (8x9 board, 2-3 block pieces), Marla (12x12, 3-4 blocks), Dusty (3 rubble rows), Vera (9 columns, no landing guide), Bruno (0.33 s start, 16% faster per round), Nyx (4 rubble rows, no preview), Otto (adds three 5-block shapes), Keystone (floor rises every 3 rounds, high `Malice`). Beating a rival opens the next. The rising floor never ends a duel: it does nothing when the top row is taken.

Stars: win; win with at least `LinesForStar` rows; win by round `RoundsForStar`. They accumulate over several duels in `CareerProgress` (saved in `career.json`); a defeat gives none.

Balance, 300 duels per cell, alternating starters; share won by a bot standing for the human (weak, medium, strong), then average rounds and time with the medium player:

| Rival | Weak | Medium | Strong | Rounds | Time | Time, patient weak player |
|---|---|---|---|---|---|---|
| Pip | 76% | 96% | 99% | 12 | 0:52 | 1:25 |
| Marla | 65% | 88% | 99% | 12 | 0:53 | 1:26 |
| Dusty | 52% | 88% | 97% | 12 | 0:50 | 1:15 |
| Vera | 55% | 64% | 92% | 12 | 0:35 | 0:59 |
| Bruno | 52% | 49% | 75% | 11 | 0:29 | 0:41 |
| Nyx | 43% | 52% | 61% | 16 | 0:43 | 1:00 |
| Otto | 33% | 35% | 84% | 13 | 0:31 | 0:54 |
| Keystone | 15% | 23% | 60% | 11 | 0:25 | 0:44 |

Findings: a weak player wins 76% against the first rival and 15% against the champion; a strong one wins 60% against the champion; the starter won 44% to 54%; every simulated duel ended. The medium player won 21% of its duels against Pip by going over the top with a lead larger than the 300-point bonus.

On a shared stack careless play hurts both rivals, so skill only showed in the last turns, which needed four free rows above the top to be playable (see chapter 2). Sensitivity with Marla against the medium player (base 88%): no errors 88%, double errors 90%, half reaction and step time 79%, 50% more time 94%.

Length history: doubling only the speed gain shortened duels but turned the end into luck; lowering the board as well kept skill in charge. Bots that always drop pieces still underestimated human duels, so `BotProfile.Patient` (never drops) is used to measure length: the first duel took almost 4 minutes with it before the start speed was raised and the boards lowered again. Simulations show the shape of the curve, not fun; a human playtest is still needed.

Debug builds: F9 wins and F10 loses through the normal `DuelEnded` event, so stars and unlocks apply.
