using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A pad covered by rubble. Until it is paid for the pad's Node stays disabled, its collider is off and the rubble
/// object stands in as its "turret", so neither a click nor BuildManager.BuildTurretOn can build on it. Paying costs
/// exactly <see cref="price"/>. Node, BuildManager and PlayerStats are used as they are.
/// </summary>
public class LockedPad : MonoBehaviour
{
    public Node node;
    public int price;
    public TMP_Text priceLabel;

    private bool locked = true;

    public bool IsLocked { get { return locked; } }

    private void Awake()
    {
        Lock();
    }

    private void Lock()
    {
        locked = true;
        node.enabled = false;
        node.GetComponent<Collider>().enabled = false;
        node.turret = gameObject;   // occupied: BuildTurretOn refuses a pad that already has a turret
        if (priceLabel != null) priceLabel.text = "$" + price;
    }

    /// <summary>
    /// True while the first wave still waits for a turret and paying for this pad would leave too little for the cheapest
    /// one: nothing could then ever be built and the run would never start.
    /// </summary>
    public bool WouldStrand()
    {
        // a turret already on a pad (still building) can be cancelled for a full refund, so it strands nothing
        if (TurretUpgrades.Current != null && TurretUpgrades.Current.AnyTurret) return false;
        return FirstWaveGate.Current != null && FirstWaveGate.Current.Waiting && PlayerStats.Money - price < CheapestTurret();
    }

    private static int CheapestTurret()
    {
        TurretUpgrades upgrades = TurretUpgrades.Current;
        return upgrades != null ? upgrades.tracks.Min(t => t.baseCost) : 0;
    }

    /// <summary>
    /// Pays the price and opens the pad. False (and nothing paid) when it is open already, money is short or it would
    /// strand the run.
    /// </summary>
    public bool TryUnlock()
    {
        if (!locked || PlayerStats.Money < price || WouldStrand()) return false;
        PlayerStats.Money -= price;
        locked = false;
        node.turret = null;
        node.GetComponent<Collider>().enabled = true;
        node.enabled = true;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        gameObject.SetActive(false);   // the rubble goes
        return true;
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (GameManager.gameEnded || Time.timeScale <= 0f) return;
        if (!TryUnlock())
        {
            Toasts toasts = FindFirstObjectByType<Toasts>();
            if (toasts == null) return;
            toasts.Show(PlayerStats.Money >= price && WouldStrand()
                ? "Build a turret first: keep $" + CheapestTurret() + " for it."
                : "Clearing this pad costs $" + price + ".", Theme.Danger);
        }
    }
}
