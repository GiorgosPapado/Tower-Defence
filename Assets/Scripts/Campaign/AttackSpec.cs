/// <summary>
/// Campaign only: the numbers of one enemy's turret attack. Plain C#. All numbers are starting values for tuning.
/// </summary>
public sealed class AttackSpec
{
    public const string RaiderName = "Raider";
    public const string SiegeName = "Siege walker";

    /// <summary>The boss uses the Siege attack on maps that say so (from Map4).</summary>
    public const string BossName = "Boss";

    public static readonly AttackSpec Raider = new AttackSpec(7f, 2f, 40f, 4f);

    public static readonly AttackSpec Siege = new AttackSpec(10f, 3f, 70f, 4f);

    /// <summary>How near a turret must be, on the ground plane, for a charge to start.</summary>
    public float Range { get; private set; }

    public float ChargeSeconds { get; private set; }

    public float Damage { get; private set; }

    /// <summary>Shortest time from one shot to the next; the charge is part of it.</summary>
    public float IntervalSeconds { get; private set; }

    public AttackSpec(float range, float chargeSeconds, float damage, float intervalSeconds)
    {
        Range = range;
        ChargeSeconds = chargeSeconds;
        Damage = damage;
        IntervalSeconds = intervalSeconds;
    }

    /// <summary>The attack of an enemy type, by its name in the map definition; null if it leaves turrets alone.</summary>
    public static AttackSpec For(string enemy, bool bossAttacks = false)
    {
        if (enemy == RaiderName) return Raider;
        if (enemy == SiegeName || (bossAttacks && enemy == BossName)) return Siege;
        return null;
    }
}
