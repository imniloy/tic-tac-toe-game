# Tic-Tac-Toe Game (C#)

A neon-styled Tic-Tac-Toe desktop game in C# and Windows Forms (.NET Framework 4.7.2),
made as an Algorithms and Data Structures assignment.

## Features

- **Play with AI** (Easy / Medium / Hard) or **two players** with names
- **Board size** 3x3, 4x4 or 5x5. You need a full row, column or diagonal to win: 3 in a row on 3x3, 4 on 4x4 and 5 on 5x5. The winning lines are generated in code.
- **AI** uses minimax with **alpha-beta pruning**. Hard is unbeatable on 3x3. On 4x4 and 5x5 it uses a depth limit and a scoring function, so it answers in under 1 second.
- **Undo / Redo**, built on two `Stack<int>`
- **Match replay**: the round's moves go from a `List` into a `Queue` and play back at 0.7 s per move
- **Match length**: single rounds, Best of 3 or Best of 5 (draws do not count)
- **Turn timer** (optional): Off, 10 s, 20 s or Custom (3–300 s)
- **Leaderboard**: hand-written **merge sort** (by wins or by name) and **binary search** by name
- **Sounds** generated in code, with a mute button. **Three color themes**. Both choices are saved in `settings.json`.
- Hint, winner banner with confetti, resizable window and full screen (F11)

## Keyboard (game screen)

| Key | Action |
| --- | --- |
| 1-9 / Numpad | Place a mark (3x3 only) |
| H | Hint |
| U or Ctrl+Z | Undo |
| R or Ctrl+Y | Redo |
| P | Replay (after a round) |
| N | New round / new match |
| M | Sound on/off |
| T | Next theme |
| Esc | Main menu |
| F11 | Full screen |

## How to run

```
cd TicTacToe
dotnet run
```

You can also open `TicTacToe.sln` in Visual Studio and press F5.

## Project structure

| File | What it contains |
| --- | --- |
| `GameLogic.cs` | Board (1D array), generated winning lines, moves, undo/redo stacks, move history |
| `GameAI.cs` | Alpha-beta pruning, depth limit, scoring function, random move |
| `Leaderboard.cs` | Player results (JSON), merge sort, binary search |
| `Settings.cs` | Theme and mute saved in `settings.json` |
| `Sound.cs` | Sound effects generated as WAV data in memory |
| `Theme.cs` | The three color themes, fonts and neon drawing |
| `Controls.cs` | Custom controls: button, player card, the board (any size), result banner, confetti |
| `Form1.cs` | Game flow: rounds, moves, results, keyboard |
| `Form1.Screens.cs` | Creates the menu, setup and game screens |
| `Form1.Replay.cs` | Match replay (List to Queue) |
| `Form1.TurnTimer.cs` | Turn timer |
| `Form1.Match.cs` | Board size and match length (Best of 3 / 5) |
| `Form1.Leaderboard.cs` | Leaderboard screen: sort and search |
| `Form1.Themes.cs` | Switching themes, sound on/off, saving settings |
| `Form1.Layout.cs` | Scales the window content when it is resized |
