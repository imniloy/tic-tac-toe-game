using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace TicTacToe
{
    // A panel that does not flicker. Each screen of the game is one panel.
    public class ScreenPanel : Panel
    {
        public ScreenPanel()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            BackColor = Theme.Back;
        }
    }

    // Button with round corners
    public class NeonButton : Button
    {
        public ColorRole Accent = ColorRole.X; // a role, so the button follows the theme
        public bool Selected; // true = filled with the accent color
        private bool hover;

        public NeonButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (!Enabled) hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            Color accent = Theme.Get(Accent);
            Color fill = Selected ? accent : (hover ? Theme.SurfaceHover : Theme.Surface);
            if (Selected && hover) fill = ControlPaint.Light(accent, 0.4f);
            Color text = Selected ? Theme.Back : Theme.Text;
            Color borderColor = Focused || hover ? Theme.Text : accent;
            if (!Enabled) // a disabled button is drawn faded
            {
                fill = Theme.Surface;
                text = Color.FromArgb(90, Theme.Muted);
                borderColor = Color.FromArgb(70, Theme.Border);
            }

            RectangleF r = new RectangleF(2, 2, Width - 5, Height - 5);
            using (GraphicsPath path = Theme.RoundRect(r, 12))
            using (Brush fillBrush = new SolidBrush(fill))
            using (Pen border = new Pen(borderColor, 2))
            using (Brush textBrush = new SolidBrush(text))
            using (StringFormat center = new StringFormat())
            {
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Center;
                g.FillPath(fillBrush, path);
                g.DrawPath(border, path);
                g.DrawString(Text, Font, textBrush, r, center);
            }
        }
    }

    // Shows the symbol, the name and the wins of one player
    public class PlayerCard : Control
    {
        public char Symbol = GameLogic.X;
        public string PlayerName = "";
        public int Wins;
        public bool Active; // true = it is this player's turn

        public PlayerCard()
        {
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            Color color = Theme.SymbolColor(Symbol);

            // The card is drawn in its design size (296 x 74) and scaled to the real size,
            // so it looks the same when the window is bigger
            const float w = 296, h = 74;
            g.ScaleTransform(Width / w, Height / h);

            RectangleF r = new RectangleF(2, 2, w - 5, h - 5);
            using (GraphicsPath path = Theme.RoundRect(r, 14))
            using (Brush fill = new SolidBrush(Active ? Theme.SurfaceHover : Theme.Surface))
            using (Pen border = new Pen(Active ? color : Theme.Border, Active ? 3 : 1.5f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
            Theme.DrawSymbol(g, Symbol, new RectangleF(24, h / 2 - 13, 26, 26), 5, 1, color);

            using (Font nameFont = Theme.TextFont(15))
            using (Font scoreFont = Theme.TitleFont(22))
            using (Brush nameBrush = new SolidBrush(Theme.Text))
            using (Brush scoreBrush = new SolidBrush(color))
            using (StringFormat format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(PlayerName, nameFont, nameBrush, new RectangleF(68, 0, w - 150, h), format);
                format.Alignment = StringAlignment.Far;
                g.DrawString(Wins.ToString(), scoreFont, scoreBrush, new RectangleF(w - 90, 0, 72, h), format);
            }
        }
    }

    // The board (3x3, 4x4 or 5x5): draws the cells and tells the form which cell was clicked
    public class BoardControl : Control
    {
        // Everything is drawn in a 500 x 500 "design" board and then scaled
        // to the real size of the control, so the board can grow with the window
        public const int DesignSize = 500;
        private const int Gap = 10;

        private float DrawScale
        {
            get { return Math.Max(0.01f, Math.Min(Width, Height) / (float)DesignSize); }
        }

        // Cells per side, taken from the game
        private int N
        {
            get { return Game == null ? 3 : Game.Size; }
        }

        // Size of one cell: 160 on 3x3, smaller on bigger boards
        private float CellSize
        {
            get { return (DesignSize - Gap * (N - 1)) / (float)N; }
        }

        // Drawing sizes (corners, symbol width...) were made for a 160 cell; this scales them
        private float CellScale
        {
            get { return CellSize / 160f; }
        }

        public GameLogic Game;
        public bool CanPlay;             // false while the AI is thinking
        public event Action<int> CellClicked;

        private float[] progress = new float[25]; // how much of each symbol is drawn (0..1), up to 5x5
        private float lineProgress;
        private int hoverCell = -1;
        private int hintCell = -1;
        private Timer animation = new Timer();

        // Result banner ("WINNER" / "DRAW") shown at the end of a round
        public event Action ResultShown;  // raised when the banner starts to appear
        private bool showBanner;
        private bool celebrate;           // true = throw confetti
        private float bannerProgress;     // 0..1
        private string bannerTitle = "", bannerName = "", bannerNote = "";
        private Color bannerColor = Theme.Gold;
        public string ContinueText = "Click the board or press N for the next round";

        private List<Confetti> confetti = new List<Confetti>();
        private Random random = new Random();
        private static Color[] confettiColors =
        {
            Theme.XColor, Theme.OColor, Theme.Gold, Theme.Text, Color.FromArgb(255, 99, 177), Color.FromArgb(110, 160, 255)
        };

        private class Confetti
        {
            public float X, Y, SpeedX, SpeedY, Angle, Spin, Size;
            public Color Color;
        }

        public BoardControl()
        {
            DoubleBuffered = true;
            Size = new Size(DesignSize, DesignSize);
            animation.Interval = 20;
            animation.Tick += Animation_Tick;
        }

        // true when the result banner is fully visible (the player can click to continue)
        public bool ResultReady
        {
            get
            {
                if (Game == null || !Game.IsOver) return false;
                return !showBanner || bannerProgress >= 1;
            }
        }

        // Shows the finished board at once, without the result banner (used after a replay)
        public void ShowFinalState()
        {
            animation.Stop();
            Array.Clear(progress, 0, progress.Length);
            for (int i = 0; i < Game.Board.Length; i++)
            {
                progress[i] = Game.Board[i] == GameLogic.Empty ? 0 : 1;
            }
            lineProgress = 1;
            showBanner = false;
            confetti.Clear();
            Invalidate();
        }

        public void ResetBoard()
        {
            Array.Clear(progress, 0, progress.Length);
            lineProgress = 0;
            hoverCell = -1;
            hintCell = -1;
            showBanner = false;
            bannerProgress = 0;
            confetti.Clear();
            Invalidate();
        }

        // After Undo: cells that became empty must be drawn again from zero
        public void SyncWithGame()
        {
            for (int i = 0; i < Game.Board.Length; i++)
            {
                if (Game.Board[i] == GameLogic.Empty) progress[i] = 0;
            }
            lineProgress = 0;
            hintCell = -1;
            Invalidate();
        }

        // Shows the result after the last symbol (and the winning line) are drawn
        public void ShowResult(string title, string name, string note, Color color, bool withConfetti)
        {
            bannerTitle = title;
            bannerName = name;
            bannerNote = note;
            bannerColor = color;
            celebrate = withConfetti;
            showBanner = true;
            bannerProgress = 0;
            animation.Start();
        }

        public void ShowHint(int index)
        {
            hintCell = index;
            Invalidate();
        }

        // Call this after every move
        public void Animate()
        {
            hintCell = -1;
            hoverCell = -1;
            animation.Start();
            Invalidate();
        }

        // Position of a cell in design coordinates (the 1D index is turned into row and column)
        private RectangleF CellRectangle(int index)
        {
            int column = index % N;
            int row = index / N;
            float size = CellSize;
            return new RectangleF(column * (size + Gap), row * (size + Gap), size, size);
        }

        // p is a mouse position in real pixels
        private int CellAt(Point p)
        {
            if (Game == null) return -1;
            PointF design = new PointF(p.X / DrawScale, p.Y / DrawScale); // to design coordinates
            for (int i = 0; i < Game.Board.Length; i++)
            {
                if (CellRectangle(i).Contains(design)) return i;
            }
            return -1;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int index = CellAt(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0 && CellClicked != null)
            {
                CellClicked(index);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = CellAt(e.Location);
            bool free = index >= 0 && CanPlay && Game != null && !Game.IsOver && Game.Board[index] == GameLogic.Empty;
            Cursor = free || ResultReady ? Cursors.Hand : Cursors.Default;
            SetHover(free ? index : -1);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(-1);
        }

        private void SetHover(int index)
        {
            if (hoverCell == index) return;
            hoverCell = index;
            Invalidate();
        }

        // Draws the symbols little by little, then the winning line
        private void Animation_Tick(object sender, EventArgs e)
        {
            bool busy = false;
            for (int i = 0; i < Game.Board.Length; i++)
            {
                if (Game.Board[i] != GameLogic.Empty && progress[i] < 1)
                {
                    progress[i] = Math.Min(1, progress[i] + 0.12f);
                    busy = true;
                }
            }
            if (!busy && Game.WinningLine >= 0 && lineProgress < 1)
            {
                lineProgress = Math.Min(1, lineProgress + 0.1f);
                busy = true;
            }
            if (!busy && showBanner && bannerProgress < 1)
            {
                if (bannerProgress == 0)
                {
                    if (celebrate) ThrowConfetti();
                    if (ResultShown != null) ResultShown();
                }
                bannerProgress = Math.Min(1, bannerProgress + 0.07f);
                busy = true;
            }
            if (confetti.Count > 0)
            {
                MoveConfetti();
                busy = true;
            }
            if (!busy) animation.Stop();
            Invalidate();
        }

        // Two "confetti cannons" in the bottom corners
        private void ThrowConfetti()
        {
            for (int i = 0; i < 160; i++)
            {
                bool left = i % 2 == 0;
                Confetti c = new Confetti();
                c.X = left ? 0 : DesignSize;
                c.Y = DesignSize;
                c.SpeedX = (left ? 1 : -1) * (2 + (float)random.NextDouble() * 9);
                c.SpeedY = -(10 + (float)random.NextDouble() * 13);
                c.Angle = random.Next(360);
                c.Spin = (float)random.NextDouble() * 20 - 10;
                c.Size = 7 + (float)random.NextDouble() * 7;
                c.Color = confettiColors[random.Next(confettiColors.Length)];
                confetti.Add(c);
            }
        }

        private void MoveConfetti()
        {
            foreach (Confetti c in confetti)
            {
                c.X += c.SpeedX;
                c.Y += c.SpeedY;
                c.SpeedY += 0.35f;  // gravity
                c.SpeedX *= 0.985f; // air
                c.Angle += c.Spin;
            }
            confetti.RemoveAll(c => c.Y > DesignSize + 20 && c.SpeedY > 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Back);
            if (Game == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(DrawScale, DrawScale); // from now on we draw in design coordinates

            for (int i = 0; i < Game.Board.Length; i++)
            {
                DrawCell(g, i);
            }
            if (Game.WinningLine >= 0 && lineProgress > 0) DrawWinningLine(g);
            if (showBanner && bannerProgress > 0) DrawBanner(g);
            DrawConfetti(g);
        }

        private void DrawConfetti(Graphics g)
        {
            foreach (Confetti c in confetti)
            {
                GraphicsState state = g.Save();
                g.TranslateTransform(c.X, c.Y);
                g.RotateTransform(c.Angle);
                using (Brush brush = new SolidBrush(c.Color))
                {
                    g.FillRectangle(brush, -c.Size / 2, -c.Size / 4, c.Size, c.Size / 2);
                }
                g.Restore(state);
            }
        }

        // The card in the middle of the board that says who won
        private void DrawBanner(Graphics g)
        {
            float t = 1 - (float)Math.Pow(1 - bannerProgress, 3); // ease out
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            using (Brush shade = new SolidBrush(Color.FromArgb((int)(140 * t), Theme.Back)))
            {
                g.FillRectangle(shade, 0, 0, DesignSize, DesignSize);
            }

            float scale = 0.75f + 0.25f * t;
            float w = (DesignSize - 40) * scale, h = 210 * scale;
            RectangleF r = new RectangleF((DesignSize - w) / 2, (DesignSize - h) / 2, w, h);
            int alpha = (int)(255 * t);

            using (GraphicsPath path = Theme.RoundRect(r, 22))
            {
                for (int i = 4; i >= 1; i--) // neon glow
                {
                    using (Pen glow = new Pen(Color.FromArgb(alpha / 9, bannerColor), 3 + i * 6))
                    {
                        g.DrawPath(glow, path);
                    }
                }
                using (Brush fill = new SolidBrush(Color.FromArgb((int)(245 * t), Theme.Surface)))
                using (Pen border = new Pen(Color.FromArgb(alpha, bannerColor), 3))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(border, path);
                }
            }

            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap))
            using (Font titleFont = Theme.TextFont(15))
            using (Font noteFont = Theme.TextFont(12))
            using (Font nameFont = FitFont(g, bannerName, r.Width - 40, 34))
            using (Brush titleBrush = new SolidBrush(Color.FromArgb(alpha, Theme.Gold)))
            using (Brush nameBrush = new SolidBrush(Color.FromArgb(alpha, bannerColor)))
            using (Brush noteBrush = new SolidBrush(Color.FromArgb(alpha, Theme.Text)))
            using (Brush hintBrush = new SolidBrush(Color.FromArgb(alpha, Theme.Muted)))
            {
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Center;
                g.DrawString(bannerTitle, titleFont, titleBrush, new RectangleF(r.X, r.Y + 14 * scale, r.Width, 32), center);
                g.DrawString(bannerName, nameFont, nameBrush, new RectangleF(r.X, r.Y + 46 * scale, r.Width, 72 * scale), center);
                g.DrawString(bannerNote, noteFont, noteBrush, new RectangleF(r.X, r.Y + 124 * scale, r.Width, 30), center);
                g.DrawString(ContinueText, noteFont, hintBrush,
                             new RectangleF(r.X, r.Y + 160 * scale, r.Width, 30), center);
            }
        }

        // The biggest title font (not more than maxSize) that fits the text into the width
        private Font FitFont(Graphics g, string text, float width, float maxSize)
        {
            for (float size = maxSize; size > 12; size -= 2)
            {
                Font font = Theme.TitleFont(size);
                if (g.MeasureString(text, font).Width <= width) return font;
                font.Dispose();
            }
            return Theme.TitleFont(12);
        }

        private void DrawCell(Graphics g, int i)
        {
            RectangleF cell = CellRectangle(i);
            char symbol = Game.Board[i];
            bool hint = i == hintCell;
            float k = CellScale; // smaller cells get thinner lines and smaller corners

            Color borderColor = hint ? Theme.Gold : Theme.Border;
            if (symbol != GameLogic.Empty) borderColor = Color.FromArgb(150, Theme.SymbolColor(symbol));

            using (GraphicsPath path = Theme.RoundRect(new RectangleF(cell.X + 2, cell.Y + 2, cell.Width - 5, cell.Height - 5), 18 * k))
            using (Brush fill = new SolidBrush(i == hoverCell ? Theme.SurfaceHover : Theme.Surface))
            using (Pen border = new Pen(borderColor, hint ? 4 : 2))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            float margin = 46 * k;
            RectangleF inside = new RectangleF(cell.X + margin, cell.Y + margin, cell.Width - 2 * margin, cell.Height - 2 * margin);
            if (symbol != GameLogic.Empty)
            {
                bool dim = Game.IsOver && !IsInWinningLine(i);
                Color color = Theme.SymbolColor(symbol);
                Theme.DrawSymbol(g, symbol, inside, 13 * k, progress[i], dim ? Color.FromArgb(90, color) : color, 4 * k);
            }
            else if (hint || i == hoverCell)
            {
                Theme.DrawSymbol(g, Game.Turn, inside, 13 * k, 1, Color.FromArgb(60, Theme.SymbolColor(Game.Turn)), 4 * k);
            }
        }

        private bool IsInWinningLine(int index)
        {
            if (Game.WinningLine < 0) return false;
            foreach (int cell in Game.Lines[Game.WinningLine])
            {
                if (cell == index) return true;
            }
            return false;
        }

        private void DrawWinningLine(Graphics g)
        {
            int[] line = Game.Lines[Game.WinningLine];
            RectangleF a = CellRectangle(line[0]);
            RectangleF b = CellRectangle(line[line.Length - 1]);
            float half = CellSize / 2f;
            float x1 = a.X + half, y1 = a.Y + half;
            float x2 = b.X + half, y2 = b.Y + half;
            float extra = 0.3f / (line.Length - 1); // the line sticks out a little at both ends
            float dx = (x2 - x1) * extra, dy = (y2 - y1) * extra;
            x1 -= dx; y1 -= dy; x2 += dx; y2 += dy;

            float endX = x1 + (x2 - x1) * lineProgress, endY = y1 + (y2 - y1) * lineProgress;
            for (int i = 5; i >= 0; i--) // glow first, the bright line last
            {
                using (Pen pen = new Pen(i == 0 ? Theme.Gold : Color.FromArgb(28, Theme.Gold), 8 + i * 6))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, x1, y1, endX, endY);
                }
            }
        }
    }
}
