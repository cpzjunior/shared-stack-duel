Eight rivals are data in `Core/Career/OpponentCatalog.cs`, each with one new idea: Pip (10x11 board, 2-3 block pieces, slow), Marla (12x14, 3-4 blocks), Dusty (4 rubble rows), Vera (9 columns, no landing guide), Bruno (0.5 s start, 13% faster per round), Nyx (5 rubble rows, no preview), Otto (adds three 5-block shapes), Keystone (floor rises every 3 rounds, high `Malice`). Beating a rival opens the next. The rising floor never ends a duel: it does nothing when the top row is taken.

Stars: win; win with at least `LinesForStar` rows; win by round `RoundsForStar`. They accumulate over several duels in `CareerProgress` (saved in `career.json`); a defeat gives none.

Balance, 300 duels per cell, alternating starters; share won by a bot standing for the human (weak, medium, strong), then average rounds and time with the medium player:

| Rival | Weak | Medium | Strong | Rounds | Time |
|---|---|---|---|---|---|
| Pip | 86% | 96% | 98% | 23 | 2:01 |
| Marla | 62% | 91% | 99% | 18 | 1:24 |
| Dusty | 60% | 84% | 98% | 18 | 1:11 |
| Vera | 45% | 59% | 90% | 18 | 0:52 |
| Bruno | 48% | 47% | 74% | 15 | 0:43 |
| Nyx | 40% | 50% | 57% | 24 | 1:08 |
| Otto | 19% | 29% | 60% | 18 | 0:43 |
| Keystone | 7% | 27% | 50% | 15 | 0:35 |

Findings: the curve falls from almost nine wins in ten to almost none for a weak player; strong bots win about half against the champion; the starter won 44% to 53%, so starting gives no advantage; every simulated duel ended. Nyx separates player levels the least, because hidden pieces prevent planning against the rival.

On a shared stack careless play hurts both rivals, so skill only showed in the last turns, which needed four free rows above the top to be playable (see chapter 2). Sensitivity with Marla against the medium player (base 91%): no errors 69%, double errors 95%, half reaction and step time 77%, 50% more time 95%. Duels were shortened by doubling the speed gain per round and lowering boards from 18 to 14 rows; the gain alone turned the end into luck (Marla against the weak player, 200 duels each: 4% and 18 rows 2:43 and 70% wins; 8% and 18 rows 1:59 and 45%; 8% and 14 rows 1:37 and 58%). Simulations show the shape of the curve, not fun; a human playtest is still needed.

Debug builds: F9 wins and F10 loses through the normal `DuelEnded` event, so stars and unlocks apply.
