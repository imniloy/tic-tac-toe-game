using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace TicTacToe
{
    // Match replay: the moves of the finished round (a List) are copied into
    // a Queue and played again one by one. The real game and the score are not changed.
    public partial class Form1
    {
        private Queue<int> replayQueue = new Queue<int>();
        private GameLogic replayGame;            // a separate board only for the replay
        private Timer replayTimer = new Timer();
        private bool replaying;
        private int replayStep, replayTotal;

        private void SetupReplay()
        {
            replayTimer.Interval = 700; // one move every 0.7 seconds
            replayTimer.Tick += ReplayTimer_Tick;
        }

        private bool CanReplay()
        {
            return game.IsOver && game.MoveHistory.Count > 0;
        }

        // The Replay button: starts the replay, or stops it if it is running
        private void ToggleReplay()
        {
            if (replaying) StopReplay();
            else StartReplay();
        }

        private void StartReplay()
        {
            if (!CanReplay()) return;

            // copy the moves from the List into the Queue (first move = first out)
            replayQueue.Clear();
            foreach (int move in game.MoveHistory)
            {
                replayQueue.Enqueue(move);
            }
            replayStep = 0;
            replayTotal = replayQueue.Count;

            replayGame = new GameLogic();
            replayGame.SetBoardSize(game.Size);
            replayGame.NewRound(game.FirstSymbol);

            replaying = true;
            board.Game = replayGame;   // the board now shows the replay board
            board.ResetBoard();
            btnReplay.Text = "Stop replay";
            ShowStatus("Replay...", ColorRole.Gold);
            UpdateCards();
            replayTimer.Start();
        }

        private void ReplayTimer_Tick(object sender, EventArgs e)
        {
            if (replayQueue.Count == 0)
            {
                StopReplay();
                ShowStatus("Replay finished", ColorRole.Gold);
                return;
            }

            char symbol = replayGame.Turn;
            replayGame.PlaceMark(replayQueue.Dequeue());
            replayStep++;
            Sound.Play(symbol == GameLogic.X ? Sound.PlaceX : Sound.PlaceO);
            board.Animate();
            ShowStatus("Replay: move " + replayStep + " of " + replayTotal, ColorRole.Gold);
        }

        // Stops the replay and shows the real (finished) board again
        private void StopReplay()
        {
            if (!replaying) return;

            replayTimer.Stop();
            replayQueue.Clear();
            replaying = false;
            board.Game = game;
            board.ShowFinalState();
            btnReplay.Text = "Replay";
            ShowStatus(resultText, resultRole);
            UpdateCards();
        }
    }
}
