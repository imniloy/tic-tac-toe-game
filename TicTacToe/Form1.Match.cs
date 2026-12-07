namespace TicTacToe
{
    // Match length: single rounds, Best of 3 (first to 2 wins) or Best of 5 (first to 3 wins).
    // Draws do not count: the round is simply played again.
    public partial class Form1
    {
        private int matchChoice;      // 0 = single rounds, 1 = Best of 3, 2 = Best of 5
        private bool matchOver;       // true when somebody has won the whole match
        private bool lastRoundDraw;   // a draw is replayed with the same first player

        // Wins needed to win the match (0 = single rounds, no match winner)
        private int WinsNeeded
        {
            get
            {
                if (matchChoice == 1) return 2;
                if (matchChoice == 2) return 3;
                return 0;
            }
        }

        private int boardSize = 3;    // 3, 4 or 5

        // Setup screen: one of the board size buttons was clicked (0 = 3x3, 1 = 4x4, 2 = 5x5)
        private void SelectBoardSize(int choice)
        {
            boardSize = 3 + choice;
            MarkChoice(sizeButtons, choice);
            lblRule.Text = "Get " + boardSize + " in a row to win"; // win length = board size
        }

        // Setup screen: one of the match length buttons was clicked
        private void SelectMatch(int choice)
        {
            matchChoice = choice;
            MarkChoice(matchButtons, choice);
        }

        // Text shown above the player cards
        private string MatchDescription()
        {
            if (WinsNeeded == 0) return "Single rounds";
            string format = matchChoice == 1 ? "Best of 3" : "Best of 5";
            return format + "  -  first to " + WinsNeeded + " wins";
        }

        // Returns true if the last round decided the whole match
        private bool CheckMatchOver()
        {
            if (WinsNeeded == 0) return false;
            matchOver = winsX >= WinsNeeded || winsO >= WinsNeeded;
            return matchOver;
        }
    }
}
