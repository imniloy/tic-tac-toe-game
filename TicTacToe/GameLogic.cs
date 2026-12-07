using System;
using System.Collections.Generic;

namespace TicTacToe
{
    public enum Difficulty { Easy, Medium, Hard }

    // Rules of the game. There is no drawing code here. The AI is in GameAI.cs.
    public partial class GameLogic
    {
        public const char X = 'X';
        public const char O = 'O';
        public const char Empty = ' ';

        public int Size = 3;       // 3, 4 or 5 cells per side
        public int WinLength = 3;  // marks in a row needed to win = the board size (3, 4 or 5)

        // The board is a one-dimensional array. Cell number = row * Size + column.
        // For 3x3:   0 | 1 | 2
        //            3 | 4 | 5
        //            6 | 7 | 8
        public char[] Board;

        // All winning lines; each line is an array of cell numbers (made in GenerateLines)
        public List<int[]> Lines = new List<int[]>();

        public char Turn;            // whose turn it is: X or O
        public char Winner;          // X, O or Empty
        public int WinningLine = -1; // index in Lines, -1 = no winner
        public bool IsOver;

        // Undo / Redo: two stacks of cell numbers (the last move is on top)
        private Stack<int> undoStack = new Stack<int>();
        private Stack<int> redoStack = new Stack<int>();

        // All moves of the current round in order, used by the replay
        public List<int> MoveHistory = new List<int>();
        public char FirstSymbol = X; // who started the current round

        private Random random = new Random();

        public GameLogic()
        {
            SetBoardSize(3);
        }

        public bool CanUndo { get { return undoStack.Count > 0; } }
        public bool CanRedo { get { return redoStack.Count > 0; } }

        // Makes a new empty board of the given size (3, 4 or 5)
        public void SetBoardSize(int size)
        {
            if (size < 3 || size > 5) size = 3; // invalid size: use 3x3
            Size = size;
            WinLength = size;                   // a full row, column or diagonal is needed
            Board = new char[size * size];
            GenerateLines();
            PrepareAiData(); // for the AI (GameAI.cs)
            NewRound(X);
        }

        // Finds every row of WinLength cells: horizontal, vertical and both diagonals
        private void GenerateLines()
        {
            Lines.Clear();
            int[] rowStep = { 0, 1, 1, 1 };   // right, down, down-right, down-left
            int[] colStep = { 1, 0, 1, -1 };

            for (int row = 0; row < Size; row++)
            {
                for (int col = 0; col < Size; col++)
                {
                    for (int d = 0; d < 4; d++)
                    {
                        // where would the line end? It must stay on the board.
                        int endRow = row + rowStep[d] * (WinLength - 1);
                        int endCol = col + colStep[d] * (WinLength - 1);
                        if (endRow < 0 || endRow >= Size || endCol < 0 || endCol >= Size) continue;

                        int[] line = new int[WinLength];
                        for (int k = 0; k < WinLength; k++)
                        {
                            line[k] = (row + rowStep[d] * k) * Size + (col + colStep[d] * k);
                        }
                        Lines.Add(line);
                    }
                }
            }
        }

        // Clears the board
        public void NewRound(char firstSymbol)
        {
            for (int i = 0; i < Board.Length; i++)
            {
                Board[i] = Empty;
            }
            undoStack.Clear();
            redoStack.Clear();
            MoveHistory.Clear();
            FirstSymbol = firstSymbol;
            Turn = firstSymbol;
            Winner = Empty;
            WinningLine = -1;
            IsOver = false;
        }

        // A new move by a player. Returns false if the move is not allowed.
        public bool PlaceMark(int index)
        {
            if (!ApplyMove(index)) return false;
            undoStack.Push(index);
            redoStack.Clear(); // a new move makes the old "future" invalid
            MoveHistory.Add(index);
            return true;
        }

        // Takes back the last move and keeps it on the redo stack
        public bool Undo()
        {
            if (undoStack.Count == 0) return false;

            int index = undoStack.Pop();
            redoStack.Push(index);
            MoveHistory.RemoveAt(MoveHistory.Count - 1);
            Turn = Board[index];   // the player who made that move plays again
            Board[index] = Empty;
            Winner = Empty;
            WinningLine = -1;
            IsOver = false;
            return true;
        }

        // Plays again the move that was undone last
        public bool Redo()
        {
            if (redoStack.Count == 0) return false;

            int index = redoStack.Pop();
            if (!ApplyMove(index)) return false;
            undoStack.Push(index);
            MoveHistory.Add(index);
            return true;
        }

        // Puts the current player's mark on the board and checks the result
        private bool ApplyMove(int index)
        {
            if (IsOver || index < 0 || index >= Board.Length || Board[index] != Empty)
            {
                return false;
            }

            Board[index] = Turn;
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

        public static char Other(char symbol)
        {
            return symbol == X ? O : X;
        }

        // Returns the index of a full line of this symbol, or -1 if there is none
        public int FindWinningLine(char symbol)
        {
            for (int i = 0; i < Lines.Count; i++)
            {
                if (IsLineFull(Lines[i], symbol)) return i;
            }
            return -1;
        }

        // True if every cell of the line has this symbol
        private bool IsLineFull(int[] line, char symbol)
        {
            foreach (int cell in line)
            {
                if (Board[cell] != symbol) return false;
            }
            return true;
        }

        public bool IsBoardFull()
        {
            for (int i = 0; i < Board.Length; i++)
            {
                if (Board[i] == Empty) return false;
            }
            return true;
        }

        // Chooses a random empty cell (Easy AI and the turn timer use it)
        public int RandomMove()
        {
            int index;
            do
            {
                index = random.Next(Board.Length);
            } while (Board[index] != Empty);
            return index;
        }
    }
}
