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

        public Form1()
        {
            Text = "Tic-Tac-Toe";
            ClientSize = new Size(900, 600);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Back;

            aiTimer.Interval = 650; // the AI "thinks" a little before it moves
            aiTimer.Tick += AiTimer_Tick;

            leaderboard.Load();
            game.NewRound(GameLogic.X);
            CreateScreens();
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
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                difficultyButtons[i].Selected = i == (int)value;
                difficultyButtons[i].Invalidate();
            }
        }

        // Checks the names and starts a new match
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
            firstSymbol = GameLogic.X;
            StartRound();
        }

        // With the AI the player always starts; two players take turns
        private void NextRound()
        {
            if (!vsAi) firstSymbol = GameLogic.Other(firstSymbol);
            Sound.Play(Sound.NewRound);
            StartRound();
        }

        private void StartRound()
        {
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
            if (game.IsOver)
            {
                if (board.ResultReady) NextRound(); // click the result banner to continue
            }
            else if (IsAiTurn())
            {
                ShowStatus("Wait, the AI is thinking...", Theme.OColor);
            }
            else if (game.Board[index] != GameLogic.Empty)
            {
                Sound.Play(Sound.Error);
                ShowStatus("This cell is taken!", Theme.Gold);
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
            if (IsAiTurn())
            {
                ShowStatus("AI is thinking...", Theme.OColor);
                aiTimer.Start();
            }
            else
            {
                string name = game.Turn == GameLogic.X ? nameX : nameO;
                ShowStatus(name + ", your turn!", Theme.SymbolColor(game.Turn));
            }
        }

        // Counts the result and saves it to the leaderboard
        private void EndRound()
        {
            int resultX = 0; // 1 = X won, 0 = draw, -1 = X lost
            if (game.Winner == GameLogic.Empty)
            {
                draws++;
                streakName = "";
                streakCount = 0;
                ShowStatus("It's a draw!", Theme.Gold);
                endSound = Sound.Draw;
                board.ShowResult("IT'S A", "DRAW", "Nobody wins this round", Theme.Gold, false);
            }
            else
            {
                char winner = game.Winner;
                string name = winner == GameLogic.X ? nameX : nameO;
                Color color = Theme.SymbolColor(winner);
                if (winner == GameLogic.X) { winsX++; resultX = 1; }
                else { winsO++; resultX = -1; }

                // win streak
                if (name == streakName) streakCount++;
                else { streakName = name; streakCount = 1; }

                bool aiWon = vsAi && winner == GameLogic.O;
                string note = streakCount >= 2 ? streakCount + " wins in a row!"
                            : (aiWon ? "Better luck next time!" : "Well played!");

                ShowStatus(name + " wins!", color);
                endSound = aiWon ? Sound.Lose : Sound.Win;
                board.ShowResult(aiWon ? "THE AI WINS" : "WINNER", name, note, color, !aiWon);
            }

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

        // Takes back the last move. Against the AI it also takes back the AI's answer,
        // so that it is the player's turn again.
        private void UndoMove()
        {
            if (game.IsOver)
            {
                Sound.Play(Sound.Error);
                ShowStatus("The round is over - start a new one", Theme.Muted);
                return;
            }

            aiTimer.Stop();
            if (!game.Undo())
            {
                Sound.Play(Sound.Error);
                ShowStatus("Nothing to undo", Theme.Muted);
                return;
            }
            if (vsAi && game.Turn == GameLogic.O) game.Undo();

            Sound.Play(Sound.Undo);
            board.SyncWithGame();
            ShowTurn();
        }

        private void ToggleSound()
        {
            Sound.Enabled = !Sound.Enabled;
            Sound.Play(Sound.Click);
            UpdateSoundButton();
        }

        private void UpdateSoundButton()
        {
            btnSound.Text = Sound.Enabled ? "Sound: On" : "Sound: Off";
            btnSound.Invalidate();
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
                if (!game.IsOver) Board_CellClicked(cell);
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
            aiTimer.Stop();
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
            board.CanPlay = !game.IsOver && !IsAiTurn();
            btnRound.Selected = game.IsOver; // highlight the button when the round ends
            btnRound.Invalidate();
        }

        private void ShowStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
        }
    }
}
