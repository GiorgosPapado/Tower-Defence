using System;

/// <summary>
/// Campaign only: price and working numbers of the three turrets added in phase 4, by level. Health and build times
/// are in <see cref="TurretSpec"/>; upgrade prices and the level factors are TurretUpgrades'. All numbers are
/// starting values for tuning. A number a turret does not use is 0.
/// </summary>
public sealed class TurretStats
{
    private static readonly float[] NoneByLevel = { 0f, 0f, 0f };

    private static readonly TurretStats RailgunStats =
        new TurretStats(CampaignTurret.Railgun, "Railgun", 300, 14f, 160, 1f / 3f, NoneByLevel, NoneByLevel);

    private static readonly TurretStats RepairStats = new TurretStats(
        CampaignTurret.RepairStation, "Repair station", 150, 6f, 0, 0f, new[] { 5f, 7.5f, 11f }, NoneByLevel);

    // even level 3 stays below the Laser's 50% slow
    private static readonly TurretStats FrostStats = new TurretStats(
        CampaignTurret.Frost, "Frost tower", 175, 6f, 0, 0f, NoneByLevel, new[] { 0.35f, 0.40f, 0.45f });

    private readonly float baseRange;
    private readonly int baseDamage;
    private readonly float baseRate;
    private readonly float[] heal;
    private readonly float[] slow;

    public CampaignTurret Kind { get; private set; }
    public string Name { get; private set; }
    public int Price { get; private set; }

    private TurretStats(CampaignTurret kind, string name, int price, float range, int damage, float rate,
        float[] healByLevel, float[] slowByLevel)
    {
        Kind = kind;
        Name = name;
        Price = price;
        baseRange = range;
        baseDamage = damage;
        baseRate = rate;
        heal = healByLevel;
        slow = slowByLevel;
    }

    /// <summary>Stats of a new turret. The classic three keep theirs in the scene builder and are refused.</summary>
    public static TurretStats For(CampaignTurret kind)
    {
        switch (kind)
        {
            case CampaignTurret.Railgun: return RailgunStats;
            case CampaignTurret.RepairStation: return RepairStats;
            case CampaignTurret.Frost: return FrostStats;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "not a phase 4 turret");
        }
    }

    /// <summary>False for the two support turrets, whose Turret component stays off: they never aim or shoot.</summary>
    public static bool Fires(CampaignTurret kind) { return kind != CampaignTurret.RepairStation && kind != CampaignTurret.Frost; }

    public float Range(int level) { CheckLevel(level); return TurretUpgrades.Range(baseRange, level); }

    /// <summary>Damage of one shot, before armour.</summary>
    public float Damage(int level) { CheckLevel(level); return TurretUpgrades.Damage(baseDamage, level); }

    /// <summary>Shots per second.</summary>
    public float FireRate(int level) { CheckLevel(level); return TurretUpgrades.Rate(baseRate, level); }

    public float HealPerSecond(int level) { CheckLevel(level); return heal[level - 1]; }

    /// <summary>Share of speed taken away, 0 to 1.</summary>
    public float SlowPct(int level) { CheckLevel(level); return slow[level - 1]; }

    /// <summary>Price of the upgrade to level 2 or 3; 0 for any other level.</summary>
    public int UpgradeCost(int toLevel) { return TurretUpgrades.UpgradeCost(Price, toLevel); }

    private static void CheckLevel(int level)
    {
        if (level < 1 || level > TurretSpec.MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
    }
}
