namespace PurrfectHotel.Core
{
    public enum DayEventKind { CheckedIn, PickupStarted, PickupMissed, Finished }

    public readonly struct DayEvent
    {
        public readonly DayEventKind Kind;
        public readonly string CatId;

        public DayEvent(DayEventKind kind, string catId = null)
        {
            Kind = kind;
            CatId = catId;
        }
    }
}
