using System;
using System.Collections.Generic;

namespace TicTacToe
{
    public enum Difficulty { Easy, Medium, Hard }

    // Rules of the game and the AI. There is no drawing code here.
    public class GameLogic
    {
        public const char X = 'X';
        public const char O = 'O';
        public const char Empty = ' ';

        // The board is a one-dimensional array of 9 cells:
        //   0 | 1 | 2
        //   3 | 4 | 5
        //   6 | 7 | 8
        public char[] Board = new char[9];

        // All 8 winning lines (3 rows, 3 columns, 2 diagonals)
        public int[,] Lines =
        {
            { 0, 1, 2 }, { 3, 4, 5 }, { 6, 7, 8 },
            { 0, 3, 6 }, { 1, 4, 7 }, { 2, 5, 8 },
            { 0, 4, 8 }, { 2, 4, 6 }
        };

        public char Turn;            // whose turn it is: X or O
        public char Winner;          // X, O or Empty
        public int WinningLine = -1; // number of the line, -1 = no winner
        public bool IsOver;

        // History of moves (a stack: the last move is on top), used by Undo
        public Stack<int> Moves = new Stack<int>();

        private Random random = new Random();

        // Clears the board
        public void NewRound(char firstSymbol)
        {
            for (int i = 0; i < 9; i++)
            {
                Board[i] = Empty;
            }
            Moves.Clear();
            Turn = firstSymbol;
            Winner = Empty;
            WinningLine = -1;
            IsOver = false;
        }

        // Makes a move. Returns false if the move is not allowed.
        public bool PlaceMark(int index)
        {
            if (IsOver || index < 0 || index > 8 || Board[index] != Empty)
            {
                return false;
            }

            Board[index] = Turn;
            Moves.Push(index);
            WinningLine = FindWinningLine(Turn);
            if (WinningLine >= 0)
            {
                Winner = Turn;
                IsOver = true;
            }
            else if (IsBoardFull())
            {
                IsOver = true; // draw
            }
            else
            {
                Turn = Other(Turn);
            }
            return true;
        }

        // Takes back the last move. Returns false if there is nothing to undo.
        public bool Undo()
        {
            if (Moves.Count == 0) return false;

            int index = Moves.Pop();
            Turn = Board[index];   // the player who made that move plays again
            Board[index] = Empty;
            Winner = Empty;
            WinningLine = -1;
            IsOver = false;
            return true;
        }

        public static char Other(char symbol)
        {
            return symbol == X ? O : X;
        }

        // Returns the number of the winning line, or -1 if there is none
        public int FindWinningLine(char symbol)
        {
            for (int i = 0; i < Lines.GetLength(0); i++)
            {
                if (Board[Lines[i, 0]] == symbol &&
                    Board[Lines[i, 1]] == symbol &&
                    Board[Lines[i, 2]] == symbol)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool IsBoardFull()
        {
            for (int i = 0; i < 9; i++)
            {
                if (Board[i] == Empty) return false;
            }
            return true;
        }

        // ---------- AI ----------

        // Easy: random. Medium: half random, half smart. Hard: always the best move.
        public int ChooseAiMove(Difficulty difficulty)
        {
            if (difficulty == Difficulty.Easy) return RandomMove();
            if (difficulty == Difficulty.Medium && random.Next(2) == 0) return RandomMove();
            return BestMove();
        }

        // Chooses a random empty cell
        public int RandomMove()
        {
            int index;
            do
            {
                index = random.Next(9); // random number 0..8
            } while (Board[index] != Empty);
            return index;
        }

        // Tries every empty cell and returns the best one for the current turn
        public int BestMove()
        {
            char me = Turn;
            int bestScore = int.MinValue;
            List<int> bestMoves = new List<int>();

            for (int i = 0; i < 9; i++)
            {
                if (Board[i] != Empty) continue;

                Board[i] = me;                              // try the move
                int score = Minimax(me, Other(me), 1);
                Board[i] = Empty;                           // undo it

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                }
                if (score == bestScore) bestMoves.Add(i);
            }
            return bestMoves[random.Next(bestMoves.Count)];
        }

        // Minimax algorithm (recursion): plays all possible moves to the end.
        // Positive score = "me" wins, negative = "me" loses, 0 = draw.
        private int Minimax(char me, char turn, int depth)
        {
            if (FindWinningLine(me) >= 0) return 10 - depth;
            if (FindWinningLine(Other(me)) >= 0) return depth - 10;
            if (IsBoardFull()) return 0;

            bool myTurn = turn == me;
            int best = myTurn ? -100 : 100;
            for (int i = 0; i < 9; i++)
            {
                if (Board[i] != Empty) continue;

                Board[i] = turn;
                int score = Minimax(me, Other(turn), depth + 1);
                Board[i] = Empty;

                best = myTurn ? Math.Max(best, score) : Math.Min(best, score);
            }
            return best;
        }
    }
}
