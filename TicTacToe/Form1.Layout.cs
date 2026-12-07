using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TicTacToe
{
    // Makes the window resizable. All screens are designed for 900 x 600.
    // When the window changes size, every control gets its design position and
    // font multiplied by the same scale, and the whole layout is centered.
    public partial class Form1
    {
        private const int DesignWidth = 900;
        private const int DesignHeight = 600;

        private float layoutScale = 1;
        private PointF layoutOffset = PointF.Empty;

        // Position and font of every control in the 900 x 600 design
        private Dictionary<Control, Rectangle> designBounds = new Dictionary<Control, Rectangle>();
        private Dictionary<Control, Font> designFonts = new Dictionary<Control, Font>();

        // Window state before full screen (F11)
        private bool fullScreen;
        private FormWindowState stateBeforeFullScreen;

        private void SetupResizing()
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(640, 460);

            foreach (Control screen in Controls)
            {
                foreach (Control c in screen.Controls)
                {
                    RememberDesign(c);
                }
            }
            Resize += (sender, e) => ApplyLayout();
            ApplyLayout();
        }

        // Saves the design position (and the font) of a control and of its children
        private void RememberDesign(Control c)
        {
            designBounds[c] = c.Bounds;
            // only controls that got their own font (others inherit it from the parent)
            if (c is Label || c is Button || c is TextBox) designFonts[c] = c.Font;
            foreach (Control child in c.Controls)
            {
                RememberDesign(child);
            }
        }

        private void ApplyLayout()
        {
            if (WindowState == FormWindowState.Minimized) return;
            Size area = ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;

            // the same scale for width and height, so nothing is stretched
            layoutScale = Math.Min(area.Width / (float)DesignWidth, area.Height / (float)DesignHeight);
            layoutOffset = new PointF((area.Width - DesignWidth * layoutScale) / 2,
                                      (area.Height - DesignHeight * layoutScale) / 2);

            SuspendLayout();
            foreach (Control screen in Controls)
            {
                screen.SuspendLayout();
                foreach (Control c in screen.Controls)
                {
                    Place(c, layoutOffset.X, layoutOffset.Y);
                }
                screen.ResumeLayout();
                screen.Invalidate(); // the menu picture is drawn on the screen itself
            }
            ResumeLayout();
        }

        // Moves and resizes one control (and its children) using the current scale
        private void Place(Control c, float offsetX, float offsetY)
        {
            Rectangle d;
            if (!designBounds.TryGetValue(c, out d)) return;

            int x = (int)Math.Round(offsetX + d.X * layoutScale);
            int y = (int)Math.Round(offsetY + d.Y * layoutScale);
            int w = (int)Math.Round(d.Width * layoutScale);
            int h = (int)Math.Round(d.Height * layoutScale);
            if (c is BoardControl) h = w; // the board must stay square
            c.SetBounds(x, y, w, h);

            Font design;
            if (designFonts.TryGetValue(c, out design))
            {
                Font old = c.Font;
                c.Font = new Font(design.FontFamily, design.Size * layoutScale, design.Style, design.Unit);
                if (old != design) old.Dispose(); // free the previous scaled font
            }

            foreach (Control child in c.Controls)
            {
                Place(child, 0, 0); // children are positioned inside their parent
            }
            c.Invalidate();
        }

        // Use this when drawing on a screen in design coordinates (900 x 600)
        private void UseDesignCoordinates(Graphics g)
        {
            g.TranslateTransform(layoutOffset.X, layoutOffset.Y);
            g.ScaleTransform(layoutScale, layoutScale);
        }

        // F11: full screen without the window border, and back
        private void ToggleFullScreen()
        {
            fullScreen = !fullScreen;
            if (fullScreen)
            {
                stateBeforeFullScreen = WindowState;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal; // needed so that Maximized covers the taskbar
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = stateBeforeFullScreen;
            }
            ApplyLayout();
        }
    }
}
