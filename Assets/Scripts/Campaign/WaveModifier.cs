using System;

/// <summary>The six faces of the wave die. The value is the number on the die: 1-3 are bad, 4-6 good.</summary>
public enum DiceFace { Overdrive = 1, Hardened = 2, Regeneration = 3, ShortCircuit = 4, Rust = 5, SupplyDrop = 6 }

/// <summary>
/// Campaign only: what one die face changes for the robots of one wave. Plain C#, immutable. Apply it to each robot of
/// that wave as it spawns (speed, armour, health, reward), tick <see cref="Regenerate"/> while it lives, and skip its
/// special power when <see cref="PowersOff"/>. Money the player gets is rounded down. All numbers are starting values.
/// </summary>
public sealed class WaveModifier
{
    public float SpeedFactor { get; private set; }
    public float ArmorBonus { get; private set; }
    public bool RemovesArmor { get; private set; }
    public float HealthFactor { get; private set; }

    /// <summary>Share of maximum health a robot recovers per second.</summary>
    public float RegenPerSecond { get; private set; }

    /// <summary>Extra kill money in percent.</summary>
    public int RewardBonusPercent { get; private set; }

    public bool PowersOff { get; private set; }

    /// <summary>Money paid once, as soon as the result is shown.</summary>
    public int SupplyMoney { get; private set; }

    /// <summary>Every turret is repaired once, as soon as the result is shown (TurretCondition.RepairFull).</summary>
    public bool RepairsTurrets { get; private set; }

    private WaveModifier()
    {
        SpeedFactor = 1f;
        HealthFactor = 1f;
    }

    /// <summary>A normal wave: nothing changes.</summary>
    public static readonly WaveModifier None = new WaveModifier();

    // in DiceFace order
    private static readonly WaveModifier[] ByFace =
    {
        new WaveModifier { SpeedFactor = 1.25f, RewardBonusPercent = 25 },
        new WaveModifier { ArmorBonus = 10f, RewardBonusPercent = 25 },
        new WaveModifier { RegenPerSecond = 0.03f, RewardBonusPercent = 25 },
        new WaveModifier { PowersOff = true, SpeedFactor = 0.9f },
        new WaveModifier { RemovesArmor = true, HealthFactor = 0.9f },
        new WaveModifier { SupplyMoney = 60, RepairsTurrets = true },
    };

    public static WaveModifier For(DiceFace face)
    {
        if (face < DiceFace.Overdrive || face > DiceFace.SupplyDrop) throw new ArgumentOutOfRangeException(nameof(face));
        return ByFace[(int)face - 1];
    }

    public static bool IsBad(DiceFace face) { return face <= DiceFace.Regeneration; }

    public float Speed(float baseSpeed) { return baseSpeed * SpeedFactor; }

    public float Armor(float baseArmor) { return RemovesArmor ? 0f : baseArmor + ArmorBonus; }

    /// <summary>Spawn (and maximum) health of a robot.</summary>
    public float Health(float baseHealth) { return baseHealth * HealthFactor; }

    public int Reward(int baseReward) { return baseReward * (100 + RewardBonusPercent) / 100; }

    /// <summary>Health after <paramref name="deltaTime"/> of game time; never above the maximum, never revives.</summary>
    public float Regenerate(float health, float maxHealth, float deltaTime)
    {
        if (health <= 0f || deltaTime <= 0f || RegenPerSecond <= 0f) return health;
        return Math.Max(health, Math.Min(maxHealth, health + maxHealth * RegenPerSecond * deltaTime));
    }
}
