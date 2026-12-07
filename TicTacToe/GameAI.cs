using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace TicTacToe
{
    // The AI: minimax with alpha-beta pruning.
    // 3x3: searches to the end of the game, so Hard can never lose.
    // 4x4 and 5x5: searches only a few moves ahead (depth limit) and then
    // guesses who is better with a scoring function (Evaluate).
    public partial class GameLogic
    {
        private const int WinScore = 100000;   // much bigger than any Evaluate() result
        private const int Infinity = 1000000;
        private const int TimeLimitMs = 800;   // safety: the answer must come in under 1 second

        // Points for a line that only one player uses, by the number of marks in it (0..5).
        // All values stay below WinScore, so a real win always counts more.
        private static readonly int[] LineScores = { 0, 1, 10, 100, 1000, 10000 };

        private int maxDepth;                   // how many moves ahead the AI looks
        private Stopwatch clock = new Stopwatch();
        private int[] cellOrder;                // all cells, nearest to the center first
        private List<int>[] linesOfCell;        // for each cell: the lines that go through it

        // Easy: random. Medium: half random, half smart. Hard: always the best move.
        public int ChooseAiMove(Difficulty difficulty)
        {
            if (difficulty == Difficulty.Easy) return RandomMove();
            if (difficulty == Difficulty.Medium && random.Next(2) == 0) return RandomMove();
            return BestMove();
        }

        // Tries the possible moves and returns the best one for the player whose turn it is
        public int BestMove()
        {
            char me = Turn;
            maxDepth = Size == 3 ? 9 : (Size == 4 ? 7 : 5); // 3x3: the whole game; bigger: limited
            clock.Restart();

            int bestScore = -Infinity;
            List<int> bestMoves = new List<int>();
            foreach (int cell in CandidateMoves())
            {
                Board[cell] = me;                                        // try the move
                int score = AlphaBeta(me, me, cell, 1, bestScore - 1, Infinity);
                Board[cell] = Empty;                                     // take it back

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                }
                if (score == bestScore) bestMoves.Add(cell);
            }
            clock.Stop();
            return bestMoves[random.Next(bestMoves.Count)]; // a random one of the equally good moves
        }

        // Minimax with alpha-beta pruning (recursion).
        // Returns the score of the board for "me" after "justMoved" played on "lastCell".
        // alpha = the best score "me" is already sure of, beta = the best score the opponent is sure of.
        private int AlphaBeta(char me, char justMoved, int lastCell, int depth, int alpha, int beta)
        {
            if (IsWinAt(lastCell, justMoved))
            {
                // a faster win is better, a slower loss is better
                return justMoved == me ? WinScore - depth : depth - WinScore;
            }
            if (IsBoardFull()) return 0; // draw
            if (depth >= maxDepth || clock.ElapsedMilliseconds > TimeLimitMs) return Evaluate(me);

            char turn = Other(justMoved);
            bool myTurn = turn == me;
            foreach (int cell in CandidateMoves())
            {
                Board[cell] = turn;
                int score = AlphaBeta(me, turn, cell, depth + 1, alpha, beta);
                Board[cell] = Empty;

                if (myTurn) alpha = Math.Max(alpha, score);  // I choose the highest score
                else beta = Math.Min(beta, score);           // the opponent chooses the lowest

                // Pruning: the other player already has a better choice somewhere else,
                // so the rest of the moves here do not matter.
                if (alpha >= beta) break;
            }
            return myTurn ? alpha : beta;
        }

        // Scoring function for a board that is not finished.
        // Every line that only "me" uses is good, every line only the opponent uses is bad.
        private int Evaluate(char me)
        {
            int score = 0;
            foreach (int[] line in Lines)
            {
                int mine = 0, theirs = 0;
                foreach (int cell in line)
                {
                    if (Board[cell] == me) mine++;
                    else if (Board[cell] != Empty) theirs++;
                }
                if (theirs == 0) score += LineScores[mine];
                else if (mine == 0) score -= LineScores[theirs];
            }
            return score;
        }

        // True if the mark on this cell completed a line (only lines through this cell are checked)
        private bool IsWinAt(int cell, char symbol)
        {
            foreach (int lineIndex in linesOfCell[cell])
            {
                if (IsLineFull(Lines[lineIndex], symbol)) return true;
            }
            return false;
        }

        // The cells worth trying, nearest to the center first (this helps the pruning).
        // On 4x4 and 5x5 only empty cells next to a mark are tried; far cells do not matter yet.
        private List<int> CandidateMoves()
        {
            List<int> moves = new List<int>();
            foreach (int cell in cellOrder)
            {
                if (Board[cell] == Empty && (Size == 3 || HasNeighbour(cell))) moves.Add(cell);
            }
            if (moves.Count == 0)
            {
                // empty big board: start in the center
                foreach (int cell in cellOrder)
                {
                    if (Board[cell] == Empty) { moves.Add(cell); break; }
                }
            }
            return moves;
        }

        // True if one of the 8 cells around this cell has a mark
        private bool HasNeighbour(int cell)
        {
            int row = cell / Size, col = cell % Size;
            for (int r = row - 1; r <= row + 1; r++)
            {
                for (int c = col - 1; c <= col + 1; c++)
                {
                    if (r < 0 || r >= Size || c < 0 || c >= Size) continue;
                    if (Board[r * Size + c] != Empty) return true;
                }
            }
            return false;
        }

        // Called when the board size changes: prepares cellOrder and linesOfCell
        private void PrepareAiData()
        {
            // which lines go through each cell
            linesOfCell = new List<int>[Board.Length];
            for (int i = 0; i < Board.Length; i++) linesOfCell[i] = new List<int>();
            for (int l = 0; l < Lines.Count; l++)
            {
                foreach (int cell in Lines[l]) linesOfCell[cell].Add(l);
            }

            // cells sorted by distance to the center (insertion sort)
            cellOrder = new int[Board.Length];
            for (int i = 0; i < Board.Length; i++)
            {
                int j = i;
                while (j > 0 && DistanceToCenter(cellOrder[j - 1]) > DistanceToCenter(i))
                {
                    cellOrder[j] = cellOrder[j - 1];
                    j--;
                }
                cellOrder[j] = i;
            }
        }

        private double DistanceToCenter(int cell)
        {
            double center = (Size - 1) / 2.0;
            double dRow = cell / Size - center, dCol = cell % Size - center;
            return Math.Sqrt(dRow * dRow + dCol * dCol);
        }
    }
}
