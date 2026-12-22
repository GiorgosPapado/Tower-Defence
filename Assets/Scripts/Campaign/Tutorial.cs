using TMPro;
using UnityEngine;

/// <summary>
/// Campaign only: three tips, each gone once the player has done it (place a turret, upgrade one, call a wave early).
/// Finished or skipped once, it stays away (PlayerPrefs).
/// </summary>
public class Tutorial : MonoBehaviour
{
    public const string DoneKey = "tutorialDone";

    public enum Step { Place, Upgrade, CallEarly, Done }

    public TurretUpgrades upgrades;
    public WaveCallBonus bonus;
    public GameObject root;
    public TMP_Text text;

    private bool placed;

    public Step Current { get; private set; }

    private void Awake()
    {
        Current = PlayerPrefs.GetInt(DoneKey, 0) == 1 ? Step.Done : Step.Place;
        Show();
    }

    private void OnEnable() { GameEvents.TurretBuilt += OnBuilt; }
    private void OnDisable() { GameEvents.TurretBuilt -= OnBuilt; }

    private void OnBuilt(GameObject turret) { placed = true; }

    public void Skip() { Finish(); }

    private void Update()
    {
        if (Current != Step.Done)
        {
            if (Current == Step.Place && placed) Current = Step.Upgrade;
            if (Current == Step.Upgrade && upgrades.Upgrades > 0) Current = Step.CallEarly;
            if (Current == Step.CallEarly && bonus.Calls > 0) Finish();
        }
        Show();
    }

    private void Finish()
    {
        Current = Step.Done;
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        Show();
    }

    private void Show()
    {
        bool visible = Current != Step.Done && !GameManager.gameEnded;
        if (root.activeSelf != visible) root.SetActive(visible);
        if (!visible) return;
        string line = Current == Step.Place ? "1/3  Pick a turret below and click a pad. The first wave waits for you."
            : Current == Step.Upgrade ? "2/3  Click your turret to upgrade it, once you can afford it."
            : "3/3  Press Next wave during the countdown for bonus credits.";
        if (text.text != line) text.text = line;
    }
}
