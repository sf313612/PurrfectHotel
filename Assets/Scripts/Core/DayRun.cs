using System.Collections.Generic;

namespace PurrfectHotel.Core
{
    public sealed class DayRun
    {
        sealed class Slot
        {
            public ScheduleEntry Entry;
            public SlotStatus Status;
            public float Remaining;
        }

        readonly List<Slot> slots = new List<Slot>();
        readonly List<DayEvent> events = new List<DayEvent>();
        readonly int maxActive;
        readonly float dayDuration;
        readonly float pickupTime;
        bool finishedReported;

        public float Elapsed { get; private set; }
        public int ActiveCount { get; private set; }
        public bool IsFinished { get; private set; }

        public DayRun(IReadOnlyList<ScheduleEntry> schedule, int maxActive, float dayDuration, float pickupTime)
        {
            this.maxActive = maxActive;
            this.dayDuration = dayDuration;
            this.pickupTime = pickupTime;
            foreach (var e in schedule) slots.Add(new Slot { Entry = e, Status = SlotStatus.Pending });
            IsFinished = Count(SlotStatus.Pending) == 0 && ActiveCount == 0;
        }

        public IReadOnlyList<DayEvent> Tick(float dt, bool anyHiding)
        {
            events.Clear();
            if (IsFinished)
            {
                ReportFinished();
                return events;
            }
            Elapsed += dt;
            foreach (var s in slots) TickSlot(s, dt, anyHiding);
            if (Elapsed >= dayDuration) CancelPending(); else CheckIn();
            Refresh();
            ReportFinished();
            return events;
        }

        public bool TryHandover(string catId)
        {
            var s = Find(catId);
            if (s == null || s.Status != SlotStatus.OwnerWaiting) return false;
            s.Status = SlotStatus.Returned;
            Refresh();
            return true;
        }

        public SlotStatus StatusOf(string catId)
        {
            var s = Find(catId);
            return s == null ? SlotStatus.Cancelled : s.Status;
        }

        void TickSlot(Slot s, float dt, bool anyHiding)
        {
            if (s.Status == SlotStatus.Active)
            {
                s.Remaining -= dt;
                if (s.Remaining > 0f) return;
                s.Status = SlotStatus.OwnerWaiting;
                s.Remaining = pickupTime;
                events.Add(new DayEvent(DayEventKind.PickupStarted, s.Entry.CatId));
            }
            else if (s.Status == SlotStatus.OwnerWaiting && !anyHiding)
            {
                s.Remaining -= dt;
                if (s.Remaining > 0f) return;
                s.Status = SlotStatus.Missed;
                events.Add(new DayEvent(DayEventKind.PickupMissed, s.Entry.CatId));
            }
        }

        void CheckIn()
        {
            Refresh();
            foreach (var s in slots)
            {
                if (ActiveCount >= maxActive) return;
                if (s.Status != SlotStatus.Pending || s.Entry.ArrivalTime > Elapsed) continue;
                s.Status = SlotStatus.Active;
                s.Remaining = s.Entry.StayDuration;
                ActiveCount++;
                events.Add(new DayEvent(DayEventKind.CheckedIn, s.Entry.CatId));
            }
        }

        void CancelPending()
        {
            foreach (var s in slots) if (s.Status == SlotStatus.Pending) s.Status = SlotStatus.Cancelled;
        }

        void Refresh()
        {
            ActiveCount = Count(SlotStatus.Active) + Count(SlotStatus.OwnerWaiting);
            IsFinished = Count(SlotStatus.Pending) == 0 && ActiveCount == 0;
        }

        void ReportFinished()
        {
            if (!IsFinished || finishedReported) return;
            finishedReported = true;
            events.Add(new DayEvent(DayEventKind.Finished));
        }

        int Count(SlotStatus status)
        {
            int n = 0;
            foreach (var s in slots) if (s.Status == status) n++;
            return n;
        }

        Slot Find(string catId)
        {
            foreach (var s in slots) if (s.Entry.CatId == catId) return s;
            return null;
        }
    }
}
