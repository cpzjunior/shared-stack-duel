| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. The duel

How a turn works, from the clock to the computer player. The rules live in `Core/Duel.cs` and
`Core/Board.cs`; read them next to this chapter.

<table>
<tr>
<td align="center"><img src="../media/images/duel.png" alt="A duel in round 6"><br><sub>A duel in round 6: blue blocks are yours, orange ones your rival's, gray is rubble</sub></td>
</tr>
</table>

## The loop

MonoGame calls `Update` 60 times per second. Each call gives the duel the time that passed
(cut to 0.05 s, so dragging the window does not make a piece jump) and one command:

```csharp
_duel.Update(dt, _controllers[(int)_duel.Turn].GetCommand(_duel, dt));
```

That line is the heart of the game: **only the controller of whoever has the turn is asked**.
Alternating turns needs no locks and no "is it my turn?" in each controller.

## The phases of a turn

```mermaid
stateDiagram-v2
    [*] --> Countdown
    Countdown --> Handoff: 3 s
    Handoff --> Falling: 0.35 s
    Falling --> Handoff: landed
    Falling --> Clearing: completed rows
    Clearing --> Handoff: 0.35 s
    Falling --> Over: landed above the top
```

The handoff shows the new piece without accepting commands. Without it, a player who presses
"drop" twice in a hurry would also throw the first piece of the next turn.

## Gravity by time, not by frame

The duel adds up time and moves one row each time there is enough:

```csharp
while (_fallTime >= secondsPerRow) { /* one row down */ }
```

It is a loop because at top speed a piece falls one row every 0.03 s, almost two rows in some
frames, and each one needs its own collision check.

The time per row shrinks every round: `start x factor^(round - 1)`, with a limit. With the
default rules (0.45 s, 0.84):

| Round | Seconds per row | Speed on screen |
|---|---|---|
| 1 | 0.45 | x1.0 |
| 5 | 0.22 | x2.0 |
| 10 | 0.09 | x4.8 |
| 15 | 0.04 | x11.5 |

A multiplication feels even: each round is 16% shorter than the one before. A subtraction would be
invisible at first and brutal at the end.

## Four free rows above the top

Pieces appear four rows **above** the board. In the first version they appeared right on the
edge, and simulations showed a strange thing: a weak bot won 55% against the easiest rival and
32% against the champion, close to a coin toss. The reason was in the last turns. When a tower in
the middle reached the top, the new piece landed on it at once and nobody, good or bad, had
time to react. Whoever had the turn lost.

With four free rows there is time to steer around the tower. The same weak bot went to 88% and
5%: skill decides again. `There_is_time_to_steer_around_a_tower_that_reaches_the_top` protects
this.

It also makes the end a single sentence: *the duel ends when a piece lands with any block above the
top*. There is no separate rule for "the new piece does not fit".

## A tower is not a weapon

The free rows were not enough. They passed faster every round, so a player who dropped everything in
the middle, where pieces come in, built a tower that slower rivals could not steer around. A medium
player won 85% to 100% of the duels against the first five rivals this way. Two changes ended it:

- **In danger, the air is slow.** While the stack is close to the top (`DangerRows`), pieces fall
  through the rows above the edge at 0.6 s each, in any round (`DangerAirSecondsPerRow`). It helps
  both rivals, and dropping is still immediate.
- **In danger, bots sit up.** They react and move in half the time (`BotProfile.DangerPace`), as a
  person does when the stack gets scary.

Why only in danger? Slow air on every turn worked too, but it made duels much longer for people who
let the pieces fall.

## Who wins

In the first version, whoever went over the top lost, whatever the score. A player far ahead could
lose everything with one piece, and points meant nothing. Now `Duel.End` does two things:

1. The **survivor** gets `SurvivorBonus`: 300 points, more than clearing two rows at once.
2. The **higher score** wins. The survivor wins a tie.

Surviving still decides most duels, but clearing rows is an investment: with more than 300 points
of advantage you can afford to fall. That also means a leader may fall *on purpose*. It is a
legitimate way to close a won duel, and the bonus is the knob: a higher one makes it rarer.

## Turning next to a wall

A bar standing next to a wall does not fit when it turns. Refusing would feel like a broken key,
so the duel tries small nudges in order: in place, one column left, one right, two left, two
right, one row up. The first that fits wins.

`FallingPiece` is immutable, so trying is free: build the turned piece, ask `Board.Fits`, keep it
or forget it.

The four orientations are computed, not typed. A quarter turn sends (x, y) to
(height - 1 - y, x). Shapes are written as text in `PieceCatalog`:

```csharp
new PieceShape(PieceKind.Peg, ".#.", "###"),
```

## Landing time

A piece that touches the stack still slides for a moment (0.5 s at the start). Moving it restarts
that time, but only six times: without a limit, a player could wiggle a piece forever and wait
for the rival to fall asleep. The landing time also shrinks, at half the pace of the fall.

## The same limits for everybody

`Duel.MoveInterval` allows one column every 0.045 s, for a key, a mouse, a gamepad or the
computer. The wait before a held key repeats (0.17 s) is not a rule, it is a comfort of keys and
sticks, so it lives in `AutoRepeat`, in the input layer.

## A bag, not dice

`PieceBag` shuffles one of each shape, deals them all and shuffles again. With dice, the same
awkward shape could come four times in a row. Both rivals draw from the same bag, which also
means nobody can blame the bag.

## The computer player

`DuelBot` plays in four steps:

1. **Imagine.** It drops the piece in every column and orientation on a copy of the board: up to
   about 45 stacks per turn.
2. **Grade.** `StackEvaluator` gives each stack a grade with five measures, all bad: total height, holes,
   roughness, highest column, and height of the middle columns, where pieces come in.
3. **Think of the rival.** For its best eight placements, it tries every shape the rival could get
   and averages the best answers. It subtracts that average, multiplied by its `Malice`. With 0 it
   only builds; with 0.7 it happily leaves you a problem.
4. **Act.** It waits its reaction time, then presses one "button" at a time.

It never cheats. Upcoming pieces are hidden from the other rival, and `IDuelView`, the only thing a
controller receives, does not even have them. Gravity pulls while it moves, too. `CanReach` makes it
follow its own trip in advance, to avoid placements it has no time for.

An opponent that never errs is no fun, so `BotProfile` has two kinds of human error:

- `Sloppiness` adds noise to the grades: it *misjudges*.
- `SlipChance` ends one column off: it *misses*. The chance grows with the square root of the
  speed, as happens to people.

Losing placements get no noise: even a careless player sees that one coming.

The bot also knows the score. Rows are worth a little in its grades, and with a lead larger than
the survivor bonus, going over the top becomes its best move. You can do the same.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)
