# Tic-Tac-Toe Game (C#)

A neon-styled Tic-Tac-Toe desktop game written in C# with Windows Forms (.NET Framework 4.7.2).
It was made as a Data Structures & Algorithms course project.

## Features

- **Play with AI** at three levels: Easy (random), Medium (mixed) and Hard (Minimax, so it never loses)
- **Two players** on one computer; the players take turns starting each round
- **Winner announcement**: an animated result card, confetti and a win-streak counter
- **Sound effects**, all generated in code (no audio files): moves, victory, defeat, draw. Mute with **M**
- **Undo**, built on a `Stack<int>` of moves. Against the AI it also takes back the AI's reply
- **Hint**: shows the best move, using Minimax
- **Leaderboard**: wins, draws and losses are saved to `leaderboard.json`
- **Resizable window**: maximize or press **F11** for full screen, and the whole interface scales

## Keyboard shortcuts (game screen)

| Key | Action |
| --- | --- |
| 1-9 / Numpad | Place a mark (the numpad matches the board layout) |
| H | Hint |
| U or Ctrl+Z | Undo |
| N | New round |
| Enter / Space | Next round, after a round ends |
| M | Sound on/off |
| Esc | Main menu |
| F11 | Full screen |

## How to run

1. Open `TicTacToe.sln` in Visual Studio 2019 or newer, or Rider.
2. Build and run (F5). The NuGet package `Newtonsoft.Json` is restored automatically.

You can also build from the command line:

```
dotnet build TicTacToe\TicTacToe.csproj
TicTacToe\bin\Debug\net472\TicTacToe.exe
```

## Project structure

| File | What it contains |
| --- | --- |
| `GameLogic.cs` | Board, rules, win check, move stack (undo), Minimax AI |
| `Form1.cs` | Game flow: rounds, moves, score, sounds, keyboard |
| `Form1.Screens.cs` | Creates the menu, setup, game and leaderboard screens |
| `Form1.Layout.cs` | Scales the interface when the window is resized |
| `Controls.cs` | Custom controls: neon button, player card, animated board with the result banner and confetti |
| `Sound.cs` | Generates the sound effects as WAV data in memory |
| `Theme.cs` | Colors, fonts and neon drawing helpers |
| `Leaderboard.cs` | Saves and loads player results (JSON) |
| `Fonts/` | Audiowide and Chakra Petch fonts (SIL Open Font License, see the licence files) |
