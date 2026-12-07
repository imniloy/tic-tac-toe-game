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

    // Results of all players, saved in the file leaderboard.json.
    // Sorting uses our own merge sort, searching uses our own binary search.
    public class Leaderboard
    {
        public List<PlayerRecord> Records = new List<PlayerRecord>(); // always sorted by wins
        private string fileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "leaderboard.json");

        // result: 1 = win, 0 = draw, -1 = loss
        public void AddResult(string name, int result)
        {
            PlayerRecord record = FindOrCreate(name);
            if (result > 0) record.Wins++;
            else if (result < 0) record.Losses++;
            else record.Draws++;

            Records = MergeSort(Records, CompareByWins);
            Save();
        }

        // ---------- Comparing ----------

        // Most wins first; if equal, fewer losses first; if still equal, by name
        public static int CompareByWins(PlayerRecord a, PlayerRecord b)
        {
            if (a.Wins != b.Wins) return b.Wins - a.Wins;
            if (a.Losses != b.Losses) return a.Losses - b.Losses;
            return CompareByName(a, b);
        }

        // Alphabetical, upper/lower case does not matter
        public static int CompareByName(PlayerRecord a, PlayerRecord b)
        {
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        // ---------- Merge sort ----------

        // Returns a NEW sorted list; the original list is not changed.
        // Split the list in two halves, sort each half, then merge them. O(n log n)
        public static List<PlayerRecord> MergeSort(List<PlayerRecord> list, Comparison<PlayerRecord> compare)
        {
            if (list.Count <= 1) return new List<PlayerRecord>(list); // already sorted

            int middle = list.Count / 2;
            List<PlayerRecord> left = new List<PlayerRecord>();
            List<PlayerRecord> right = new List<PlayerRecord>();
            for (int i = 0; i < list.Count; i++)
            {
                if (i < middle) left.Add(list[i]);
                else right.Add(list[i]);
            }

            return Merge(MergeSort(left, compare), MergeSort(right, compare), compare);
        }

        // Joins two sorted lists into one sorted list
        private static List<PlayerRecord> Merge(List<PlayerRecord> left, List<PlayerRecord> right,
                                                Comparison<PlayerRecord> compare)
        {
            List<PlayerRecord> result = new List<PlayerRecord>();
            int i = 0, j = 0;
            while (i < left.Count && j < right.Count)
            {
                // "<= 0" keeps equal items in their old order (the sort is stable)
                if (compare(left[i], right[j]) <= 0) result.Add(left[i++]);
                else result.Add(right[j++]);
            }
            while (i < left.Count) result.Add(left[i++]);   // what is left in one half
            while (j < right.Count) result.Add(right[j++]);
            return result;
        }

        // ---------- Binary search ----------

        // Finds a player by exact name (upper/lower case does not matter).
        // First a copy is sorted by name, then binary search halves the range each step. O(log n)
        public PlayerRecord FindByName(string name)
        {
            List<PlayerRecord> byName = MergeSort(Records, CompareByName);
            int low = 0, high = byName.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                int result = string.Compare(name, byName[middle].Name, StringComparison.OrdinalIgnoreCase);
                if (result == 0) return byName[middle];   // found
                if (result < 0) high = middle - 1;        // search the left half
                else low = middle + 1;                    // search the right half
            }
            return null; // not found
        }

        // Place of a player in the wins ranking (1 = best)
        public int RankOf(PlayerRecord record)
        {
            return Records.IndexOf(record) + 1;
        }

        // ---------- Helpers and file ----------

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
                        List<PlayerRecord> valid = new List<PlayerRecord>();
                        foreach (PlayerRecord r in loaded)
                        {
                            if (r == null || string.IsNullOrWhiteSpace(r.Name)) continue; // skip broken rows
                            r.Wins = Math.Max(0, r.Wins);
                            r.Draws = Math.Max(0, r.Draws);
                            r.Losses = Math.Max(0, r.Losses);
                            valid.Add(r);
                        }
                        Records = MergeSort(valid, CompareByWins);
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
