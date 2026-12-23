using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Campaign only: sits on a robot that shoots turrets and runs its <see cref="AttackCycle"/> with game time. While it
/// charges, a line runs from the robot to its target and the target's pad flashes; killing the robot cancels the shot.
/// </summary>
[RequireComponent(typeof(Enemies))]
public class TurretAttacker : MonoBehaviour
{
    private const float PadHalf = MapDefinition.Cell * 0.46f;

    /// <summary>Enemy name in the map definition; picks the AttackSpec.</summary>
    public string enemyName;
    public Material warning;

    private Enemies enemy;
    private AttackCycle cycle;
    private LineRenderer aim, pad;
    private float blink;
    private readonly List<AttackCandidate> candidates = new List<AttackCandidate>();
    private readonly List<Node> nodes = new List<Node>();

    public AttackCycle Cycle { get { return cycle; } }
    public LineRenderer Aim { get { return aim; } }
    public LineRenderer PadFlash { get { return pad; } }

    private void Awake()
    {
        enemy = GetComponent<Enemies>();
        cycle = new AttackCycle(AttackSpec.For(enemyName));
    }

    private void Update()
    {
        TurretUpgrades upgrades = TurretUpgrades.Current;
        if (upgrades == null) return;
        if (enemy.IsDead || GameManager.gameEnded)
        {
            cycle.AttackerGone();
            Hide();
            return;
        }

        candidates.Clear();
        nodes.Clear();
        Vector3 at = transform.position;
        foreach (KeyValuePair<Node, TurretUpgrades.Entry> pair in upgrades.Turrets)
        {
            if (pair.Key == null || pair.Value.turret == null || pair.Key.turret != pair.Value.turret) continue;
            Vector3 to = pair.Key.GetBuildPosition() - at;
            to.y = 0f;
            candidates.Add(new AttackCandidate(pair.Value.condition, to.magnitude));
            nodes.Add(pair.Key);
        }

        AttackShot shot = cycle.Tick(Time.deltaTime, candidates);
        if (shot.Fired)
        {
            Node hit = NodeOf(shot.Target);
            if (hit != null)
            {
                Effect(hit.GetBuildPosition());
                upgrades.Struck(hit, shot.Hit);
            }
        }
        Show();
    }

    private Node NodeOf(TurretCondition turret)
    {
        for (int i = 0; i < candidates.Count; i++)
            if (candidates[i].Turret == turret) return nodes[i];
        return null;
    }

    private void Show()
    {
        Node target = cycle.IsCharging ? NodeOf(cycle.Target) : null;
        if (target == null)
        {
            Hide();
            return;
        }
        if (aim == null)
        {
            aim = Line("Aim line", 2, false, 0.14f);
            pad = Line("Pad flash", 4, true, 0.28f);
            blink = 0f;
        }
        Vector3 at = target.GetBuildPosition();
        aim.enabled = true;
        aim.SetPosition(0, transform.position + Vector3.up * 1f);
        aim.SetPosition(1, at + Vector3.up * 0.8f);
        // blinks faster as the shot gets near
        blink += Time.deltaTime * Mathf.Lerp(3f, 9f, cycle.ChargeProgress);
        pad.enabled = blink % 1f < 0.6f;
        for (int i = 0; i < 4; i++)
            pad.SetPosition(i, new Vector3(at.x + (i == 1 || i == 2 ? PadHalf : -PadHalf), at.y + 0.1f,
                at.z + (i >= 2 ? PadHalf : -PadHalf)));
    }

    // not a child of the robot, so its wreck never copies the lines
    private LineRenderer Line(string label, int points, bool loop, float width)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.sharedMaterial = warning;
        line.useWorldSpace = true;
        line.loop = loop;
        line.positionCount = points;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    private static void Effect(Vector3 at)
    {
        VfxDirector fx = VfxDirector.Instance;
        if (fx == null) return;
        fx.Sparks(at + Vector3.up * 0.6f, 24);
        fx.Flash(at + Vector3.up * 0.9f, 1);
    }

    private void Hide()
    {
        if (aim != null) aim.enabled = false;
        if (pad != null) pad.enabled = false;
    }

    private void OnDisable()
    {
        if (cycle != null) cycle.AttackerGone();
        Hide();
        if (aim != null) Destroy(aim.gameObject);
        if (pad != null) Destroy(pad.gameObject);
        aim = pad = null;
    }
}
