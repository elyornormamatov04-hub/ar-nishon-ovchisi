using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>One entry of the local leaderboard (reyting).</summary>
    public struct ScoreEntry
    {
        public int score;
        public int stars;
        public string date;
    }

    /// <summary>Level unlocks, best scores, star ratings and a local top-5 leaderboard per level (PlayerPrefs).</summary>
    public static class ProgressStore
    {
        public const int BoardSize = 5;

        static string KBest(int i) => $"ath.best.{i}";
        static string KStars(int i) => $"ath.stars.{i}";
        static string KDone(int i) => $"ath.done.{i}";
        static string KBoard(int i) => $"ath.board.{i}";

        public static bool IsCompleted(int levelIndex) => PlayerPrefs.GetInt(KDone(levelIndex), 0) == 1;
        public static int GetBestScore(int levelIndex) => PlayerPrefs.GetInt(KBest(levelIndex), 0);
        public static int GetStars(int levelIndex) => PlayerPrefs.GetInt(KStars(levelIndex), 0);

        public static bool IsUnlocked(int levelIndex)
        {
            if (levelIndex <= 0 || GameSettings.UnlockAllLevels) return true;
            return IsCompleted(levelIndex - 1);
        }

        /// <summary>Stores a result. Returns true when the score is a new personal best.</summary>
        public static bool RecordResult(int levelIndex, int score, int stars, bool won)
        {
            bool newBest = score > GetBestScore(levelIndex);
            if (newBest) PlayerPrefs.SetInt(KBest(levelIndex), score);
            if (won)
            {
                PlayerPrefs.SetInt(KDone(levelIndex), 1);
                if (stars > GetStars(levelIndex)) PlayerPrefs.SetInt(KStars(levelIndex), stars);
            }
            PlayerPrefs.Save();
            return newBest;
        }

        /// <summary>Top scores of a level, best first.</summary>
        public static List<ScoreEntry> GetBoard(int levelIndex)
        {
            var list = new List<ScoreEntry>();
            string raw = PlayerPrefs.GetString(KBoard(levelIndex), "");
            foreach (var item in raw.Split(';'))
            {
                var p = item.Split('|');
                if (p.Length == 3 && int.TryParse(p[0], out int sc) && int.TryParse(p[1], out int st))
                    list.Add(new ScoreEntry { score = sc, stars = st, date = p[2] });
            }
            return list;
        }

        /// <summary>Adds a score to the leaderboard. Returns its place (1-based) or 0 if it did not make the top list.</summary>
        public static int AddToBoard(int levelIndex, int score, int stars)
        {
            if (score <= 0) return 0;
            var list = GetBoard(levelIndex);
            var entry = new ScoreEntry { score = score, stars = stars, date = DateTime.Now.ToString("dd.MM.yyyy") };
            int place = list.FindIndex(e => score > e.score);
            if (place < 0) place = list.Count;
            if (place >= BoardSize) return 0;
            list.Insert(place, entry);
            if (list.Count > BoardSize) list.RemoveRange(BoardSize, list.Count - BoardSize);
            var parts = new List<string>();
            foreach (var e in list) parts.Add($"{e.score}|{e.stars}|{e.date}");
            PlayerPrefs.SetString(KBoard(levelIndex), string.Join(";", parts));
            PlayerPrefs.Save();
            return place + 1;
        }

        public static void ResetAll()
        {
            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                PlayerPrefs.DeleteKey(KBest(i));
                PlayerPrefs.DeleteKey(KStars(i));
                PlayerPrefs.DeleteKey(KDone(i));
                PlayerPrefs.DeleteKey(KBoard(i));
            }
            PlayerPrefs.Save();
        }
    }
}
