/// <summary>
/// Campaign only: the Repair station's healing. A working station (not being built or upgraded) heals other finished
/// turrets within its range. It does not heal itself; several stations on one turret add up.
/// </summary>
public static class RepairHealing
{
    /// <summary>
    /// Heals <paramref name="target"/> for <paramref name="deltaTime"/> seconds of game time and returns the health
    /// gained. <paramref name="distance"/> is between the two turrets, in world units.
    /// </summary>
    public static float Heal(TurretCondition station, TurretCondition target, float distance, float deltaTime)
    {
        if (station == null || target == null || station == target) return 0f;
        if (!station.CanAct || station.Spec.Kind != CampaignTurret.RepairStation) return 0f;
        TurretStats stats = TurretStats.For(CampaignTurret.RepairStation);
        if (distance > stats.Range(station.Level) || deltaTime <= 0f) return 0f;
        // TurretCondition.Heal gives unfinished and lost turrets nothing and stops at full health
        return target.Heal(stats.HealPerSecond(station.Level) * deltaTime);
    }
}
