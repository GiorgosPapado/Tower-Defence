using System.Globalization;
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
    public TMP_Text title, body;
    public Button upgradeButton, targetButton, sellButton;
    public TMP_Text upgradeLabel, targetLabel, sellLabel;

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private Node selected;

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
        Refresh();
    }

    public void Upgrade()
    {
        if (selected == null || GameManager.gameEnded) return;
        int cost = upgrades.NextCost(selected);
        if (cost == 0) return;
        if (!upgrades.TryUpgrade(selected))
        {
            if (toasts != null) toasts.Show("Upgrading this turret costs $" + cost + ".", Theme.Danger);
            return;
        }
        PlayEffect();
        Refresh();
    }

    public void Sell()
    {
        if (selected == null || GameManager.gameEnded) return;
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

    private static string Stats(GameObject prefab)
    {
        Turret t = prefab.GetComponent<Turret>();
        if (t.useLaser) return "Damage/s " + t.damageOverTime + "   Range " + Number(t.range);
        return "Damage " + t.bulletPrefab.GetComponent<Bullet>().damage + "   Range " + Number(t.range)
            + "   Shots/s " + Number(t.fireRate);
    }

    private void Refresh()
    {
        TurretUpgrades.Entry e = selected != null ? upgrades.Get(selected) : null;
        if (e == null) selected = null;
        if (root != null && root.activeSelf != (e != null)) root.SetActive(e != null);
        if (e == null) return;

        title.text = e.track.name + "  LV " + e.level;
        string next = e.level < TurretUpgrades.MaxLevel ? "\nNext   " + Stats(e.track.levels[e.level]) : "\nTop level";
        body.text = "Now    " + Stats(e.turret) + next;

        int cost = upgrades.NextCost(selected);
        upgradeLabel.text = cost > 0 ? "Upgrade  $" + cost : "Fully upgraded";
        upgradeButton.interactable = cost > 0 && PlayerStats.Money >= cost && !GameManager.gameEnded;
        targetLabel.text = "Target: " + TurretUpgrades.ModeName(e.turret.GetComponent<Turret>().priority);
        sellLabel.text = "Sell  +$" + TurretUpgrades.SellValue(e.spent);
    }
}
