using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The three turret cards: selected and unaffordable states, hotkeys 1/2/3, Esc or right-click to cancel. Selection
/// lives in BuildManager; this only reads it and calls the Shop.
/// </summary>
public class BuildBar : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public Image frame;
        public CanvasGroup body;
        public Image icon;
        public TMP_Text cost;
    }

    public Shop shop;
    public Toasts toasts;
    public Card[] cards;   // Standard, Missile, Laser

    private static readonly KeyCode[] Keys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3 };

    public TurretBlueprint Blueprint(int index)
    {
        return index == 0 ? shop.standardTurret : index == 1 ? shop.missileLauncher : shop.LaserLauncher;
    }

    /// <summary>Selects a turret; also wired to the card buttons.</summary>
    public void Select(int index)
    {
        if (GameManager.gameEnded || Time.timeScale <= 0f) return;
        if (index == 0) shop.SelectStandardTurret();
        else if (index == 1) shop.SelectAnotherTurret();
        else shop.SelectLaserTurret();
        if (PlayerStats.Money < Blueprint(index).cost && toasts != null) toasts.NotEnoughMoney(Blueprint(index).cost);
    }

    public void Cancel()
    {
        if (BuildManager.instance != null) BuildManager.instance.SelectTurretToBuild(null);
    }

    private void Update()
    {
        for (int i = 0; i < Keys.Length; i++)
            if (Input.GetKeyDown(Keys[i])) Select(i);
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) Cancel();
        Refresh();
    }

    private void Refresh()
    {
        BuildManager build = BuildManager.instance;
        if (build == null || shop == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            TurretBlueprint bp = Blueprint(i);
            bool selected = build.Selected == bp;
            bool affordable = PlayerStats.Money >= bp.cost;
            cards[i].frame.color = selected ? Theme.Gold : Theme.Line;
            cards[i].body.alpha = affordable ? 1f : 0.45f;
            cards[i].cost.color = affordable ? Theme.Gold : Theme.Danger;
        }
    }
}
