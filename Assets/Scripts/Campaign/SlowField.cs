using UnityEngine;

/// <summary>Campaign only: sits on a Frost tower and slows the robots around it each frame. The rules are in <see cref="FrostSlow"/>.</summary>
public class SlowField : MonoBehaviour
{
    private Construction site;

    private void Update()
    {
        // TurretUpgrades adds it when the turret is placed
        if (site == null && !TryGetComponent(out site)) return;
        FrostSlow.Apply(site.Condition, transform.position, EnemyRegistry.All);
    }
}
