using System;
using System.Globalization;
using System.Windows.Forms;

namespace TicTacToe
{
    // Optional turn timer. It counts down only on a human's turn.
    // When the time runs out, a random empty cell is played for that player.
    public partial class Form1
    {
        private Timer turnTimer = new Timer();  // ticks once per second
        private int turnSeconds;                // 0 = timer is off
        private int secondsLeft;
        private int timerChoice;                // 0 Off, 1 = 10 s, 2 = 20 s, 3 Custom

        private void SetupTurnTimer()
        {
            turnTimer.Interval = 1000;
            turnTimer.Tick += TurnTimer_Tick;
        }

        // Setup screen: one of the timer buttons was clicked
        private void SelectTimer(int choice)
        {
            timerChoice = choice;
            MarkChoice(timerButtons, choice);
            bool custom = choice == 3;
            lblCustom.Visible = custom;
            boxCustom.Visible = custom;
            if (custom) txtCustom.Focus();
        }

        // Reads the timer choice. Returns false (with a message) if Custom is not valid.
        private bool ReadTimerChoice(out int seconds, out string error)
        {
            int[] fixedTimes = { 0, 10, 20 };
            error = "";
            if (timerChoice < 3)
            {
                seconds = fixedTimes[timerChoice];
                return true;
            }

            // Custom: only digits, a whole number from 3 to 300
            string text = txtCustom.Text.Trim();
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out seconds)
                || seconds < 3 || seconds > 300)
            {
                error = "Custom time must be a whole number from 3 to 300 seconds";
                return false;
            }
            return true;
        }

        // Starts counting again from the full time (after every move, undo or redo)
        private void RestartTurnTimer()
        {
            turnTimer.Stop();
            bool humanTurn = !game.IsOver && !IsAiTurn() && !replaying;
            if (turnSeconds > 0 && humanTurn)
            {
                secondsLeft = turnSeconds;
                turnTimer.Start();
            }
            UpdateTimerLabel();
        }

        private void StopTurnTimer()
        {
            turnTimer.Stop();
            UpdateTimerLabel();
        }

        private void TurnTimer_Tick(object sender, EventArgs e)
        {
            secondsLeft--;
            if (secondsLeft <= 0)
            {
                turnTimer.Stop();
                TimeIsUp();
                return;
            }
            if (secondsLeft <= 3) Sound.Play(Sound.Tick);
            UpdateTimerLabel();
        }

        // Time is up: a random empty cell is played for the current player
        private void TimeIsUp()
        {
            if (game.IsOver || IsAiTurn() || replaying) return;

            string name = game.Turn == GameLogic.X ? nameX : nameO;
            MakeMove(game.RandomMove());
            if (!game.IsOver && !IsAiTurn())
            {
                string next = game.Turn == GameLogic.X ? nameX : nameO;
                ShowStatus("Time up for " + name + "! " + next + ", your turn", Theme.SymbolRole(game.Turn));
            }
        }

        // Shows the countdown; the last 3 seconds are in the warning color
        private void UpdateTimerLabel()
        {
            if (turnSeconds == 0)
            {
                lblTimer.Text = "";
                return;
            }
            bool running = turnTimer.Enabled;
            lblTimer.Text = running ? "Time: " + secondsLeft + " s" : "Time: -";
            ColorRole role = running && secondsLeft <= 3 ? ColorRole.Danger : ColorRole.Muted;
            lblTimer.Tag = role;
            lblTimer.ForeColor = Theme.Get(role);
        }
    }
}
