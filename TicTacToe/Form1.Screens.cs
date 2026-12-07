using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TicTacToe
{
    // Creates the four screens: menu, setup, game and leaderboard.
    // All positions are for a 900 x 600 window; Form1.Layout.cs scales them.
    public partial class Form1
    {
        private ScreenPanel menuScreen, setupScreen, gameScreen, leaderScreen;

        // Menu screen
        private NeonButton btnThemeMenu, btnSoundMenu;

        // Setup screen
        private Label lblSetupTitle, lblName1, lblName2, lblDifficulty, lblError;
        private Panel boxName1, boxName2;
        private TextBox txtName1, txtName2;
        private NeonButton btnStart;
        private NeonButton[] difficultyButtons, timerButtons, matchButtons, sizeButtons;
        private Label lblCustom, lblRule;
        private Panel boxCustom;
        private TextBox txtCustom;

        // Game screen
        private Label lblStatus, lblDraws, lblTimer, lblMatch;
        private PlayerCard cardX, cardO;
        private BoardControl board;
        private NeonButton btnRound, btnSound, btnHint, btnUndo, btnRedo, btnReplay;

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
            // the Enter key presses this button
            if (screen == setupScreen) AcceptButton = btnStart;
            else if (screen == leaderScreen) AcceptButton = btnFind;
            else AcceptButton = null;
        }

        private void CreateMenu()
        {
            menuScreen = AddScreen();
            menuScreen.Paint += DrawMenuPicture;

            AddLabel(menuScreen, "TIC TAC TOE", Theme.TitleFont(38), ColorRole.Text, 60, 55, 460, 80);
            AddLabel(menuScreen, "Choose how you want to play", Theme.TextFont(15), ColorRole.Muted, 62, 135, 420, 34);

            AddButton(menuScreen, "Play with AI", 62, 200, 330, 56, ColorRole.X, () => OpenSetup(true)).Selected = true;
            AddButton(menuScreen, "Two players", 62, 268, 330, 56, ColorRole.O, () => OpenSetup(false)).Selected = true;
            AddButton(menuScreen, "Leaderboard", 62, 336, 330, 56, ColorRole.Border, ShowLeaderboard);
            btnThemeMenu = AddButton(menuScreen, "", 62, 404, 160, 56, ColorRole.Gold, NextTheme);
            btnSoundMenu = AddButton(menuScreen, "", 232, 404, 160, 56, ColorRole.Border, ToggleSound);
            AddButton(menuScreen, "Exit", 62, 472, 330, 56, ColorRole.Border, Close);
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

        // Two columns: players on the left, game options on the right
        private void CreateSetup()
        {
            setupScreen = AddScreen();
            lblSetupTitle = AddLabel(setupScreen, "", Theme.TitleFont(26), ColorRole.Text, 70, 25, 760, 56);
            lblSetupTitle.TextAlign = ContentAlignment.MiddleCenter;

            // left column
            lblName1 = AddLabel(setupScreen, "", Theme.TextFont(14), ColorRole.X, 70, 100, 360, 28);
            boxName1 = AddTextBox(setupScreen, 70, 130, 360, out txtName1);
            lblName2 = AddLabel(setupScreen, "Player 2 name (O)", Theme.TextFont(14), ColorRole.O, 70, 190, 360, 28);
            boxName2 = AddTextBox(setupScreen, 70, 220, 360, out txtName2);

            lblDifficulty = AddLabel(setupScreen, "Difficulty", Theme.TextFont(14), ColorRole.Muted, 70, 190, 360, 28);
            difficultyButtons = AddChoices(setupScreen, new[] { "Easy", "Medium", "Hard" }, 70, 220, 360,
                                           i => SelectDifficulty((Difficulty)i));
            SelectDifficulty(Difficulty.Easy);

            lblRule = AddLabel(setupScreen, "", Theme.TextFont(13), ColorRole.Gold, 70, 280, 360, 28);

            // right column
            AddLabel(setupScreen, "Board size", Theme.TextFont(14), ColorRole.Muted, 470, 100, 360, 28);
            sizeButtons = AddChoices(setupScreen, new[] { "3 x 3", "4 x 4", "5 x 5" }, 470, 130, 360, SelectBoardSize);
            SelectBoardSize(0);

            AddLabel(setupScreen, "Match length", Theme.TextFont(14), ColorRole.Muted, 470, 190, 360, 28);
            matchButtons = AddChoices(setupScreen, new[] { "Single", "Best of 3", "Best of 5" }, 470, 220, 360, SelectMatch);
            SelectMatch(0);

            AddLabel(setupScreen, "Turn timer", Theme.TextFont(14), ColorRole.Muted, 470, 280, 360, 28);
            timerButtons = AddChoices(setupScreen, new[] { "Off", "10 s", "20 s", "Custom" }, 470, 310, 360, SelectTimer);
            lblCustom = AddLabel(setupScreen, "Seconds (3-300):", Theme.TextFont(13), ColorRole.Muted, 470, 366, 170, 46);
            boxCustom = AddTextBox(setupScreen, 650, 366, 180, out txtCustom);
            txtCustom.MaxLength = 3;
            SelectTimer(0);

            // bottom
            lblError = AddLabel(setupScreen, "", Theme.TextFont(13), ColorRole.Danger, 70, 420, 760, 32);
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            btnStart = AddButton(setupScreen, "Start game", 70, 460, 370, 60, ColorRole.X, StartMatch);
            btnStart.Selected = true;
            AddButton(setupScreen, "Back", 460, 460, 370, 60, ColorRole.Border, BackToMenu);
        }

        private void CreateGame()
        {
            gameScreen = AddScreen();
            lblStatus = AddLabel(gameScreen, "", Theme.TextFont(18), ColorRole.Text, 34, 30, 300, 60);
            lblMatch = AddLabel(gameScreen, "", Theme.TextFont(12), ColorRole.Muted, 38, 92, 292, 26);

            cardX = AddCard(GameLogic.X, 122);
            cardO = AddCard(GameLogic.O, 204);
            lblDraws = AddLabel(gameScreen, "", Theme.TextFont(14), ColorRole.Muted, 38, 284, 150, 32);
            lblTimer = AddLabel(gameScreen, "", Theme.TextFont(14), ColorRole.Muted, 190, 284, 140, 32);
            lblTimer.TextAlign = ContentAlignment.MiddleRight;

            btnRound = AddButton(gameScreen, "New round", 34, 326, 296, 52, ColorRole.Gold, NextRound);
            btnHint = AddButton(gameScreen, "Hint", 34, 388, 92, 44, ColorRole.Border, ShowHint);
            btnUndo = AddButton(gameScreen, "Undo", 136, 388, 92, 44, ColorRole.Border, UndoMove);
            btnRedo = AddButton(gameScreen, "Redo", 238, 388, 92, 44, ColorRole.Border, RedoMove);
            btnReplay = AddButton(gameScreen, "Replay", 34, 440, 143, 44, ColorRole.Gold, ToggleReplay);
            AddButton(gameScreen, "Reset score", 187, 440, 143, 44, ColorRole.Border, ResetScore);
            btnSound = AddButton(gameScreen, "", 34, 492, 143, 44, ColorRole.Border, ToggleSound);
            AddButton(gameScreen, "Main menu", 187, 492, 143, 44, ColorRole.Border, BackToMenu);

            board = new BoardControl();
            board.Location = new Point(364, 40);
            board.Game = game;
            board.CellClicked += Board_CellClicked;
            board.ResultShown += Board_ResultShown;
            gameScreen.Controls.Add(board);

            AddLabel(gameScreen, "Keys:  H hint   U undo   R redo   P replay   N new round   M sound   T theme   Esc menu",
                     Theme.TextFont(9), ColorRole.Muted, 344, 548, 540, 26).TextAlign = ContentAlignment.MiddleCenter;
        }

        // ---------- Helper methods that create controls ----------

        private ScreenPanel AddScreen()
        {
            ScreenPanel screen = new ScreenPanel();
            screen.Visible = false;
            Controls.Add(screen);
            return screen;
        }

        private Label AddLabel(Control parent, string text, Font font, ColorRole role, int x, int y, int w, int h)
        {
            Label label = new Label();
            label.UseCompatibleTextRendering = true; // needed for our own fonts
            label.UseMnemonic = false;
            label.Text = text;
            label.Font = font;
            label.Tag = role;                        // the theme uses it to color the label
            label.ForeColor = Theme.Get(role);
            label.BackColor = Theme.Back;
            label.SetBounds(x, y, w, h);
            label.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(label);
            return label;
        }

        private NeonButton AddButton(Control parent, string text, int x, int y, int w, int h, ColorRole accent, Action click)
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

        // A text box inside a colored panel (the panel looks like a modern input field)
        private Panel AddTextBox(Control parent, int x, int y, int width, out TextBox textBox)
        {
            Panel box = new Panel();
            box.Tag = "input";                // the theme gives it the input color
            box.BackColor = Theme.SurfaceHover;
            box.SetBounds(x, y, width, 46);

            textBox = new TextBox();
            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = Theme.SurfaceHover;
            textBox.ForeColor = Theme.Text;
            textBox.Font = new Font("Segoe UI", 14);
            textBox.MaxLength = 12;
            textBox.SetBounds(14, 10, width - 28, 26);
            box.Controls.Add(textBox);
            TextBox target = textBox;
            box.Click += (sender, e) => target.Focus(); // click anywhere in the box
            parent.Controls.Add(box);
            return box;
        }

        // A row of buttons where exactly one can be chosen (like radio buttons)
        private NeonButton[] AddChoices(Control parent, string[] texts, int x, int y, int width, Action<int> choose)
        {
            const int Gap = 10;
            int buttonWidth = (width - Gap * (texts.Length - 1)) / texts.Length;
            NeonButton[] buttons = new NeonButton[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                int index = i; // a copy for the lambda
                buttons[i] = AddButton(parent, texts[i], x + i * (buttonWidth + Gap), y, buttonWidth, 46,
                                       ColorRole.Gold, () => choose(index));
            }
            return buttons;
        }

        // Marks one button of a choice row as selected
        private static void MarkChoice(NeonButton[] buttons, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Selected = i == selected;
                buttons[i].Invalidate();
            }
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
