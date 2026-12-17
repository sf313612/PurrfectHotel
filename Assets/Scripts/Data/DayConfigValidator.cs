using System.Collections.Generic;
using UnityEngine;

public static class DayConfigValidator
{
    public const int DayCount = 5;

    // Returns null when the day is valid, otherwise a message naming the asset.
    public static string Validate(DayConfig d, int sceneSpotCount)
    {
        if (d == null) return "DayConfig is missing";
        string n = d.name;
        int day = d.dayNumber;
        if (day < 1 || day > DayCount) return n + ": dayNumber must be 1 to 5";

        if (day == 1)
        {
            if (d.activeNeeds != NeedMask.Day1 && d.activeNeeds != NeedMask.All)
                return n + ": Day 1 requires Hunger and Energy, with optional Affection";
            if (d.hidingEnabled) return n + ": Day 1 must have hiding off";
        }
        else
        {
            if (d.activeNeeds != NeedMask.All) return n + ": Days 2 to 5 must have all needs";
            if (!d.hidingEnabled) return n + ": Days 2 to 5 must have hiding on";
        }

        int min = day == 1 ? 1 : day <= 3 ? 2 : 3;
        int max = day == 1 ? 2 : day <= 3 ? 3 : 4;
        int count = d.schedule == null ? 0 : d.schedule.Length;
        if (count < min || count > max) return n + ": cat count must be " + min + " to " + max;

        if (d.maxActiveCats < 1 || d.maxActiveCats > 4) return n + ": maxActiveCats must be 1 to 4";
        if (d.hidingSpotCount < 0 || d.hidingSpotCount > sceneSpotCount)
            return n + ": hidingSpotCount " + d.hidingSpotCount + " exceeds the " + sceneSpotCount + " spots in the scene";
        float minDuration = day == 1 ? 60f : 300f;
        if (d.durationSeconds < minDuration || d.durationSeconds > 600f)
            return n + ": duration must be " + minDuration + " to 600 seconds";

        var personalities = new HashSet<Personality>();
        foreach (DayScheduleEntry e in d.schedule)
        {
            if (e == null || e.cat == null) return n + ": schedule entry has no cat";
            if (e.arrivalTime < 0f || e.arrivalTime >= d.durationSeconds) return n + ": arrival of " + e.cat.name + " is not before the day ends";
            personalities.Add(e.cat.personality);
        }
        if (day >= 4 && personalities.Count < 2) return n + ": Days 4 and 5 need different personalities";
        return null;
    }

    // Logs an error for each bad day. Entry i is false when day i should be disabled.
    public static bool[] ValidateAll(DayConfig[] days, int sceneSpotCount)
    {
        var ok = new bool[DayCount];
        if (days == null || days.Length != DayCount)
        {
            Debug.LogError("DayConfigValidator: exactly " + DayCount + " DayConfig assets are required");
            return ok;
        }
        for (int i = 0; i < DayCount; i++)
        {
            string error = Validate(days[i], sceneSpotCount);
            if (error == null && days[i].dayNumber != i + 1) error = days[i].name + ": dayNumber does not match its position";
            if (error != null) Debug.LogError("DayConfigValidator: " + error, days[i]);
            else ok[i] = true;
        }
        return ok;
    }
}
