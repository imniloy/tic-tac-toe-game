using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace TicTacToe
{
    // The meaning of a text color. A label remembers its role (not the color),
    // so it can get the right color again when the theme changes.
    public enum ColorRole { Text, Muted, X, O, Gold, Danger, Border }

    // Colors, fonts and drawing helpers used by the whole game
    public static class Theme
    {
        // ---------- Color themes ----------

        public static readonly string[] Names = { "Neon", "Synthwave", "Daylight" };
        public static int Current;

        // One row per theme. Order of the colors:
        // Back, Surface, SurfaceHover, Border, Text, Muted, X, O, Gold, Danger
        private static readonly int[,] Palettes =
        {
            { 0x09111B, 0x13202E, 0x1E3144, 0x31485E, 0xECF4F8, 0x8FA6B8, 0x4FF7BE, 0xFF8C4A, 0xFFD55E, 0xFF5468 },
            { 0x160C26, 0x26163E, 0x382158, 0x563A80, 0xF5ECFF, 0xAA96C8, 0x00E5FF, 0xFF40A0, 0xFFC850, 0xFF5A5A },
            { 0xEEF2F7, 0xFFFFFF, 0xE2EAF4, 0xB4C0D0, 0x18202C, 0x5A6878, 0x009688, 0xE65C1E, 0xB07D00, 0xD62839 }
        };

        // Changes all theme colors. Controls must be repainted afterwards.
        public static void Apply(int index)
        {
            if (index < 0 || index >= Names.Length) index = 0; // bad value: use the first theme
            Current = index;
            Back = FromHex(Palettes[index, 0]);
            Surface = FromHex(Palettes[index, 1]);
            SurfaceHover = FromHex(Palettes[index, 2]);
            Border = FromHex(Palettes[index, 3]);
            Text = FromHex(Palettes[index, 4]);
            Muted = FromHex(Palettes[index, 5]);
            XColor = FromHex(Palettes[index, 6]);
            OColor = FromHex(Palettes[index, 7]);
            Gold = FromHex(Palettes[index, 8]);
            Danger = FromHex(Palettes[index, 9]);
        }

        private static Color FromHex(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        // ---------- Current colors ----------

        public static Color Back = Color.FromArgb(9, 17, 27);
        public static Color Surface = Color.FromArgb(19, 32, 46);
        public static Color SurfaceHover = Color.FromArgb(30, 49, 68);
        public static Color Border = Color.FromArgb(49, 72, 94);
        public static Color Text = Color.FromArgb(236, 244, 248);
        public static Color Muted = Color.FromArgb(143, 166, 184);
        public static Color XColor = Color.FromArgb(79, 247, 190);  // mint
        public static Color OColor = Color.FromArgb(255, 140, 74);  // orange
        public static Color Gold = Color.FromArgb(255, 213, 94);
        public static Color Danger = Color.FromArgb(255, 84, 104);

        public static Color Get(ColorRole role)
        {
            switch (role)
            {
                case ColorRole.Muted: return Muted;
                case ColorRole.X: return XColor;
                case ColorRole.O: return OColor;
                case ColorRole.Gold: return Gold;
                case ColorRole.Danger: return Danger;
                case ColorRole.Border: return Border;
                default: return Text;
            }
        }

        public static ColorRole SymbolRole(char symbol)
        {
            return symbol == GameLogic.X ? ColorRole.X : ColorRole.O;
        }

        // The collections must stay in memory while the fonts are used
        private static PrivateFontCollection titleFonts = new PrivateFontCollection();
        private static PrivateFontCollection textFonts = new PrivateFontCollection();
        private static FontFamily titleFamily = LoadFont(titleFonts, "Audiowide.ttf");
        private static FontFamily textFamily = LoadFont(textFonts, "ChakraPetch.ttf");

        // Loads a font from the Fonts folder; uses Arial if it is missing
        private static FontFamily LoadFont(PrivateFontCollection collection, string file)
        {
            try
            {
                collection.AddFontFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts", file));
                return collection.Families[0];
            }
            catch (Exception)
            {
                return new FontFamily("Arial");
            }
        }

        public static Font TitleFont(float size)
        {
            return MakeFont(titleFamily, size);
        }

        public static Font TextFont(float size)
        {
            return MakeFont(textFamily, size);
        }

        private static Font MakeFont(FontFamily family, float size)
        {
            FontStyle style = family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
            return new Font(family, size, style);
        }

        public static Color SymbolColor(char symbol)
        {
            return symbol == GameLogic.X ? XColor : OColor;
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Draws X or O inside the rectangle. part = how much is drawn (0..1)
        // glowStep = how much wider each glow line is (smaller cells use a smaller glow)
        public static void DrawSymbol(Graphics g, char symbol, RectangleF r, float width, float part, Color color,
                                      float glowStep = 4)
        {
            // Neon effect: several wide transparent lines, then the bright line
            for (int i = 8; i >= 1; i--)
            {
                DrawSymbolLine(g, symbol, r, width + i * glowStep, part, Color.FromArgb(color.A / 28, color));
            }
            DrawSymbolLine(g, symbol, r, width, part, color);
        }

        private static void DrawSymbolLine(Graphics g, char symbol, RectangleF r, float width, float part, Color color)
        {
            if (part <= 0) return;
            using (Pen pen = new Pen(color, width))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (symbol == GameLogic.O)
                {
                    if (part >= 1) g.DrawEllipse(pen, r);
                    else g.DrawArc(pen, r.X, r.Y, r.Width, r.Height, -90, 360 * part);
                    return;
                }
                float first = Math.Min(1, part * 2);      // first stroke of X
                float second = Math.Max(0, part * 2 - 1); // second stroke of X
                g.DrawLine(pen, r.Left, r.Top, r.Left + r.Width * first, r.Top + r.Height * first);
                if (second > 0)
                {
                    g.DrawLine(pen, r.Right, r.Top, r.Right - r.Width * second, r.Top + r.Height * second);
                }
            }
        }
    }
}
