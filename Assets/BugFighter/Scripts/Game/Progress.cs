using UnityEngine;

namespace BugFighter
{
    /// <summary>Local progression. Swap the storage for an account service when online play lands.</summary>
    public static class Progress
    {
        const string WinsKey = "bugfighter.wins";

        public static int Wins
        {
            get { return PlayerPrefs.GetInt(WinsKey, 0); }
        }

        public static void RecordWin()
        {
            PlayerPrefs.SetInt(WinsKey, Wins + 1);
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(BugData bug)
        {
            return bug != null && Wins >= bug.unlockWins;
        }
    }

    /// <summary>Pre-built number strings so the HUD never allocates during a fight.</summary>
    public static class NumberStrings
    {
        const int Count = 200;
        static readonly string[] Cache = Build();

        static string[] Build()
        {
            string[] values = new string[Count];
            for (int i = 0; i < Count; i++)
            {
                values[i] = i.ToString();
            }
            return values;
        }

        public static string Get(int value)
        {
            if (value < 0) value = 0;
            if (value >= Count) value = Count - 1;
            return Cache[value];
        }
    }
}
