using System.Collections.Generic;
using UnityEngine;

/// <summary>Campaign only: sits on a Repair station and heals the turrets around it with game time. The rules are in <see cref="RepairHealing"/>.</summary>
public class RepairField : MonoBehaviour
{
    private Construction site;

    private void Update()
    {
        // TurretUpgrades adds it when the turret is placed
        if (site == null && !TryGetComponent(out site)) return;
        TurretUpgrades upgrades = TurretUpgrades.Current;
        if (upgrades == null) return;
        foreach (KeyValuePair<Node, TurretUpgrades.Entry> pair in upgrades.Turrets)
        {
            if (pair.Key == null || pair.Value.turret == null) continue;
            float distance = Vector3.Distance(transform.position, pair.Key.GetBuildPosition());
            RepairHealing.Heal(site.Condition, pair.Value.condition, distance, Time.deltaTime);
        }
    }
}
