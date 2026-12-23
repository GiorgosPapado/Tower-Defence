using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Campaign only: what a built turret has cost so far and what it can become. Building and upgrading take time (TurretCondition);
/// a finished upgrade swaps the pad's turret for the next level prefab (so Turret and Bullet stay as they are), selling refunds <see cref="SellPercent"/> percent of all
/// money spent on that pad's turret, and the targeting mode is the existing Turret.priority on the instance.
/// A turret is recorded when BuildManager raises TurretBuilt; BuildManager and Node are used as they are.
/// </summary>
public class TurretUpgrades : MonoBehaviour
{
    [Serializable]
    public class Track
    {
        public string name;
        /// <summary>Picks the health and build times (TurretSpec).</summary>
        public CampaignTurret kind;
        public int baseCost;
        /// <summary>Level 1 (the shop prefab), level 2, level 3.</summary>
        public GameObject[] levels;
    }

    /// <summary>One built turret: the track it follows and its construction state (level, money spent, timers).</summary>
    public sealed class Entry
    {
        public Track track;
        public TurretCondition condition;
        public GameObject turret;
        /// <summary>The level that works: the old one until an upgrade finishes.</summary>
        public int level { get { return condition.Level; } }
        public int spent { get { return condition.Spent; } }
    }

    public const int MaxLevel = 3;
    public const int SellPercent = 70;

    /// <summary>Percent of the base price paid to reach level 2 and level 3.</summary>
    private static readonly int[] UpgradePercent = { 0, 60, 90 };
    /// <summary>Damage and range factors by level; fire rate for bullet turrets. Level prefabs are built with these.</summary>
    private static readonly float[] DamageFactor = { 1f, 1.5f, 2.2f };
    private static readonly float[] RangeFactor = { 1f, 1.1f, 1.2f };
    private static readonly float[] RateFactor = { 1f, 1.1f, 1.25f };

    public static readonly TargetPriority[] Modes = { TargetPriority.Closest, TargetPriority.First, TargetPriority.Strongest };

    public Track[] tracks;
    /// <summary>Hidden template for the ring over a turret that is being built or upgraded.</summary>
    public ProgressRing ringTemplate;
    /// <summary>Hidden template for the health bar over a damaged turret.</summary>
    public TurretHealth healthTemplate;
    public Toasts toasts;

    /// <summary>Upgrades and sales of this run, for the tutorial and the play log.</summary>
    public int Upgrades { get; private set; }
    public int Sells { get; private set; }

    private readonly Dictionary<Node, Entry> entries = new Dictionary<Node, Entry>();

    public static TurretUpgrades Current { get; private set; }

    public static int UpgradeCost(int baseCost, int toLevel)
    {
        if (toLevel < 2 || toLevel > MaxLevel) return 0;
        return Mathf.RoundToInt(baseCost * UpgradePercent[toLevel - 1] / 100f);
    }

    public static int SellValue(int spent) { return spent * SellPercent / 100; }
    public static float Damage(int baseDamage, int level) { return Mathf.Round(baseDamage * DamageFactor[level - 1]); }
    public static float Range(float baseRange, int level) { return baseRange * RangeFactor[level - 1]; }
    public static float Rate(float baseRate, int level) { return baseRate * RateFactor[level - 1]; }

    public static string ModeName(TargetPriority p)
    {
        return p == TargetPriority.First ? "First" : p == TargetPriority.Strongest ? "Strongest"
            : p == TargetPriority.Last ? "Last" : "Closest";
    }

    private void Awake() { Current = this; }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void OnEnable() { GameEvents.TurretBuilt += OnBuilt; }
    private void OnDisable() { GameEvents.TurretBuilt -= OnBuilt; }

    private void OnBuilt(GameObject turret)
    {
        string built = turret.name.Replace("(Clone)", "").Trim();
        foreach (Track t in tracks)
        {
            if (t.levels[0].name != built) continue;
            foreach (Node node in FindObjectsByType<Node>(FindObjectsSortMode.None))
            {
                if (node.turret != turret) continue;
                var entry = new Entry { track = t, turret = turret,
                    condition = new TurretCondition(TurretSpec.For(t.kind), t.baseCost) };
                entries[node] = entry;
                turret.AddComponent<Construction>().Init(this, node, entry.condition);
                return;
            }
        }
    }

    /// <summary>The record of the turret standing on this pad, or null (empty pad, rubble, a turret built outside the rules).</summary>
    public Entry Get(Node node)
    {
        if (node == null || !entries.TryGetValue(node, out Entry e)) return null;
        if (node.turret != e.turret) { entries.Remove(node); return null; }
        return e;
    }

    /// <summary>Price of the next level, or 0 at the top level or on an empty pad.</summary>
    public int NextCost(Node node)
    {
        Entry e = Get(node);
        return e == null || e.level >= MaxLevel ? 0 : UpgradeCost(e.track.baseCost, e.level + 1);
    }

    /// <summary>Whether any turret stands on a pad, finished or not.</summary>
    public bool AnyTurret { get { return entries.Values.Any(e => e.turret != null); } }

    /// <summary>Whether any turret has been built completely.</summary>
    public bool AnyFinished { get { return entries.Values.Any(e => e.turret != null && e.condition.IsFinished); } }

    /// <summary>Moves the timers of the turret on this pad on by game time, and swaps in the next level when an upgrade ends.</summary>
    public void Advance(Node node, float seconds)
    {
        Entry e = Get(node);
        if (e == null) return;
        TurretTick done = e.condition.Tick(seconds);
        if (done == TurretTick.None) return;
        if ((done & TurretTick.Upgraded) != 0) Swap(node, e);
        else e.turret.GetComponent<Construction>().Apply();
    }

    private void Swap(Node node, Entry e)
    {
        GameObject old = e.turret;
        TargetPriority mode = old.GetComponent<Turret>().priority;
        Vector3 at = old.transform.position;
        old.SetActive(false);   // stops at once; Destroy only acts at the end of the frame
        Destroy(old);

        e.turret = Instantiate(e.track.levels[e.level - 1], at, Quaternion.identity);
        e.turret.GetComponent<Turret>().priority = mode;
        e.turret.AddComponent<Construction>().Init(this, node, e.condition);
        node.turret = e.turret;
    }

    /// <summary>Cancels the unfinished build or upgrade on this pad and pays the refund. A cancelled build frees the pad.</summary>
    public bool TryCancel(Node node)
    {
        Entry e = Get(node);
        if (e == null || !e.condition.TryCancel(out int refund)) return false;
        PlayerStats.Money += refund;
        if (e.condition.OnPad) e.turret.GetComponent<Construction>().Apply();
        else Remove(node, e);
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        return true;
    }

    private void Remove(Node node, Entry e)
    {
        e.turret.SetActive(false);
        Destroy(e.turret);
        node.turret = null;
        entries.Remove(node);
    }

    /// <summary>Pays for the next level and starts the upgrade, during which the turret does not fire. False, and nothing paid, at the top level or when money is short.</summary>
    public bool TryUpgrade(Node node)
    {
        Entry e = Get(node);
        if (e == null || e.level >= MaxLevel) return false;
        int cost = UpgradeCost(e.track.baseCost, e.level + 1);
        if (PlayerStats.Money < cost || !e.condition.TryStartUpgrade(cost)) return false;

        PlayerStats.Money -= cost;
        e.turret.GetComponent<Construction>().Apply();
        Upgrades++;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        return true;
    }

    /// <summary>Refund for selling the turret on this pad (0 on an empty pad).</summary>
    public int SellValueOf(Node node)
    {
        Entry e = Get(node);
        return e == null ? 0 : e.condition.SellValue;
    }

    /// <summary>Removes the turret and pays <see cref="SellPercent"/> percent of everything spent on it. The pad can be built on again.</summary>
    public bool Sell(Node node)
    {
        Entry e = Get(node);
        if (e == null) return false;
        PlayerStats.Money += e.condition.Sell();
        Remove(node, e);
        Sells++;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        return true;
    }

    /// <summary>Price of repairing the turret on this pad now; 0 when it cannot be repaired.</summary>
    public int RepairCostOf(Node node)
    {
        Entry e = Get(node);
        return e == null ? 0 : e.condition.RepairCost;
    }

    /// <summary>Pays for a repair, which arrives after a few seconds while the turret keeps firing. False, and nothing paid, when unhurt, unfinished, already repairing or money is short.</summary>
    public bool TryRepair(Node node)
    {
        int cost = RepairCostOf(node);
        if (cost == 0 || PlayerStats.Money < cost || !Get(node).condition.TryStartRepair()) return false;
        PlayerStats.Money -= cost;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        return true;
    }

    /// <summary>Damages the turret on this pad. A destroyed one frees the pad and pays its salvage.</summary>
    public TurretHit Hit(Node node, float amount)
    {
        Entry e = Get(node);
        if (e == null) return new TurretHit();
        TurretHit hit = e.condition.Damage(amount);
        Struck(node, hit);
        return hit;
    }

    /// <summary>Follows up a hit already applied to the condition (an attacker's shot).</summary>
    public void Struck(Node node, TurretHit hit)
    {
        Entry e = Get(node);
        if (e == null || !hit.Destroyed) return;
        Remove(node, e);
        PlayerStats.Money += hit.Salvage;
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
        if (toasts != null) toasts.Show(e.track.name + " turret destroyed. $" + hit.Salvage + " salvaged.", Theme.Danger);
    }

    /// <summary>Every recorded turret with its pad.</summary>
    public IEnumerable<KeyValuePair<Node, Entry>> Turrets { get { return entries; } }

    /// <summary>Sets the targeting mode; the turret uses it at its next retarget (it re-picks every 0.5 s).</summary>
    public bool SetMode(Node node, TargetPriority mode)
    {
        Entry e = Get(node);
        if (e == null) return false;
        e.turret.GetComponent<Turret>().priority = mode;
        return true;
    }

    public static TargetPriority NextMode(TargetPriority current)
    {
        int i = Array.IndexOf(Modes, current);
        return Modes[(i + 1) % Modes.Length];
    }
}
