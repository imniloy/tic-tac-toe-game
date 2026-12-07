using System.Collections.Generic;
using System.Windows.Forms;

namespace TicTacToe
{
    // Leaderboard screen: a table of the best players, sorting (merge sort)
    // and searching a player by name (binary search). See Leaderboard.cs.
    public partial class Form1
    {
        private const int TableRows = 6;
        private Label[,] leaderCells = new Label[TableRows + 1, 4]; // header + 6 rows, 4 columns
        private NeonButton[] sortButtons;
        private NeonButton btnFind;
        private TextBox txtSearch;
        private Label lblSearchResult;
        private bool sortByName;

        private void CreateLeaderboard()
        {
            leaderScreen = AddScreen();
            AddLabel(leaderScreen, "LEADERBOARD", Theme.TitleFont(28), ColorRole.Text, 150, 25, 600, 56);

            // sort buttons and the search box
            AddLabel(leaderScreen, "Sort by", Theme.TextFont(13), ColorRole.Muted, 150, 90, 230, 24);
            sortButtons = AddChoices(leaderScreen, new[] { "Wins", "Name" }, 150, 114, 230, SelectSort);
            AddLabel(leaderScreen, "Find a player", Theme.TextFont(13), ColorRole.Muted, 400, 90, 230, 24);
            AddTextBox(leaderScreen, 400, 114, 230, out txtSearch);
            btnFind = AddButton(leaderScreen, "Find", 640, 114, 110, 46, ColorRole.X, FindPlayer);
            btnFind.Selected = true;

            // the table
            int[] x = { 150, 450, 550, 650 };
            for (int row = 0; row <= TableRows; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    ColorRole role = row == 0 ? ColorRole.Muted : (col == 0 ? ColorRole.Text : ColorRole.Gold);
                    leaderCells[row, col] = AddLabel(leaderScreen, "", Theme.TextFont(14), role,
                                                     x[col], 172 + row * 38, col == 0 ? 290 : 100, 36);
                }
            }

            lblSearchResult = AddLabel(leaderScreen, "", Theme.TextFont(13), ColorRole.Gold, 150, 440, 600, 30);
            AddButton(leaderScreen, "Back", 150, 482, 600, 52, ColorRole.Border, BackToMenu);
            MarkChoice(sortButtons, 0);
        }

        private void ShowLeaderboard()
        {
            txtSearch.Text = "";
            lblSearchResult.Text = "";
            FillTable();
            ShowScreen(leaderScreen);
            txtSearch.Focus();
        }

        // 0 = by wins, 1 = by name
        private void SelectSort(int choice)
        {
            sortByName = choice == 1;
            MarkChoice(sortButtons, choice);
            FillTable();
        }

        // Shows the first 6 players of the chosen order
        private void FillTable()
        {
            // Records are already sorted by wins; for names we merge sort a copy
            List<PlayerRecord> list = sortByName
                ? Leaderboard.MergeSort(leaderboard.Records, Leaderboard.CompareByName)
                : leaderboard.Records;

            SetLeaderRow(0, "Player", "Wins", "Draws", "Losses");
            for (int row = 1; row <= TableRows; row++)
            {
                if (row <= list.Count)
                {
                    PlayerRecord r = list[row - 1];
                    SetLeaderRow(row, row + ".  " + r.Name, r.Wins.ToString(), r.Draws.ToString(), r.Losses.ToString());
                }
                else
                {
                    SetLeaderRow(row, "", "", "", "");
                }
            }
            if (list.Count == 0) leaderCells[1, 0].Text = "No games played yet";
        }

        // Binary search for the exact name (upper/lower case does not matter)
        private void FindPlayer()
        {
            string name = txtSearch.Text.Trim();
            if (name == "")
            {
                ShowSearchResult("Write a name first", ColorRole.Danger);
                return;
            }

            PlayerRecord found = leaderboard.FindByName(name);
            if (found == null)
            {
                Sound.Play(Sound.Error);
                ShowSearchResult("Player \"" + name + "\" was not found", ColorRole.Danger);
                return;
            }
            ShowSearchResult(found.Name + ":  " + found.Wins + " wins, " + found.Draws + " draws, " +
                             found.Losses + " losses  (rank " + leaderboard.RankOf(found) + ")", ColorRole.Gold);
        }

        private void ShowSearchResult(string text, ColorRole role)
        {
            lblSearchResult.Text = text;
            lblSearchResult.Tag = role;
            lblSearchResult.ForeColor = Theme.Get(role);
        }

        private void SetLeaderRow(int row, string a, string b, string c, string d)
        {
            leaderCells[row, 0].Text = a;
            leaderCells[row, 1].Text = b;
            leaderCells[row, 2].Text = c;
            leaderCells[row, 3].Text = d;
        }
    }
}
