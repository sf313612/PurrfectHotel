using System;

public enum CatState { Roaming, Carried, AtStation, Hiding, Found }
public enum NeedKind { Hunger, Energy, Affection }
public enum NeedCategory { Satisfied, Unsatisfied, Critical }
public enum Mood { Content, Uneasy, Stressed }
public enum Personality { Calm, Energetic, Affectionate }

[Flags]
public enum NeedMask { None = 0, Hunger = 1, Energy = 2, Affection = 4, Day1 = Hunger | Energy, All = 7 }
