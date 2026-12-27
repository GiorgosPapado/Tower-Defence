using UnityEngine;

/// <summary>
/// Campaign only: one card per turret the map offers, keys 1 up to the number of cards, Esc or right-click to cancel.
/// The same behaviour as the classic BuildBar, which is fixed to three turrets.
/// </summary>
public class CampaignBuildBar : MonoBehaviour
{
    public CampaignShop shop;
    public Toasts toasts;
    public BuildBar.Card[] cards;   // in the order of shop.items

    /// <summary>Selects a turret; also wired to the card buttons.</summary>
    public void Select(int index)
    {
        if (GameManager.gameEnded || Time.timeScale <= 0f) return;
        TurretBlueprint chosen = shop.items[index].blueprint;
        BuildManager.instance.SelectTurretToBuild(chosen);
        if (PlayerStats.Money < chosen.cost && toasts != null) toasts.NotEnoughMoney(chosen.cost);
    }

    public void Cancel()
    {
        if (BuildManager.instance != null) BuildManager.instance.SelectTurretToBuild(null);
    }

    private void Update()
    {
        for (int i = 0; i < cards.Length; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(i);
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) Cancel();
        Refresh();
    }

    private void Refresh()
    {
        BuildManager build = BuildManager.instance;
        if (build == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            TurretBlueprint blueprint = shop.items[i].blueprint;
            bool affordable = PlayerStats.Money >= blueprint.cost;
            cards[i].frame.color = build.Selected == blueprint ? Theme.Gold : Theme.Line;
            cards[i].body.alpha = affordable ? 1f : 0.45f;
            cards[i].cost.color = affordable ? Theme.Gold : Theme.Danger;
        }
    }
}
