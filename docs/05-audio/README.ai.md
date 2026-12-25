The game ships no audio files: every sound is synthesized at startup and wrapped in a MonoGame `SoundEffect`; without an audio device the services stay silent.

`ToneGenerator.Generate(start Hz, end Hz, seconds, waveform, amplitude)` writes 16-bit mono PCM at 44100 Hz: square or triangle oscillator, linear pitch slide, 4 ms attack, linear fade-out. Example: Drop is 210 to 60 Hz over 160 ms, 7056 samples.

Cues (`SoundCue`): Move (300 Hz, 25 ms), Turn (420→560 Hz), Land (170→110 Hz), Drop (210→60 Hz), Clear (440→880 Hz, higher pitch for more rows), Rumble (square 70→95 Hz, floor rises), Danger (620→470 Hz, once when the stack nears the top), Countdown (440 Hz), Go (880 Hz), Win (long rise), Lose (long fall), Star (rises per star) and three menu cues. Player one's sounds are panned slightly left, player two's slightly right.

Music: `MenuTheme` is an original 16-bar loop at 96 BPM in G major (G - Em - C - D, G - Em - C - G, a drumless Am - C - G - D section, and a final A section). In the main sections low phrases and high answers alternate bar by bar, like the two rivals. `SongRenderer` renders lead, arpeggio, bass and kick at 22050 Hz, applies a 2500 Hz low-pass filter and normalizes to a 0.55 peak.

Comfort rules checked by `MusicTests`: melody only on G A B D E, nothing above G5 (784 Hz), a complete 64-beat loop with every note ending inside it, 0.55 peak. `MusicService` fades the theme in on menus and in the pause menu, fades it out during duels and resumes where it stopped.
