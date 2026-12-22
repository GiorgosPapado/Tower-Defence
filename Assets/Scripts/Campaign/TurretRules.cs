using System;

/// <summary>
/// Campaign only: the money rules of turret health and construction. Plain C#. What the player gets back is rounded
/// down, what the player pays is rounded up. "Health fraction" is health over current maximum, 0 to 1.
/// </summary>
public static class TurretRules
{
    public const int SellPercent = 70;
    public const int SalvagePercent = 30;
    public const int RepairPercent = 40;
    public const float RepairSeconds = 3f;

    /// <summary>Guards the rounding against float error (e.g. 15.999999 or 16.000001 for an exact 16).</summary>
    private const double Slack = 1e-4;

    /// <summary>70% of everything spent, scaled by health.</summary>
    public static int SellValue(int spent, float healthFraction)
    {
        return Down(spent * SellPercent / 100.0 * Clamp(healthFraction));
    }

    /// <summary>What a destroyed turret gives back: 30% of everything spent.</summary>
    public static int Salvage(int spent) { return spent * SalvagePercent / 100; }

    /// <summary>Refund for cancelling an unfinished build or upgrade: that step's price, scaled by health.</summary>
    public static int CancelRefund(int stepCost, float healthFraction)
    {
        return Down(stepCost * (double)Clamp(healthFraction));
    }

    /// <summary>40% of everything spent, scaled by the share of health missing; 0 when unhurt.</summary>
    public static int RepairCost(int spent, float healthFraction)
    {
        double cost = spent * RepairPercent / 100.0 * (1.0 - Clamp(healthFraction));
        return Math.Max(0, (int)Math.Ceiling(cost - Slack));
    }

    /// <summary>
    /// Health left after one hit. A finished turret at full health always survives a single hit, with at least 1 health.
    /// </summary>
    public static float HealthAfterHit(float health, float maxHealth, float damage, bool finished)
    {
        if (damage <= 0f) return health;
        float left = health - damage;
        if (left > 0f) return left;
        return finished && health >= maxHealth ? Math.Min(1f, maxHealth) : 0f;
    }

    private static float Clamp(float fraction) { return Math.Max(0f, Math.Min(1f, fraction)); }

    private static int Down(double value) { return (int)Math.Floor(value + Slack); }
}
