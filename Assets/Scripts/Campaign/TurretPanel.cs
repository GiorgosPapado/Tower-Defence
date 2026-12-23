using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Campaign only: click a built turret to upgrade it, sell it or change its targeting. The click is a raycast onto the
/// pad (Node.cs is unchanged); the actions go through <see cref="TurretUpgrades"/>. Esc, a right click or a click on
/// empty ground closes it.
/// </summary>
public class TurretPanel : MonoBehaviour
{
    public TurretUpgrades upgrades;
    public Toasts toasts;
    public GameObject root;
    public TMP_Text title, body, weakness;
    public Button upgradeButton, repairButton, targetButton, sellButton;
    public TMP_Text upgradeLabel, repairLabel, targetLabel, sellLabel;

    private readonly RaycastHit[] hits = new RaycastHit[16];
    /// <summary>Real seconds Sell stays off after the button stops being Cancel.</summary>
    private const float SellPause = 0.6f;

    private Node selected;
    private TurretCondition shown;   // what the button was last drawn for
    private bool shownBusy, sellBlocked;
    private float sellFrom;

    public Node Selected { get { return selected; } }
    public bool IsOpen { get { return selected != null; } }

    private static bool OverUi() { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); }

    /// <summary>The pad under a screen ray (the first Node it hits), or null.</summary>
    public Node NodeAt(Ray ray)
    {
        int count = Physics.RaycastNonAlloc(ray, hits, 200f);
        Node best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
            if (hits[i].distance < bestDistance && hits[i].collider.TryGetComponent(out Node node))
            {
                best = node;
                bestDistance = hits[i].distance;
            }
        return best;
    }

    /// <summary>Opens the panel for the turret on this pad; any other pad (or null) closes it.</summary>
    public void Select(Node node)
    {
        selected = node != null && upgrades != null && upgrades.Get(node) != null ? node : null;
        Refresh();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) selected = null;
        else if (Input.GetMouseButtonDown(0) && !OverUi() && Camera.main != null && Time.timeScale > 0f && !GameManager.gameEnded)
            Select(NodeAt(Camera.main.ScreenPointToRay(Input.mousePosition)));
        // a press that began on Cancel must be let go before Sell comes on
        if (sellBlocked && Time.unscaledTime >= sellFrom && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
            sellBlocked = false;
        Refresh();
    }

    public void Upgrade()
    {
        if (selected == null || GameManager.gameEnded) return;
        int cost = upgrades.NextCost(selected);
        if (cost == 0 || !upgrades.Get(selected).condition.CanAct) return;
        if (!upgrades.TryUpgrade(selected))
        {
            if (toasts != null) toasts.Show("Upgrading this turret costs $" + cost + ".", Theme.Danger);
            return;
        }
        PlayEffect();
        Refresh();
    }

    public void Repair()
    {
        if (selected == null || GameManager.gameEnded) return;
        int cost = upgrades.RepairCostOf(selected);
        if (cost > 0 && !upgrades.TryRepair(selected) && toasts != null)
            toasts.Show("Repairing this turret costs $" + cost + ".", Theme.Danger);
        Refresh();
    }

    public void Sell()
    {
        if (selected == null || GameManager.gameEnded) return;
        // while building or upgrading this button is Cancel
        if (upgrades.TryCancel(selected)) { Refresh(); return; }
        Refresh();   // sees a step that finished after the button was drawn
        if (sellBlocked) return;
        upgrades.Sell(selected);
        selected = null;
        Refresh();
    }

    public void CycleTarget()
    {
        if (selected == null) return;
        TurretUpgrades.Entry e = upgrades.Get(selected);
        if (e == null) return;
        upgrades.SetMode(selected, TurretUpgrades.NextMode(e.turret.GetComponent<Turret>().priority));
        Refresh();
    }

    private void PlayEffect()
    {
        VfxDirector fx = VfxDirector.Instance;
        if (fx == null || selected == null || selected.turret == null) return;
        Vector3 at = selected.turret.transform.position;
        fx.Sparks(at + Vector3.up * 0.5f, 18);
        fx.Flash(at + Vector3.up * 0.8f, 1);
    }

    private static string Number(float value) { return value.ToString("0.#", CultureInfo.InvariantCulture); }

    private static (string name, string value)[] Stats(TurretUpgrades.Track track, int level)
    {
        Turret t = track.levels[level - 1].GetComponent<Turret>();
        if (track.kind == CampaignTurret.RepairStation)
            return new[] { ("Heals/s", Number(TurretStats.For(track.kind).HealPerSecond(level))), ("Range", Number(t.range)) };
        if (track.kind == CampaignTurret.Frost)
            return new[] { ("Slows", Mathf.RoundToInt(TurretStats.For(track.kind).SlowPct(level) * 100f) + "%"), ("Range", Number(t.range)) };
        if (t.useLaser) return new[] { ("Damage/s", Number(t.damageOverTime)), ("Range", Number(t.range)) };
        return new[] { ("Damage", Number(t.bulletPrefab.GetComponent<Bullet>().damage)), ("Range", Number(t.range)),
            ("Shots/s", t.fireRate.ToString("0.##", CultureInfo.InvariantCulture)) };
    }

    // one short row per stat with fixed columns, so no line is long enough to wrap
    private static string Table(TurretUpgrades.Track track, int level)
    {
        bool next = level < TurretUpgrades.MaxLevel;
        var text = new StringBuilder("<pos=45%>Now<pos=72%>" + (next ? "Next" : "Top level"));
        (string name, string value)[] a = Stats(track, level);
        (string name, string value)[] b = next ? Stats(track, level + 1) : null;
        for (int i = 0; i < a.Length; i++)
        {
            text.Append('\n').Append(a[i].name).Append("<pos=45%>").Append(a[i].value);
            if (b != null) text.Append("<pos=72%>").Append(b[i].value);
        }
        return text.ToString();
    }

    private void Refresh()
    {
        TurretUpgrades.Entry e = selected != null ? upgrades.Get(selected) : null;
        if (e == null) selected = null;
        if (root != null && root.activeSelf != (e != null)) root.SetActive(e != null);
        if (e == null) { shown = null; return; }

        title.text = e.track.name + "  LV " + e.level;
        body.text = Table(e.track, e.level);

        weakness.text = TurretWeakness.For(e.track.kind);

        int cost = upgrades.NextCost(selected);
        TurretCondition c = e.condition;
        bool busy = !c.CanAct;
        BlockSellAfterCancel(c, busy);
        int left = Mathf.CeilToInt(c.SecondsLeft);
        body.text += "\nHealth<pos=45%>" + Mathf.CeilToInt(c.Health) + " / " + Mathf.CeilToInt(c.MaxHealth);
        int repair = c.RepairCost;
        repairLabel.text = c.IsRepairing ? "Repairing  " + Mathf.CeilToInt(c.RepairSecondsLeft) + " s"
            : repair > 0 ? "Repair  $" + repair + "  (" + TurretRules.RepairSeconds.ToString("0.#", CultureInfo.InvariantCulture) + " s)"
            : c.IsDamaged ? "Repair when built" : "No damage";
        repairButton.interactable = repair > 0 && PlayerStats.Money >= repair && !GameManager.gameEnded;
        upgradeLabel.text = c.State == TurretState.Building ? "Building  " + left + " s"
            : c.State == TurretState.Upgrading ? "Offline for " + left + " s"
            : cost > 0 ? "Upgrade  $" + cost + "  (offline " + c.Spec.SecondsFor(e.level + 1).ToString("0.#", CultureInfo.InvariantCulture) + " s)"
            : "Fully upgraded";
        upgradeButton.interactable = !busy && cost > 0 && PlayerStats.Money >= cost && !GameManager.gameEnded;
        bool aims = TurretStats.Fires(e.track.kind);
        targetButton.interactable = aims;
        targetLabel.text = aims ? "Target: " + TurretUpgrades.ModeName(e.turret.GetComponent<Turret>().priority)
            : e.track.kind == CampaignTurret.Frost ? "Slows all in range" : "Heals all in range";
        sellLabel.text = busy ? "Cancel  +$" + c.CancelValue : "Sell  +$" + c.SellValue;
        sellButton.interactable = busy || !sellBlocked;
    }

    // one button is Cancel and Sell: when Cancel turns into Sell, Sell waits, so a late or double click cannot sell
    private void BlockSellAfterCancel(TurretCondition c, bool busy)
    {
        if (busy || c != shown) sellBlocked = false;
        else if (shownBusy)
        {
            sellBlocked = true;
            sellFrom = Time.unscaledTime + SellPause;
        }
        shown = c;
        shownBusy = busy;
    }
}
