using System.Windows.Forms;

namespace TicTacToe
{
    // Color themes and the sound switch. Both are saved in settings.json.
    public partial class Form1
    {
        private Settings settings;

        // Called once at the start, before the screens are created
        private void LoadSettings()
        {
            settings = Settings.Load();
            Theme.Apply(System.Array.IndexOf(Theme.Names, settings.Theme)); // unknown name -> first theme
            Sound.Enabled = !settings.Muted;
        }

        private void SaveSettings()
        {
            settings.Theme = Theme.Names[Theme.Current];
            settings.Muted = !Sound.Enabled;
            settings.Save();
        }

        // Switches to the next theme; the whole window changes at once
        private void NextTheme()
        {
            Theme.Apply((Theme.Current + 1) % Theme.Names.Length);
            ApplyThemeToControls(this);
            UpdateThemeButton();
            SaveSettings();
        }

        // Gives every control the colors of the current theme
        private void ApplyThemeToControls(Control parent)
        {
            BackColor = Theme.Back;
            foreach (Control c in parent.Controls)
            {
                if (c is ScreenPanel)
                {
                    c.BackColor = Theme.Back;
                }
                else if (c is Label)
                {
                    c.BackColor = Theme.Back;
                    if (c.Tag is ColorRole) c.ForeColor = Theme.Get((ColorRole)c.Tag);
                }
                else if (c is TextBox || "input".Equals(c.Tag))
                {
                    c.BackColor = Theme.SurfaceHover;
                    c.ForeColor = Theme.Text;
                }
                ApplyThemeToControls(c); // the children too
                c.Invalidate();
            }
        }

        private void UpdateThemeButton()
        {
            btnThemeMenu.Text = "Theme: " + Theme.Names[Theme.Current];
            btnThemeMenu.Invalidate();
        }

        private void ToggleSound()
        {
            Sound.Enabled = !Sound.Enabled;
            Sound.Play(Sound.Click);
            UpdateSoundButton();
            SaveSettings();
        }

        private void UpdateSoundButton()
        {
            string text = Sound.Enabled ? "Sound: On" : "Sound: Off";
            btnSound.Text = text;
            btnSoundMenu.Text = text;
            btnSound.Invalidate();
            btnSoundMenu.Invalidate();
        }
    }
}
