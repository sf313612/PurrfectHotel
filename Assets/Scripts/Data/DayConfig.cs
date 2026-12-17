using System;
using UnityEngine;

[Serializable]
public class DayScheduleEntry
{
    public CatProfile cat;
    public float arrivalTime;
    public float stayDuration;
}

[CreateAssetMenu(menuName = "PurrfectHotel/Day Config")]
public class DayConfig : ScriptableObject
{
    public int dayNumber = 1;
    public float durationSeconds = 300f;
    public NeedMask activeNeeds = NeedMask.Day1;
    public int maxActiveCats = 1;
    public bool hidingEnabled;
    public int hidingSpotCount;
    [Tooltip("Hunger, Energy, Affection")]
    public float[] decayMultipliers = { 1f, 1f, 1f };
    public float hideChanceScale = 1f;
    [Min(0f), Tooltip("Seconds to return a cat after pickup starts. Zero uses GameConfig.")]
    public float pickupTimeOverride;
    public DayScheduleEntry[] schedule;
}
