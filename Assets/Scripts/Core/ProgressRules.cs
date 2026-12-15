using System;

namespace PurrfectHotel.Core
{
    public static class ProgressRules
    {
        public static SaveData NewGame(float keepVolume)
        {
            return new SaveData { masterVolume = keepVolume };
        }

        public static SaveData CompleteDay(SaveData d, int completedDay, int dayCoins)
        {
            var done = new System.Collections.Generic.List<int>(d.completedDays);
            var coins = d.coins;
            if (!done.Contains(completedDay))
            {
                done.Add(completedDay);
                coins += Math.Max(0, dayCoins);
            }
            return new SaveData
            {
                version = d.version,
                day = Math.Min(completedDay + 1, SaveValidator.LastDay),
                coins = coins,
                completedDays = done.ToArray(),
                masterVolume = d.masterVolume
            };
        }
    }
}
