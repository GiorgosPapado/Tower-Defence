using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// What the pointer shows on the board: a ghost of the chosen turret with its range ring, and a read-only panel for
/// an existing turret. The ghost is bare meshes: no Turret, no collider, nothing the simulation can see.
/// </summary>
public class BoardInspector : MonoBehaviour
{
    public BuildBar bar;
    public Toasts toasts;
    public LineRenderer ring;
    public Material ghostAllowed;
    public Material ghostDenied;
    public GameObject infoPanel;
    public TMP_Text infoTitle;
    public TMP_Text infoBody;

    private const int RingPoints = 72;
    private const float RingHeight = 0.55f;

    private readonly Dictionary<TurretBlueprint, GameObject> ghosts = new Dictionary<TurretBlueprint, GameObject>();
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private GameObject ghost;
    private Turret inspected;
    private Node inspectedPad;

    public GameObject Ghost { get { return ghost; } }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) Inspect(null);
        Node node = PointedNode();
        if (Input.GetMouseButtonDown(0) && node != null) Click(node);
        else if (Input.GetMouseButtonDown(0) && !OverUi()) Inspect(null);
        Preview(node);
    }

    private static bool OverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private Node PointedNode()
    {
        Camera cam = Camera.main;
        if (cam == null || OverUi() || Time.timeScale <= 0f || GameManager.gameEnded) return null;
        int count = Physics.RaycastNonAlloc(cam.ScreenPointToRay(Input.mousePosition), hits, 200f);
        for (int i = 0; i < count; i++)
            if (hits[i].collider.TryGetComponent(out Node node)) return node;
        return null;
    }

    // Building itself stays in Node.OnMouseDown; this only adds feedback.
    private void Click(Node node)
    {
        if (node.turret != null)
        {
            InspectPad(node);
            return;
        }
        Inspect(null);
        BuildManager build = BuildManager.instance;
        if (build.CanBuild && !build.HasMoney && toasts != null) toasts.NotEnoughMoney(build.Selected.cost);
    }

    public void Preview(Node node)
    {
        // a screenshot shows the board only: no ghost and no ring
        if (PhotoMode.Active)
        {
            if (ghost != null) ghost.SetActive(false);
            if (ring != null) ring.enabled = false;
            return;
        }
        BuildManager build = BuildManager.instance;
        TurretBlueprint chosen = build != null ? build.Selected : null;
        bool placing = node != null && node.turret == null && chosen != null;
        GameObject next = placing ? GhostFor(chosen) : null;
        if (ghost != next && ghost != null) ghost.SetActive(false);
        ghost = next;

        if (placing)
        {
            ghost.SetActive(true);
            ghost.transform.position = node.GetBuildPosition();
            Material look = build.HasMoney ? ghostAllowed : ghostDenied;
            foreach (MeshRenderer r in ghost.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = look;
            Ring(node.GetBuildPosition(), chosen.prefab.GetComponent<Turret>().range, build.HasMoney ? Theme.Teal : Theme.Danger);
        }
        else if (node != null && node.turret != null)
            Ring(node.turret.transform.position, node.turret.GetComponent<Turret>().range, Theme.Teal);
        else if (FollowPad() != null)
            Ring(inspected.transform.position, inspected.range, Theme.Gold);
        else if (ring != null)
            ring.enabled = false;
    }

    private void Ring(Vector3 centre, float radius, Color colour)
    {
        if (ring == null) return;
        ring.enabled = true;
        ring.startColor = ring.endColor = colour;
        ring.positionCount = RingPoints;
        for (int i = 0; i < RingPoints; i++)
        {
            float a = i * Mathf.PI * 2f / RingPoints;
            ring.SetPosition(i, new Vector3(centre.x + Mathf.Cos(a) * radius, RingHeight, centre.z + Mathf.Sin(a) * radius));
        }
    }

    private GameObject GhostFor(TurretBlueprint bp)
    {
        if (ghosts.TryGetValue(bp, out GameObject cached)) return cached;
        var root = new GameObject("Ghost " + bp.name);
        Transform source = bp.prefab.transform;
        foreach (MeshRenderer r in bp.prefab.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = r.GetComponent<MeshFilter>();
            // flat glow quads would show up as squares
            if (filter == null || r.name == "Glow") continue;
            var part = new GameObject(r.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root.transform, false);
            part.transform.SetPositionAndRotation(r.transform.position - source.position, r.transform.rotation);
            part.transform.localScale = r.transform.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var copy = part.GetComponent<MeshRenderer>();
            copy.forceMeshLod = r.forceMeshLod;
            copy.sharedMaterial = ghostAllowed;
            copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        root.SetActive(false);
        ghosts[bp] = root;
        return root;
    }

    // the UI is in English, so decimals use a point whatever the system locale is
    private static string Number(float value) { return value.ToString("0.##", CultureInfo.InvariantCulture); }

    /// <summary>Inspects the turret on a pad and keeps to that pad: an upgrade swaps the turret object.</summary>
    public void InspectPad(Node node)
    {
        Inspect(node.turret.GetComponent<Turret>());
        inspectedPad = node;
    }

    private Turret FollowPad()
    {
        if (inspectedPad != null)
        {
            inspected = inspectedPad.turret != null ? inspectedPad.turret.GetComponent<Turret>() : null;
            if (inspected == null) inspectedPad = null;   // sold: a later turret on this pad is not selected
        }
        return inspected;
    }

    public void Inspect(Turret turret)
    {
        inspected = turret;
        inspectedPad = null;
        if (infoPanel == null) return;
        infoPanel.SetActive(turret != null);
        if (turret == null) return;
        if (turret.useLaser)
        {
            infoTitle.text = "Laser turret";
            infoBody.text = "Continuous beam that slows its target\n\nRange  " + Number(turret.range)
                + "\nDamage per second  " + turret.damageOverTime + "\nSlow  " + Mathf.RoundToInt(turret.slowPct * 100f) + "%";
            return;
        }
        Bullet bullet = turret.bulletPrefab.GetComponent<Bullet>();
        bool splash = bullet.explosionRadius > 0f;
        infoTitle.text = splash ? "Missile turret" : "Standard turret";
        infoBody.text = (splash ? "Slow shells that damage a whole group" : "Fast, cheap single-target fire")
            + "\n\nRange  " + Number(turret.range) + "\nDamage per hit  " + bullet.damage + "\nShots per second  " + Number(turret.fireRate)
            + (splash ? "\nBlast radius  " + Number(bullet.explosionRadius) : "");
    }
}
