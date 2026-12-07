using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TicTacToe
{
    // Creates the four screens: menu, names, game and leaderboard
    public partial class Form1
    {
        private ScreenPanel menuScreen, setupScreen, gameScreen, leaderScreen;

        // Names screen
        private Label lblSetupTitle, lblName1, lblName2, lblDifficulty, lblError;
        private Panel boxName1, boxName2;
        private TextBox txtName1, txtName2;
        private NeonButton btnStart;
        private NeonButton[] difficultyButtons = new NeonButton[3];

        // Game screen
        private Label lblStatus, lblDraws;
        private PlayerCard cardX, cardO;
        private BoardControl board;
        private NeonButton btnRound, btnSound;

        // Leaderboard screen
        private Label[,] leaderCells = new Label[7, 4]; // 7 rows, 4 columns

        private void CreateScreens()
        {
            CreateMenu();
            CreateSetup();
            CreateGame();
            CreateLeaderboard();
        }

        private void ShowScreen(ScreenPanel screen)
        {
            ScreenPanel[] all = { menuScreen, setupScreen, gameScreen, leaderScreen };
            foreach (ScreenPanel s in all)
            {
                s.Visible = s == screen;
            }
            AcceptButton = screen == setupScreen ? btnStart : null; // Enter key
        }

        private void CreateMenu()
        {
            menuScreen = AddScreen();
            menuScreen.Paint += DrawMenuPicture;

            AddLabel(menuScreen, "TIC TAC TOE", Theme.TitleFont(38), Theme.Text, 60, 70, 460, 80);
            AddLabel(menuScreen, "Choose how you want to play", Theme.TextFont(15), Theme.Muted, 62, 150, 420, 34);

            AddButton(menuScreen, "Play with AI", 62, 215, 330, 64, Theme.XColor, () => OpenSetup(true)).Selected = true;
            NeonButton two = AddButton(menuScreen, "Two players", 62, 293, 330, 64, Theme.OColor, () => OpenSetup(false));
            two.Selected = true;
            AddButton(menuScreen, "Leaderboard", 62, 371, 330, 64, Theme.Border, ShowLeaderboard);
            AddButton(menuScreen, "Exit", 62, 449, 330, 64, Theme.Border, Close);
        }

        // Big neon X and O on the right side of the menu
        private void DrawMenuPicture(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            UseDesignCoordinates(g); // grows together with the window
            Theme.DrawSymbol(g, GameLogic.X, new RectangleF(580, 95, 150, 150), 22, 1, Theme.XColor);
            Theme.DrawSymbol(g, GameLogic.O, new RectangleF(650, 330, 170, 170), 22, 1, Theme.OColor);
        }

        private void CreateSetup()
        {
            setupScreen = AddScreen();
            lblSetupTitle = AddLabel(setupScreen, "", Theme.TitleFont(28), Theme.Text, 250, 45, 420, 60);

            lblName1 = AddLabel(setupScreen, "", Theme.TextFont(14), Theme.XColor, 250, 125, 400, 30);
            boxName1 = AddTextBox(setupScreen, 250, 158, out txtName1);
            lblName2 = AddLabel(setupScreen, "Player 2 name (O)", Theme.TextFont(14), Theme.OColor, 250, 230, 400, 30);
            boxName2 = AddTextBox(setupScreen, 250, 263, out txtName2);

            lblDifficulty = AddLabel(setupScreen, "Difficulty", Theme.TextFont(14), Theme.Muted, 250, 230, 400, 30);
            for (int i = 0; i < 3; i++)
            {
                Difficulty value = (Difficulty)i;
                difficultyButtons[i] = AddButton(setupScreen, value.ToString(), 250 + i * 136, 262, 128, 54,
                                                 Theme.Gold, () => SelectDifficulty(value));
            }
            SelectDifficulty(Difficulty.Easy);

            lblError = AddLabel(setupScreen, "", Theme.TextFont(13), Theme.Gold, 250, 330, 400, 32);
            btnStart = AddButton(setupScreen, "Start game", 250, 375, 400, 64, Theme.XColor, StartMatch);
            btnStart.Selected = true;
            AddButton(setupScreen, "Back", 250, 453, 400, 54, Theme.Border, BackToMenu);
        }

        private void CreateGame()
        {
            gameScreen = AddScreen();
            lblStatus = AddLabel(gameScreen, "", Theme.TextFont(18), Theme.Text, 34, 44, 300, 72);

            cardX = AddCard(GameLogic.X, 122);
            cardO = AddCard(GameLogic.O, 204);
            lblDraws = AddLabel(gameScreen, "", Theme.TextFont(14), Theme.Muted, 38, 284, 290, 32);

            btnRound = AddButton(gameScreen, "New round", 34, 328, 296, 60, Theme.Gold, NextRound);
            AddButton(gameScreen, "Hint", 34, 398, 143, 46, Theme.Border, ShowHint);
            AddButton(gameScreen, "Undo", 187, 398, 143, 46, Theme.Border, UndoMove);
            AddButton(gameScreen, "Reset score", 34, 452, 143, 46, Theme.Border, ResetScore);
            btnSound = AddButton(gameScreen, "", 187, 452, 143, 46, Theme.Border, ToggleSound);
            AddButton(gameScreen, "Main menu", 34, 506, 296, 46, Theme.Border, BackToMenu);
            UpdateSoundButton();

            board = new BoardControl();
            board.Location = new Point(364, 50);
            board.Game = game;
            board.CellClicked += Board_CellClicked;
            board.ResultShown += Board_ResultShown;
            gameScreen.Controls.Add(board);

            AddLabel(gameScreen, "Keys:  1-9 move   H hint   U undo   N new round   M sound   Esc menu   F11 full screen",
                     Theme.TextFont(9), Theme.Muted, 344, 558, 540, 26).TextAlign = ContentAlignment.MiddleCenter;
        }

        private void CreateLeaderboard()
        {
            leaderScreen = AddScreen();
            AddLabel(leaderScreen, "LEADERBOARD", Theme.TitleFont(28), Theme.Text, 150, 40, 600, 60);

            int[] x = { 150, 450, 550, 650 };
            for (int row = 0; row < 7; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    Color color = row == 0 ? Theme.Muted : (col == 0 ? Theme.Text : Theme.Gold);
                    leaderCells[row, col] = AddLabel(leaderScreen, "", Theme.TextFont(15), color,
                                                     x[col], 120 + row * 50, col == 0 ? 290 : 100, 40);
                }
            }
            AddButton(leaderScreen, "Back", 150, 500, 600, 54, Theme.Border, BackToMenu);
        }

        // Fills the table with the 6 best players
        private void ShowLeaderboard()
        {
            SetLeaderRow(0, "Player", "Wins", "Draws", "Losses");
            for (int row = 1; row < 7; row++)
            {
                if (row <= leaderboard.Records.Count)
                {
                    PlayerRecord r = leaderboard.Records[row - 1];
                    SetLeaderRow(row, row + ".  " + r.Name, r.Wins.ToString(), r.Draws.ToString(), r.Losses.ToString());
                }
                else
                {
                    SetLeaderRow(row, "", "", "", "");
                }
            }
            if (leaderboard.Records.Count == 0) leaderCells[1, 0].Text = "No games played yet";
            ShowScreen(leaderScreen);
        }

        private void SetLeaderRow(int row, string a, string b, string c, string d)
        {
            leaderCells[row, 0].Text = a;
            leaderCells[row, 1].Text = b;
            leaderCells[row, 2].Text = c;
            leaderCells[row, 3].Text = d;
        }

        // ---------- Helper methods that create controls ----------

        private ScreenPanel AddScreen()
        {
            ScreenPanel screen = new ScreenPanel();
            screen.Visible = false;
            Controls.Add(screen);
            return screen;
        }

        private Label AddLabel(Control parent, string text, Font font, Color color, int x, int y, int w, int h)
        {
            Label label = new Label();
            label.UseCompatibleTextRendering = true; // needed for our own fonts
            label.UseMnemonic = false;
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Theme.Back;
            label.SetBounds(x, y, w, h);
            label.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(label);
            return label;
        }

        private NeonButton AddButton(Control parent, string text, int x, int y, int w, int h, Color accent, Action click)
        {
            NeonButton button = new NeonButton();
            button.Text = text;
            button.Font = Theme.TextFont(h >= 60 ? 17 : 14);
            button.Accent = accent;
            button.SetBounds(x, y, w, h);
            button.Click += (sender, e) =>
            {
                Sound.Play(Sound.Click);
                click();
            };
            parent.Controls.Add(button);
            return button;
        }

        private Panel AddTextBox(Control parent, int x, int y, out TextBox textBox)
        {
            Panel box = new Panel();
            box.BackColor = Theme.SurfaceHover;
            box.SetBounds(x, y, 400, 54);

            textBox = new TextBox();
            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = Theme.SurfaceHover;
            textBox.ForeColor = Theme.Text;
            textBox.Font = new Font("Segoe UI", 16);
            textBox.MaxLength = 12;
            textBox.SetBounds(16, 12, 368, 30);
            box.Controls.Add(textBox);
            TextBox target = textBox;
            box.Click += (sender, e) => target.Focus(); // click anywhere in the box
            parent.Controls.Add(box);
            return box;
        }

        private PlayerCard AddCard(char symbol, int y)
        {
            PlayerCard card = new PlayerCard();
            card.Symbol = symbol;
            card.SetBounds(34, y, 296, 74);
            gameScreen.Controls.Add(card);
            return card;
        }
    }
}
