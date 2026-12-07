using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json; // NuGet package

namespace TicTacToe
{
    public class PlayerRecord
    {
        public string Name;
        public int Wins;
        public int Draws;
        public int Losses;
    }

    // Results of all players, saved in the file leaderboard.json
    public class Leaderboard
    {
        public List<PlayerRecord> Records = new List<PlayerRecord>();
        private string fileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "leaderboard.json");

        // result: 1 = win, 0 = draw, -1 = loss
        public void AddResult(string name, int result)
        {
            PlayerRecord record = FindOrCreate(name);
            if (result > 0) record.Wins++;
            else if (result < 0) record.Losses++;
            else record.Draws++;

            Records.Sort(Compare);
            Save();
        }

        // Most wins first; if equal, fewer losses first
        private int Compare(PlayerRecord a, PlayerRecord b)
        {
            if (a.Wins != b.Wins) return b.Wins - a.Wins;
            return a.Losses - b.Losses;
        }

        private PlayerRecord FindOrCreate(string name)
        {
            foreach (PlayerRecord r in Records)
            {
                if (string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)) return r;
            }
            PlayerRecord created = new PlayerRecord();
            created.Name = name;
            Records.Add(created);
            return created;
        }

        public void Load()
        {
            try
            {
                if (File.Exists(fileName))
                {
                    List<PlayerRecord> loaded =
                        JsonConvert.DeserializeObject<List<PlayerRecord>>(File.ReadAllText(fileName));
                    if (loaded != null)
                    {
                        loaded.RemoveAll(r => r == null || r.Name == null);
                        Records = loaded;
                    }
                }
            }
            catch (Exception)
            {
                // the file is damaged: start with an empty leaderboard
                Records = new List<PlayerRecord>();
            }
        }

        private void Save()
        {
            try
            {
                File.WriteAllText(fileName, JsonConvert.SerializeObject(Records, Formatting.Indented));
            }
            catch (Exception)
            {
                // the game must not crash if the file cannot be saved
            }
        }
    }
}
