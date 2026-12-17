namespace PurrfectHotel.Core
{
    public sealed class ScheduleEntry
    {
        public string CatId;
        public float ArrivalTime;
        public float StayDuration;

        public ScheduleEntry(string catId, float arrivalTime, float stayDuration)
        {
            CatId = catId;
            ArrivalTime = arrivalTime;
            StayDuration = stayDuration;
        }
    }
}
