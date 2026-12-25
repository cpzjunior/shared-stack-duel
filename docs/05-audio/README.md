| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio: sounds and music without audio files

The game ships no `.wav` or `.mp3` files. Every sound is **synthesized in code** when the game
starts and handed to MonoGame as a `SoundEffect`.

## How a sound is made

Sound is a list of numbers (*samples*), tens of thousands per second, describing how the speaker
moves. `ToneGenerator` writes those numbers:

1. **Oscillator:** a repeating wave. A *square* wave sounds buzzy; a *triangle* wave sounds soft.
2. **Pitch slide:** the frequency moves from a start to an end value. Rising sounds happy, falling
   sounds like a loss or a weight.
3. **Envelope:** a 4 ms rise avoids clicks; the linear fade-out gives the "blip".
4. **16-bit PCM:** each sample becomes a number between -32768 and 32767.

Worked example: `ToneGenerator.Generate(210f, 60f, 0.16f, Waveform.Triangle, 0.7f)` is 160 ms
long, so it has `44100 x 0.16 = 7056` samples, and its pitch falls almost two octaves: a brick
hitting the wall.

## The sounds of the duel

| Cue | Recipe | Feel |
|---|---|---|
| `Move` | Triangle, 300 Hz, 25 ms | A tick; it plays many times, so it is short and quiet |
| `Turn` | Triangle, 420 → 560 Hz, 50 ms | A small click upward |
| `Land` | Triangle, 170 → 110 Hz, 90 ms | A soft thud |
| `Drop` | Triangle, 210 → 60 Hz, 160 ms | A heavy thud: you meant it |
| `Clear` | Triangle, 440 → 880 Hz, 280 ms | Relief; higher for more rows at once |
| `Rumble` | Square, 70 → 95 Hz, 400 ms | The floor rises |
| `Danger` | Triangle, 620 → 470 Hz, 300 ms | The stack is near the top; plays once, not all the time |
| `Countdown`, `Go` | Triangle, 440 Hz then 880 Hz | 3, 2, 1, one octave up for the start |
| `Win`, `Lose` | Long rise, long fall | The end |
| `Star` | Short rise, higher for each star | Stars appearing one by one |

Sounds of player one come a little from the left and those of player two from the right, the same
sides as their panels (`pan` in `AudioService.Play`).

## The music

`Audio/Music/` holds a tiny synthesizer:

- `Song` and `Note` describe music as data (pitch, start, length, instrument).
- `MenuTheme` is the score: 16 bars at 96 BPM in G major, chords G - Em - C - D, and a middle
  section (Am - C - G - D) without drums.
- In the main sections a **low phrase and a high answer alternate**, bar by bar: two rivals, one
  melody.
- `SongRenderer` turns the score into samples: lead with a light vibrato, broken chords, bass and
  a soft kick drum, then a gentle low-pass filter.

### Rules that keep it pleasant for hours

| Rule | Why | Checked by |
|---|---|---|
| Melody only on G A B D E (G major pentatonic) | No dissonant notes over any chord | `MusicTests` |
| Nothing above G5 (784 Hz) | High pitches tire the ear | `MusicTests` |
| A complete 16-bar loop (64 beats) | The loop never stumbles | `MusicTests` |
| Every note ends inside the loop | No note is cut when the loop restarts | `MusicTests` |
| Peak level 0.55 | Never louder than the game | `MusicTests` |
| Triangle waves, low-pass filter, rests | Soft timbre and breaks | — |

`MusicService` loops it with fades: it plays on menus (and in the pause menu), fades out during
duels, and resumes where it stopped.

Previous: [4. Career and balance](../04-career-and-balance/README.md) · Back to the [README](../../README.md)
