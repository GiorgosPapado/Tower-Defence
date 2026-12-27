using System;
using System.Collections.Generic;

/// <summary>One Medic as seen from the robot being healed.</summary>
public struct HealSource
{
    /// <summary>Distance on the ground plane.</summary>
    public float Distance;

    /// <summary>The Medic is the robot being healed.</summary>
    public bool IsSelf;

    /// <summary>Its wave's dice effect switched its power off.</summary>
    public bool PowersOff;

    public HealSource(float distance, bool isSelf = false, bool powersOff = false)
    {
        Distance = distance;
        IsSelf = isSelf;
        PowersOff = powersOff;
    }
}

/// <summary>
/// Campaign only: the Medic's healing. Plain C#: the caller measures distances to the living Medics and calls
/// <see cref="Heal"/> once per robot with game time. Medics do not stack, and none heals itself.
/// </summary>
public static class HealRules
{
    public const float Range = 4f;

    public const float PerSecond = 12f;

    public static bool Reaches(HealSource medic)
    {
        return !medic.IsSelf && !medic.PowersOff && medic.Distance <= Range;
    }

    /// <summary>Health after <paramref name="deltaTime"/>; never above the maximum, never lowered, never revives.</summary>
    public static float Heal(float health, float maxHealth, float deltaTime, IReadOnlyList<HealSource> medics)
    {
        if (!(health > 0f) || !(deltaTime > 0f) || medics == null) return health;
        for (int i = 0; i < medics.Count; i++)
            if (Reaches(medics[i])) return Math.Max(health, Math.Min(maxHealth, health + PerSecond * deltaTime));
        return health;
    }
}
