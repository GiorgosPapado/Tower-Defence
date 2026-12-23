using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Campaign only: runs the wave die. It rolls when a dice wave starts, shows the result a full wave ahead with its one paid
/// reroll, pays and repairs on a Supply drop, and hands each spawning robot the modifier of its wave.
/// The rules are in <see cref="WaveDice"/> and <see cref="WaveModifier"/>.
/// </summary>
public class DicePanel : MonoBehaviour
{
    private const float TumbleSeconds = 0.8f;

    /// <summary>Test and balance settings, read by the scene being loaded: no dice, a fixed run seed, or one face on every throw.</summary>
    public static bool Off;
    public static int? FixedSeed;
    public static DiceFace? ForcedFace;

    public static void ResetTestSettings()
    {
        Off = false;
        FixedSeed = null;
        ForcedFace = null;
    }

    public static DicePanel Current { get; private set; }

    public WaveSpawner spawner;
    public TurretUpgrades upgrades;
    public Toasts toasts;
    public GameObject root;
    public Image die;
    /// <summary>Die faces 1 to 6.</summary>
    public Sprite[] faces;
    public TMP_Text title, body;
    public Button rerollButton, keepButton;

    /// <summary>The seed of this run, shown on the end cards.</summary>
    public int Seed { get; private set; }

    /// <summary>Null until the first wave, and for good when the dice are off.</summary>
    public WaveDice Dice { get; private set; }

    /// <summary>Every result handed out, rerolls included, as "wave:Face".</summary>
    public readonly List<string> History = new List<string>();

    private bool kept;
    private float tumble;

    private void Awake()
    {
        Current = this;
        Seed = FixedSeed ?? (Guid.NewGuid().GetHashCode() & int.MaxValue) % 1000000;
        if (root != null) root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void OnEnable() { GameEvents.WaveStarted += OnWave; }
    private void OnDisable() { GameEvents.WaveStarted -= OnWave; }

    // raised by the spawner before its first robot of the wave
    private void OnWave(int rounds)
    {
        if (Off || spawner == null) return;
        if (Dice == null)
            Dice = ForcedFace.HasValue ? WaveDice.Forced(ForcedFace.Value, spawner.TotalWaves)
                : new WaveDice(new RunRandom(Seed), spawner.TotalWaves);
        DiceRoll roll = Dice.StartWave(spawner.WaveNumber);
        if (roll != null) HandOut(roll);
        Show();
    }

    /// <summary>Changes a robot of the wave now spawning; called once, as it appears.</summary>
    public void Apply(Enemies robot)
    {
        if (Dice != null) WaveEffect.Apply(robot, Dice.ModifierFor(spawner.WaveNumber));
    }

    /// <summary>The Reroll button.</summary>
    public void Reroll()
    {
        if (Dice == null || GameManager.gameEnded || !Dice.TryReroll(PlayerStats.Money, out DiceRoll roll)) return;
        PlayerStats.Money -= WaveDice.RerollCost;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        HandOut(roll);
        Show();
    }

    /// <summary>The Keep button: only puts the choice away; the reroll is lost when the wave starts anyway.</summary>
    public void Keep()
    {
        kept = true;
        Show();
    }

    private void HandOut(DiceRoll roll)
    {
        History.Add(roll.AffectedWave + ":" + roll.Face);
        kept = false;
        tumble = TumbleSeconds;
        WaveModifier m = roll.Modifier;
        if (m.SupplyMoney > 0)
        {
            PlayerStats.Money += m.SupplyMoney;
            GameEvents.RaiseMoneyChanged(PlayerStats.Money);
            if (toasts != null) toasts.Show("Supply drop: +$" + m.SupplyMoney, Theme.Gold);
        }
        if (m.RepairsTurrets && upgrades != null)
            foreach (KeyValuePair<Node, TurretUpgrades.Entry> pair in upgrades.Turrets)
                pair.Value.condition.RepairFull();
    }

    public static string Name(DiceFace face)
    {
        return face == DiceFace.ShortCircuit ? "Short circuit" : face == DiceFace.SupplyDrop ? "Supply drop" : face.ToString();
    }

    public static string Describe(DiceFace face)
    {
        switch (face)
        {
            case DiceFace.Overdrive: return "Robots 25% faster.\nKills pay 25% more.";
            case DiceFace.Hardened: return "Robot armour +" + WaveModifier.For(face).ArmorBonus + ".\nKills pay 25% more.";
            case DiceFace.Regeneration: return "Robots heal 3% a second.\nKills pay 25% more.";
            case DiceFace.ShortCircuit: return "Special powers off.\nRobots 10% slower.";
            case DiceFace.Rust: return "Armour gone.\nRobots have 10% less health.";
            default: return "$" + WaveModifier.For(face).SupplyMoney + " now, turrets repaired.\nThe wave is normal.";
        }
    }

    private void Update()
    {
        if (tumble > 0f) tumble -= Time.unscaledDeltaTime;
        Show();
    }

    private void Show()
    {
        if (root == null) return;
        DiceRoll roll = null;
        if (Dice != null && !GameManager.gameEnded) roll = Dice.Pending ?? Dice.RollFor(spawner.WaveNumber);
        if (root.activeSelf != (roll != null)) root.SetActive(roll != null);
        if (roll == null) return;

        // the tumble is for show only: the result is already decided
        int face = tumble > 0f ? (int)(tumble * 14f) % RunRandom.Faces : (int)roll.Face - 1;
        die.sprite = faces[face];
        die.color = WaveModifier.IsBad(roll.Face) ? Theme.Danger : Theme.Teal;
        bool now = roll.AffectedWave <= spawner.WaveNumber;
        string heading = (now ? "This wave" : "Wave " + roll.AffectedWave) + "\n" + Name(roll.Face);
        if (title.text != heading) title.text = heading;
        string text = Describe(roll.Face);
        if (body.text != text) body.text = text;

        bool choice = Dice.Pending == roll && !kept && !roll.Rerolled && roll.Face != DiceFace.SupplyDrop;
        rerollButton.gameObject.SetActive(choice);
        keepButton.gameObject.SetActive(choice);
        if (choice) rerollButton.interactable = Dice.CanReroll(PlayerStats.Money);
    }
}
