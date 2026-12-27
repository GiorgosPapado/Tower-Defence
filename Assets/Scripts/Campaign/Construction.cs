using UnityEngine;

/// <summary>
/// Campaign only: sits on a built turret and runs its <see cref="TurretCondition"/> with game time, so timers stop on
/// pause and follow game speed. While the turret is being built or upgraded its Turret component is off (no firing,
/// no slowing), the beam is hidden, the model is dimmed and a ring shows the time left. Turret itself is unchanged.
/// </summary>
public class Construction : MonoBehaviour
{
    private const float Dim = 0.45f;
    private static readonly string[] Colours = { "_BaseColor", "_Color" };

    private TurretUpgrades upgrades;
    private Node node;
    private TurretCondition condition;
    private ProgressRing ring;
    private TurretHealth bar;
    private bool dimmed;

    public TurretCondition Condition { get { return condition; } }
    public ProgressRing Ring { get { return ring; } }
    public TurretHealth Bar { get { return bar; } }

    public void Init(TurretUpgrades owner, Node pad, TurretCondition state)
    {
        upgrades = owner;
        node = pad;
        condition = state;
        Apply();
    }

    private void Update()
    {
        if (upgrades == null) return;
        upgrades.Advance(node, Time.deltaTime);
        if (!isActiveAndEnabled) return;   // a finished upgrade replaced this turret; the new one has its own bar
        ShowHealth();
    }

    // the bar is there only while the turret is damaged
    private void ShowHealth()
    {
        if (!condition.IsDamaged) RemoveBar();
        else if (bar == null && upgrades.healthTemplate != null)
        {
            bar = Instantiate(upgrades.healthTemplate, upgrades.healthTemplate.transform.parent);
            bar.transform.SetSiblingIndex(0);
            bar.Follow(node.GetBuildPosition() + Vector3.up * 3f, condition);
            bar.gameObject.SetActive(true);
        }
    }

    private void RemoveBar()
    {
        if (bar == null) return;
        bar.gameObject.SetActive(false);
        Destroy(bar.gameObject);
        bar = null;
    }

    /// <summary>Makes the turret match its state.</summary>
    public void Apply()
    {
        bool act = condition.CanAct;
        Turret turret = GetComponent<Turret>();
        turret.enabled = act && TurretStats.Fires(condition.Spec.Kind);
        if (!act && turret.lineRenderer != null) turret.lineRenderer.enabled = false;
        SetDimmed(!act);
        ShowHealth();

        if (!act && ring == null && upgrades.ringTemplate != null)
        {
            ring = Instantiate(upgrades.ringTemplate, upgrades.ringTemplate.transform.parent);
            ring.transform.SetSiblingIndex(0);
            ring.Follow(node.GetBuildPosition() + Vector3.up * 2f, condition);
            ring.gameObject.SetActive(true);
        }
        else if (act) RemoveRing();
    }

    private void SetDimmed(bool value)
    {
        if (dimmed == value) return;
        dimmed = value;
        var block = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                block.Clear();
                if (value && materials[i] != null)
                    foreach (string name in Colours)
                        if (materials[i].HasProperty(name))
                        {
                            Color c = materials[i].GetColor(name);
                            block.SetColor(name, new Color(c.r * Dim, c.g * Dim, c.b * Dim, c.a));
                        }
                r.SetPropertyBlock(value ? block : null, i);
            }
        }
    }

    private void RemoveRing()
    {
        if (ring == null) return;
        ring.gameObject.SetActive(false);
        Destroy(ring.gameObject);
        ring = null;
    }

    // a sold, cancelled, destroyed or upgraded turret takes its ring and bar with it
    private void OnDisable()
    {
        RemoveRing();
        RemoveBar();
    }
}
