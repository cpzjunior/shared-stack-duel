| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Career and balance

Eight rivals, each one a line of data, tuned with numbers instead of guesses.

<table>
<tr>
<td align="center"><img src="../media/images/career.png" alt="Career"><br><sub>Career</sub></td>
<td align="center"><img src="../media/images/rival.png" alt="The champion, before the duel"><br><sub>The champion, before the duel</sub></td>
</tr>
</table>

The first three rivals on video (click a picture to open it):

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261224-235429.mp4"><img src="../media/images/video-pip.png" alt="Video: a duel against Pip"></a><br><sub>▶ A duel against Pip (1:24)</sub></td>
<td align="center"><a href="../media/videos/video-20261224-235559.mp4"><img src="../media/images/video-marla.png" alt="Video: a duel against Marla"></a><br><sub>▶ A duel against Marla (1:19)</sub></td>
<td align="center"><a href="../media/videos/video-20261224-235724.mp4"><img src="../media/images/video-dusty.png" alt="Video: a duel against Dusty"></a><br><sub>▶ A duel against Dusty (1:06)</sub></td>
</tr>
</table>

## One new idea per rival

| # | Rival | What changes | What it teaches |
|---|---|---|---|
| 1 | Pip, the apprentice | 8 x 7 board, pieces of 2 and 3 blocks | The turn and the shared stack |
| 2 | Marla, the mason | 12 x 10 board, pieces of 3 and 4 blocks | The real duel |
| 3 | Dusty, the scrap collector | Two rows of rubble at the start | Digging or building over |
| 4 | Vera, the architect | Nine columns, no landing guide | Reading the board |
| 5 | Bruno, the bulldozer | Starts fast and speeds up 19% per round | Deciding quickly |
| 6 | Nyx, the night guard | Three rows of rubble, hidden pieces | Playing without a plan |
| 7 | Otto, the inventor | Three shapes of five blocks | Living with ugly stacks |
| 8 | Keystone, the champion | The floor rises every three rounds | All of it, against someone who plays against you |

In code, a rival is an entry in `OpponentCatalog`:

```csharp
new(
    OpponentId.Dusty,
    new DuelRules { StartSecondsPerRow = 0.49f, SpeedUpPerRound = 0.88f, StartingRubbleRows = 2 },
    new BotProfile(1.3f, 0.38f, 8f, 0.14f, 0.1f, FinishStyle.Hurry),
    LinesForStar: 2,
    RoundsForStar: 15),
```

The rising floor never decides a duel: it stays still when the top row is taken. Only a piece
placed by a player can end it.

## Stars

| Star | How | Why |
|---|---|---|
| Winner | Win | It opens the next rival |
| Builder | Win and clear some lines | Asks you to help the stack, which also helps your rival |
| Quick | Win by a certain round | Asks you to be mean instead |

The last two pull in opposite directions, so it may take two duels to get both. That is why stars
add up: `CareerProgress` remembers each one.

## Balance by simulation

`BalanceSimulator` plays duels between a bot that stands for the human and the rival. 300 duels
for each cell, alternating who starts. Share of duels **won by the player**:

| Rival | Weak player | Medium player | Strong player | Only the middle*** | Rounds* | Time* | Time, waiting** |
|---|---|---|---|---|---|---|---|
| Pip | 75% | 83% | 89% | 77% | 11 | 0:47 | 1:25 |
| Marla | 72% | 83% | 89% | 83% | 14 | 0:54 | 1:30 |
| Dusty | 56% | 71% | 77% | 66% | 15 | 0:53 | 1:25 |
| Vera | 39% | 63% | 69% | 57% | 14 | 0:34 | 1:01 |
| Bruno | 36% | 60% | 70% | 63% | 15 | 0:38 | 0:57 |
| Nyx | 38% | 59% | 80% | 51% | 19 | 0:44 | 1:12 |
| Otto | 29% | 47% | 52% | 50% | 14 | 0:29 | 0:56 |
| Keystone | 23% | 42% | 52% | 43% | 12 | 0:22 | 0:46 |

\* Average with the medium player, who drops every piece.
\** Average with a weak player who never drops pieces (`BotProfile.Patient`).
\*** The medium player, dropping everything in the middle (`MiddlePlayer`).

How to read it:

- A weak player wins 75% of the duels against Pip and 23% against Keystone.
- A strong player wins 52% against the champion: she is hard, not unfair.
- **Who starts does not matter:** the starter won between 43% and 53% of the duels, close to a
  coin toss. The start alternates in long matches anyway, so it also *feels* fair.
- **Every duel ended.** Falling and landing times shrink until nobody can keep up.
- Some winners went over the top themselves, with a lead larger than the bonus: 5% to
  32% of the medium player's duels, depending on the rival.

Bots are not people. The table shows the *shape* of the curve and finds disasters; whether a
rival is fun needs a playtest.

### What the numbers taught

**On a shared stack, building well is not enough.** In the first simulations every match was near
50%, whatever the skill. A careless rival ruins the stack for both, and the careful one inherits
the mess. Skill only showed in the last turns, and there pieces had no time to move. Raising the
starting point four rows above the top fixed it
([chapter 2](../02-the-duel/README.md#four-free-rows-above-the-top)).

**Hands weigh more than head.** Changing one thing about Marla at a time (300 duels each):

| Change in Marla | The medium player wins |
|---|---|
| None | 83% |
| No errors at all (`Sloppiness` and `SlipChance` at 0) | 81% |
| Twice the errors | 85% |
| Half the reaction and step time | 75% |
| 50% more reaction and step time | 95% |

**Speed alone turns the end into luck.** The first version of the game took too long. Doubling the
speed gain per round was the obvious answer, and it made duels shorter, but pieces became
unplayable before the stack was high, and skill mattered less. A lower board together with the
same gain ends duels even sooner and keeps skill in charge. Marla against the weak player, 200
duels each:

| Version | Time | The weak player wins |
|---|---|---|
| First: 4% per round, 18 rows | 2:43 | 70% |
| Double gain (8%), 18 rows | 1:59 | 45% |
| Double gain (8%), 14 rows | 1:37 | 58% |

To shorten a duel, bring the end closer before making the way there faster.

**Measure the player you have, not the one you imagine.** That version still felt endless to the
first person who played it. The bots always dropped their pieces, and people often let them fall.
A bot that waits (`BotProfile.Patient`) showed the truth: the first duel took almost four minutes,
not two and a half. The answer was a faster *start*, because the first rounds are the longest ones,
and even lower boards. `BalanceTests` now measures the first duel with the patient bot.

**A trick that always wins is a bug in the rules.** A player found that dropping every piece in the
middle beat the bots every time. The simulator had never tried it, because its bots play *well*, not
*cleverly*. `MiddlePlayer` copies the trick, and it confirmed the report: the medium player went from
55% to 85% against Vera and from 48% to 86% against Bruno. The fix is in
[chapter 2](../02-the-duel/README.md#a-tower-is-not-a-weapon). Now the trick is worth about
as much as playing, or less: at most 3 points more, within the noise of 300 duels.
`BalanceTests` fails if it ever pays off again.

## Debug mode

In Debug builds, **F9** wins and **F10** loses at once, through the normal events, so stars and
unlocks work as usual. Release builds do not have these keys.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
