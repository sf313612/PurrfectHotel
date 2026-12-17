using System;

namespace PurrfectHotel.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int day = 1;
        public int coins;
        public int[] completedDays = new int[0];
        public float masterVolume = 1f;
    }
}
