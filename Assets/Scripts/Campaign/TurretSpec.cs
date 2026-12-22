using System;

/// <summary>The campaign's turrets (the AI builder's TurretKind covers only the classic three).</summary>
public enum CampaignTurret { Standard, Missile, Laser, RepairStation, Railgun, Frost }

/// <summary>
/// Campaign only: the health and build times of each turret. Plain C#. All numbers are starting values for tuning.
/// Prices stay with the shop and TurretUpgrades; the rules take money amounts as arguments.
/// </summary>
public sealed class TurretSpec
{
    public const int MaxLevel = 3;

    /// <summary>Share of level 1 health that a turret still being built has.</summary>
    public const float UnfinishedHealthFactor = 0.5f;

    private static readonly float[] HealthFactor = { 1f, 1.5f, 2f };

    // in CampaignTurret order: health, build, to level 2, to level 3
    private static readonly TurretSpec[] All =
    {
        new TurretSpec(CampaignTurret.Standard, 100f, 2f, 3f, 5f),
        new TurretSpec(CampaignTurret.Missile, 120f, 4f, 4f, 6f),
        new TurretSpec(CampaignTurret.Laser, 140f, 4f, 4f, 6f),
        new TurretSpec(CampaignTurret.RepairStation, 100f, 4f, 4f, 6f),
        new TurretSpec(CampaignTurret.Railgun, 80f, 5f, 5f, 7f),
        new TurretSpec(CampaignTurret.Frost, 120f, 4f, 4f, 6f),
    };

    private readonly float[] seconds;

    public CampaignTurret Kind { get; private set; }

    /// <summary>Level 1 health of a finished turret.</summary>
    public float Health { get; private set; }

    private TurretSpec(CampaignTurret kind,float health, float build, float toLevel2, float toLevel3)
    {
        Kind = kind;
        Health = health;
        seconds = new[] { build, toLevel2, toLevel3 };
    }

    public static TurretSpec For(CampaignTurret kind) { return All[(int)kind]; }

    /// <summary>Seconds to reach this level: 1 = build, 2 and 3 = upgrades.</summary>
    public float SecondsFor(int level)
    {
        CheckLevel(level);
        return seconds[level - 1];
    }

    /// <summary>Full health of a finished turret at this level.</summary>
    public float MaxHealth(int level)
    {
        CheckLevel(level);
        return Health * HealthFactor[level - 1];
    }

    private static void CheckLevel(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
    }
}
