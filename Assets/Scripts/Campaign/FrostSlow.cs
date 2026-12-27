using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Campaign only: the Frost tower's slow. Enemies holds one slow at a time and the last call wins, so the tower only
/// calls it when the slow now in effect (read from the speed) is not stronger than its own. A Laser's stronger slow is
/// left alone in either update order. Call every frame.
/// </summary>
public static class FrostSlow
{
    private const float Tolerance = 1e-4f;

    /// <summary>
    /// Whether to apply a slow of <paramref name="pct"/>. True also for an equal slow, which must be refreshed
    /// before it runs out.
    /// </summary>
    public static bool Applies(float startSpeed, float speed, float pct)
    {
        return pct > 0f && speed >= startSpeed * (1f - pct - Tolerance);
    }

    /// <summary>
    /// Slows every live enemy in range of a working Frost tower; nothing while it is being built or upgraded.
    /// Range is measured as for targeting (TargetSelector). Returns how many this tower slowed.
    /// </summary>
    public static int Apply(TurretCondition tower, Vector3 from, IReadOnlyList<Enemies> enemies)
    {
        if (tower == null || !tower.CanAct || tower.Spec.Kind != CampaignTurret.Frost) return 0;
        TurretStats stats = TurretStats.For(CampaignTurret.Frost);
        float range = stats.Range(tower.Level);
        float pct = stats.SlowPct(tower.Level);
        int slowed = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemies e = enemies[i];
            if (e == null || e.IsDead) continue;
            if ((e.transform.position - from).sqrMagnitude > range * range) continue;
            if (!Applies(e.startSpeed, e.speed, pct)) continue;
            e.Slow(pct);
            slowed++;
        }
        return slowed;
    }
}
