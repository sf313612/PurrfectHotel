using System;

namespace PurrfectHotel.Core
{
    public static class SaveValidator
    {
        public const int CurrentVersion = 1;
        public const int LastDay = 5;

        public static bool IsValid(SaveData d)
        {
            if (d == null || d.version != CurrentVersion) return false;
            if (d.day < 1 || d.day > LastDay || d.coins < 0) return false;
            if (float.IsNaN(d.masterVolume) || float.IsInfinity(d.masterVolume)) return false;
            if (d.completedDays == null) return false;
            var seen = new bool[LastDay + 1];
            foreach (var c in d.completedDays)
            {
                if (c < 1 || c > LastDay || seen[c]) return false;
                seen[c] = true;
            }
            return true;
        }

        public static SaveData Sanitize(SaveData d)
        {
            return new SaveData
            {
                version = d.version,
                day = d.day,
                coins = d.coins,
                completedDays = (int[])d.completedDays.Clone(),
                masterVolume = Math.Min(1f, Math.Max(0f, d.masterVolume))
            };
        }

        public static bool HasProgress(SaveData d)
        {
            return IsValid(d) && (d.completedDays.Length > 0 || d.day > 1 || d.coins > 0);
        }
    }
}
