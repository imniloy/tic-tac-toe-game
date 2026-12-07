using System;
using System.IO;
using Newtonsoft.Json;

namespace TicTacToe
{
    // User settings saved in settings.json: the color theme and the mute switch
    public class Settings
    {
        public string Theme = "Neon";
        public bool Muted = false;

        private static string FileName
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json"); }
        }

        // Reads the file. If it is missing or damaged, the default settings are used.
        public static Settings Load()
        {
            try
            {
                if (File.Exists(FileName))
                {
                    Settings loaded = JsonConvert.DeserializeObject<Settings>(File.ReadAllText(FileName));
                    if (loaded != null) return loaded;
                }
            }
            catch (Exception)
            {
                // damaged file: ignore it
            }
            return new Settings();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(FileName, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception)
            {
                // the game must not crash if the file cannot be saved
            }
        }
    }
}
