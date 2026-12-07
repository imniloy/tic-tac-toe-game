using System;
using System.Drawing;
using System.Windows.Forms;

namespace TicTacToe
{
    // Flow of the game. The screens are created in Form1.Screens.cs
    public partial class Form1 : Form
    {
        private GameLogic game = new GameLogic();
        private Leaderboard leaderboard = new Leaderboard();
        private Timer aiTimer = new Timer();

        private bool vsAi;                               // true = AI, false = two players
        private Difficulty difficulty = Difficulty.Easy;
        private string nameX = "";
        private string nameO = "";
        private int winsX, winsO, draws;
        private char firstSymbol = GameLogic.X;          // who starts the round
        private string streakName = "";                  // who won the last rounds in a row
        private int streakCount;
        private System.Media.SoundPlayer endSound;       // played when the result banner appears
        private string resultText = "";                  // "Anna wins!" - shown again after a replay
        private ColorRole resultRole = ColorRole.Text;

        public Form1()
        {
            LoadSettings(); // theme and sound from settings.json (Form1.Themes.cs)

            Text = "Tic-Tac-Toe";
            ClientSize = new Size(900, 600);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Back;

            aiTimer.Interval = 650; // the AI "thinks" a little before it moves
            aiTimer.Tick += AiTimer_Tick;
            SetupReplay();
            SetupTurnTimer();

            leaderboard.Load();
            game.NewRound(GameLogic.X);
            CreateScreens();
            UpdateSoundButton();
            UpdateThemeButton();
            SetupResizing(); // the window can be resized / maximized (Form1.Layout.cs)
            ShowScreen(menuScreen);
        }

        // ---------- Menu and names ----------

        // Opens the screen where the players write their names
        private void OpenSetup(bool withAi)
        {
            vsAi = withAi;
            lblSetupTitle.Text = vsAi ? "PLAY WITH AI" : "TWO PLAYERS";
            lblName1.Text = vsAi ? "Your name (X)" : "Player 1 name (X)";
            lblName2.Visible = !vsAi;
            boxName2.Visible = !vsAi;
            lblDifficulty.Visible = vsAi;
            foreach (NeonButton b in difficultyButtons)
            {
                b.Visible = vsAi;
            }
            lblError.Text = "";
            ShowScreen(setupScreen);
            txtName1.Focus();
        }

        private void SelectDifficulty(Difficulty value)
        {
            difficulty = value;
            MarkChoice(difficultyButtons, (int)value);
        }

        // Checks the names and options and starts a new match
        private void StartMatch()
        {
            string first = txtName1.Text.Trim();
            string second = txtName2.Text.Trim();
            if (first == "") first = "Player 1";
            if (second == "") second = "Player 2";

            if (!vsAi && string.Equals(first, second, StringComparison.OrdinalIgnoreCase))
            {
                lblError.Text = "Please use two different names";
                return;
            }

            int seconds;
            string error;
            if (!ReadTimerChoice(out seconds, out error))
            {
                lblError.Text = error;
                Sound.Play(Sound.Error);
                return;
            }
            turnSeconds = seconds;
            game.SetBoardSize(boardSize);

            nameX = first;
            nameO = vsAi ? "AI " + difficulty : second;
            ResetScore();
            ShowScreen(gameScreen);
        }

        // ---------- Rounds ----------

        private void ResetScore()
        {
            winsX = 0;
            winsO = 0;
            draws = 0;
            streakName = "";
            streakCount = 0;
            matchOver = false;
            lastRoundDraw = false;
            firstSymbol = GameLogic.X;
            StartRound();
        }

        // With the AI the player always starts; two players take turns.
        // After a finished match, this starts a new match.
        private void NextRound()
        {
            Sound.Play(Sound.NewRound);
            if (matchOver)
            {
                ResetScore();
                return;
            }
            bool replayDraw = lastRoundDraw && WinsNeeded > 0; // a draw in a match is played again
            if (!vsAi && !replayDraw) firstSymbol = GameLogic.Other(firstSymbol);
            StartRound();
        }

        private void StartRound()
        {
            StopReplay();
            aiTimer.Stop();
            game.NewRound(firstSymbol);
            board.ResetBoard();
            ShowTurn();
        }

        private bool IsAiTurn()
        {
            return vsAi && !game.IsOver && game.Turn == GameLogic.O;
        }

        // ---------- Moves ----------

        // A player clicked a cell
        private void Board_CellClicked(int index)
        {
            if (replaying)
            {
                return; // the board only shows the replay
            }
            else if (game.IsOver)
            {
                if (board.ResultReady) NextRound(); // click the result banner to continue
            }
            else if (IsAiTurn())
            {
                ShowStatus("Wait, the AI is thinking...", ColorRole.O);
            }
            else if (game.Board[index] != GameLogic.Empty)
            {
                Sound.Play(Sound.Error);
                ShowStatus("This cell is taken!", ColorRole.Gold);
            }
            else
            {
                MakeMove(index);
            }
        }

        private void AiTimer_Tick(object sender, EventArgs e)
        {
            aiTimer.Stop();
            if (IsAiTurn()) MakeMove(game.ChooseAiMove(difficulty));
        }

        private void MakeMove(int index)
        {
            char symbol = game.Turn;
            if (!game.PlaceMark(index)) return;

            Sound.Play(symbol == GameLogic.X ? Sound.PlaceX : Sound.PlaceO);
            board.Animate();
            if (game.IsOver) EndRound();
            else ShowTurn();
        }

        // Shows whose turn it is; if it is the AI's turn, starts its timer
        private void ShowTurn()
        {
            UpdateCards();
            RestartTurnTimer(); // runs only if it is a human's turn
            if (IsAiTurn())
            {
                ShowStatus("AI is thinking...", ColorRole.O);
                aiTimer.Start();
            }
            else
            {
                string name = game.Turn == GameLogic.X ? nameX : nameO;
                ShowStatus(name + ", your turn!", Theme.SymbolRole(game.Turn));
            }
        }

        // Counts the result and saves it to the leaderboard
        private void EndRound()
        {
            StopTurnTimer();
            board.ContinueText = "Click the board or press N for the next round";
            int resultX = 0; // 1 = X won, 0 = draw, -1 = X lost
            lastRoundDraw = game.Winner == GameLogic.Empty;
            if (lastRoundDraw)
            {
                draws++;
                streakName = "";
                streakCount = 0;
                resultText = "It's a draw!";
                resultRole = ColorRole.Gold;
                endSound = Sound.Draw;
                string drawNote = WinsNeeded > 0 ? "Draws do not count - play the round again"
                                                 : "Nobody wins this round";
                board.ShowResult("IT'S A", "DRAW", drawNote, Theme.Gold, false);
            }
            else
            {
                char winner = game.Winner;
                string name = winner == GameLogic.X ? nameX : nameO;
                Color color = Theme.SymbolColor(winner);
                ColorRole role = Theme.SymbolRole(winner);
                if (winner == GameLogic.X) { winsX++; resultX = 1; }
                else { winsO++; resultX = -1; }

                // win streak
                if (name == streakName) streakCount++;
                else { streakName = name; streakCount = 1; }

                bool aiWon = vsAi && winner == GameLogic.O;
                string note = streakCount >= 2 ? streakCount + " wins in a row!"
                            : (aiWon ? "Better luck next time!" : "Well played!");

                resultText = name + " wins!";
                resultRole = role;
                endSound = aiWon ? Sound.Lose : Sound.Win;
                if (CheckMatchOver())
                {
                    // the whole match is decided
                    int high = Math.Max(winsX, winsO), low = Math.Min(winsX, winsO);
                    resultText = name + " wins the match!";
                    board.ContinueText = "Click the board or press N for a new match";
                    board.ShowResult("MATCH WINNER", name, "Won the match " + high + " - " + low, color, !aiWon);
                }
                else
                {
                    board.ShowResult(aiWon ? "THE AI WINS" : "WINNER", name, note, color, !aiWon);
                }
            }

            ShowStatus(resultText, resultRole);
            leaderboard.AddResult(nameX, resultX);
            if (!vsAi) leaderboard.AddResult(nameO, -resultX);
            UpdateCards();
        }

        // The result banner just appeared: play the fanfare (after the move sound)
        private void Board_ResultShown()
        {
            Sound.Play(endSound);
        }

        // Shows the best cell for the current player
        private void ShowHint()
        {
            if (!game.IsOver && !IsAiTurn())
            {
                Sound.Play(Sound.Hint);
                board.ShowHint(game.BestMove());
            }
        }

        // Undo and Redo are allowed only while a human is playing the round
        private bool CanUndoNow()
        {
            return !game.IsOver && !IsAiTurn() && game.CanUndo;
        }

        private bool CanRedoNow()
        {
            return !game.IsOver && !IsAiTurn() && game.CanRedo;
        }

        // Takes back the last move. Against the AI one undo takes back
        // the AI's move and the player's move, so it is the player's turn again.
        private void UndoMove()
        {
            if (!CanUndoNow()) return;

            game.Undo();
            if (vsAi && game.Turn == GameLogic.O) game.Undo();

            Sound.Play(Sound.Undo);
            board.SyncWithGame();
            ShowTurn();
        }

        // Plays again the moves that were undone (against the AI: both moves)
        private void RedoMove()
        {
            if (!CanRedoNow()) return;

            game.Redo();
            if (vsAi && game.Turn == GameLogic.O && game.CanRedo) game.Redo();

            Sound.Play(Sound.Undo);
            board.Animate();
            if (game.IsOver) EndRound();
            else ShowTurn();
        }

        // ---------- Keyboard ----------

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F11)
            {
                ToggleFullScreen();
                return true;
            }
            if (gameScreen != null && gameScreen.Visible && HandleGameKey(keyData)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool HandleGameKey(Keys key)
        {
            int cell = KeyToCell(key);
            if (cell >= 0)
            {
                if (!game.IsOver && game.Size == 3) Board_CellClicked(cell); // number keys only on 3x3
                return true;
            }
            switch (key)
            {
                case Keys.H:
                    ShowHint();
                    return true;
                case Keys.U:
                case Keys.Control | Keys.Z:
                    UndoMove();
                    return true;
                case Keys.R:
                case Keys.Control | Keys.Y:
                    RedoMove();
                    return true;
                case Keys.N:
                    NextRound();
                    return true;
                case Keys.Enter:
                case Keys.Space:
                    if (game.IsOver) NextRound();
                    return true;
                case Keys.M:
                    ToggleSound();
                    return true;
                case Keys.P:
                    ToggleReplay();
                    return true;
                case Keys.T:
                    NextTheme();
                    return true;
                case Keys.Escape:
                    BackToMenu();
                    return true;
            }
            return false;
        }

        // Keys 1-9 go in reading order (1 = top left).
        // The numpad works like the board: 7 8 9 is the top row.
        private static int KeyToCell(Keys key)
        {
            if (key >= Keys.D1 && key <= Keys.D9) return key - Keys.D1;
            if (key >= Keys.NumPad1 && key <= Keys.NumPad9)
            {
                int n = key - Keys.NumPad1;    // 0..8
                return (2 - n / 3) * 3 + n % 3;
            }
            return -1;
        }

        private void BackToMenu()
        {
            StopReplay();
            aiTimer.Stop();
            StopTurnTimer();
            ShowScreen(menuScreen);
        }

        // ---------- Updating the screen ----------

        private void UpdateCards()
        {
            cardX.PlayerName = nameX;
            cardX.Wins = winsX;
            cardX.Active = !game.IsOver && game.Turn == GameLogic.X;
            cardO.PlayerName = nameO;
            cardO.Wins = winsO;
            cardO.Active = !game.IsOver && game.Turn == GameLogic.O;
            cardX.Invalidate();
            cardO.Invalidate();

            lblDraws.Text = "Draws: " + draws;
            lblMatch.Text = MatchDescription();
            btnRound.Text = matchOver ? "New match" : "New round";
            board.CanPlay = !game.IsOver && !IsAiTurn();
            btnRound.Selected = game.IsOver && !replaying; // highlight the button when the round ends
            btnRound.Invalidate();
            btnHint.Enabled = !game.IsOver && !IsAiTurn();
            btnUndo.Enabled = CanUndoNow();
            btnRedo.Enabled = CanRedoNow();
            btnReplay.Enabled = CanReplay();
        }

        private void ShowStatus(string text, ColorRole role)
        {
            lblStatus.Text = text;
            lblStatus.Tag = role; // remembered, so a new theme can color it again
            lblStatus.ForeColor = Theme.Get(role);
        }
    }
}
