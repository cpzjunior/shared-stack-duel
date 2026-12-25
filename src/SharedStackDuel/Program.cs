// Entry point. "using var" disposes the game (and its GPU/audio resources) when the window closes.
using var game = new SharedStackDuel.SharedStackDuelGame();
game.Run();
