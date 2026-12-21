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

    /// <summary>Pays the price and opens the pad. False (and nothing paid) when it is open already or money is short.</summary>
    public bool TryUnlock()
    {
        if (!locked || PlayerStats.Money < price) return false;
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
            if (toasts != null) toasts.Show("Clearing this pad costs $" + price + ".", Theme.Danger);
        }
    }
}
