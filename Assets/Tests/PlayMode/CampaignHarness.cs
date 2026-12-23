using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays a campaign scene headless on the fixed-step clock with a scripted build order (no AI): the same BuildManager
/// path a click uses. Orders run in sequence, each as soon as it is affordable (and not before its wave has started).
/// Enemy health jitters by the seed like the classic fingerprint cases, so a result holds for that seed.
/// </summary>
public static class CampaignHarness
{
    public sealed class Order
    {
        public char kind;       // S standard, M missile, L laser, H repair station, R railgun, F frost, U clear a locked pad, G upgrade one level
        public int pad;         // index in the definition's pad list
        public int afterWave;   // do not run before this many waves have started
        public override string ToString() { return kind + "@" + pad + (afterWave > 0 ? "/w" + afterWave : ""); }
    }

    public sealed class Outcome
    {
        public bool win, hitCap;
        public int lives, wavesReached, spent, leaks, kills, ordersDone;
        public float seconds;
        public string trace = "";   // lives and money at the start of each wave
        public int[] built = new int[TurretKeys.Length];   // in CampaignTurret order
        public int upgrades;
        /// <summary>The die results of the run, "wave:Face".</summary>
        public string dice = "";
        public int seed;
        public override string ToString()
        {
            return "win=" + win + " lives=" + lives + " wave=" + wavesReached + " spent=" + spent + " leaks=" + leaks
                + " kills=" + kills + " built=[" + string.Join(",", built) + "] upgrades=" + upgrades + " orders=" + ordersDone + " t=" + seconds.ToString("F0")
                + " dice[" + dice + "]" + (hitCap ? " CAP" : "") + " trace[" + trace + "]";
        }
    }

    public sealed class Options
    {
        public float jitter = 0.05f;
        public float cap = 900f;
        /// <summary>Replaces the scene's waves before the first one starts (variant isolation tests).</summary>
        public Func<WaveSpawner, WaveDefinition[]> waves;
        /// <summary>Overrides the start money when above zero.</summary>
        public int money;
        /// <summary>Above zero: total spending is capped; an order that would pass the cap (or whose pad stayed empty) is skipped.</summary>
        public int budget;
        /// <summary>Dice are off unless a run seed or a forced face is given.</summary>
        public int? diceSeed;
        /// <summary>Every throw shows this face.</summary>
        public DiceFace? face;
        /// <summary>Offers all six turrets, whatever the map lists.</summary>
        public bool allTurrets;
        /// <summary>Holds the spawner back this many frames once the first turret is finished, so a result is not tied to one exact frame.</summary>
        public int spawnHoldFrames;
        /// <summary>Multiplies every enemy's health, on top of the seed's jitter.</summary>
        public float health = 1f;
    }

    /// <summary>Order letters in CampaignTurret order.</summary>
    private const string TurretKeys = "SMLHRF";

    private static int budgetCap;

    public static Order S(int pad, int after = 0) { return new Order { kind = 'S', pad = pad, afterWave = after }; }
    public static Order M(int pad, int after = 0) { return new Order { kind = 'M', pad = pad, afterWave = after }; }
    public static Order L(int pad, int after = 0) { return new Order { kind = 'L', pad = pad, afterWave = after }; }
    public static Order H(int pad, int after = 0) { return new Order { kind = 'H', pad = pad, afterWave = after }; }
    public static Order R(int pad, int after = 0) { return new Order { kind = 'R', pad = pad, afterWave = after }; }
    public static Order F(int pad, int after = 0) { return new Order { kind = 'F', pad = pad, afterWave = after }; }
    public static Order U(int pad, int after = 0) { return new Order { kind = 'U', pad = pad, afterWave = after }; }
    public static Order G(int pad, int after = 0) { return new Order { kind = 'G', pad = pad, afterWave = after }; }   // upgrade one level

    public static void Restore()
    {
        SimClock.ForceRestore();
        DicePanel.ResetTestSettings();
        Difficulty.Reset();
        Time.timeScale = 1f;
    }

    public static IEnumerator Play(string scene, int seed, IList<Order> orders, Options options, Action<Outcome> done)
    {
        options = options ?? new Options();
        var outcome = new Outcome();
        int leaks = 0, kills = 0;
        Action<Enemies> onLeak = e => leaks++, onKill = e => kills++;
        GameEvents.EnemyLeaked += onLeak;
        GameEvents.EnemyKilled += onKill;
        Action<int> onWave = n => outcome.trace += " w" + n + ":" + PlayerStats.Lives + "L$" + PlayerStats.Money;
        GameEvents.WaveStarted += onWave;
        try
        {
            Difficulty.HealthMultiplier = (1f + Difficulty.RelativeJitterFromSeed(seed, options.jitter)) * options.health;
            DicePanel.Off = options.diceSeed == null && options.face == null;
            DicePanel.FixedSeed = options.diceSeed;
            DicePanel.ForcedFace = options.face;
            SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);   // no game time passes until the scene is ready
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            yield return null;

            var spawner = UnityEngine.Object.FindFirstObjectByType<WaveSpawner>();
            if (options.waves != null) spawner.waves = options.waves(spawner);
            if (options.money > 0) { PlayerStats.Money = options.money; GameEvents.RaiseMoneyChanged(PlayerStats.Money); }
            if (options.allTurrets) OfferAll();
            CampaignShop shop = UnityEngine.Object.FindFirstObjectByType<CampaignShop>();
            Dictionary<string, Node> pads = UnityEngine.Object.FindObjectsByType<Node>(FindObjectsSortMode.None)
                .ToDictionary(n => n.name);
            LockedPad[] rubble = UnityEngine.Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None);

            budgetCap = options.budget;
            Time.timeScale = SimClock.DefaultTimeScale;
            int next = 0;
            int hold = options.spawnHoldFrames;
            while (!GameManager.gameEnded && outcome.seconds < options.cap)
            {
                while (next < orders.Count && Run(orders[next], spawner, shop, pads, rubble, outcome)) next++;
                if (hold >= 0 && (FirstWaveGate.Current == null || !FirstWaveGate.Current.Waiting)) spawner.enabled = hold-- == 0;
                outcome.seconds += Time.deltaTime;
                yield return null;
            }
            outcome.ordersDone = next;
            if (DicePanel.Current != null)
            {
                outcome.dice = string.Join(" ", DicePanel.Current.History);
                outcome.seed = DicePanel.Current.Seed;
            }
            outcome.hitCap = !GameManager.gameEnded;
            outcome.lives = Mathf.Max(0, PlayerStats.Lives);
            outcome.wavesReached = spawner.WaveNumber;
            outcome.win = !outcome.hitCap && PlayerStats.Lives > 0;
        }
        finally
        {
            GameEvents.EnemyLeaked -= onLeak;
            GameEvents.EnemyKilled -= onKill;
            GameEvents.WaveStarted -= onWave;
            budgetCap = 0;
            DicePanel.ResetTestSettings();
            SimClock.End();
            Difficulty.Reset();
        }
        outcome.leaks = leaks;
        outcome.kills = kills;
        done(outcome);
    }

    /// <summary>Adds the turrets the loaded map does not list to its shop and upgrade tracks, from the shared prefabs.</summary>
    public static void OfferAll()
    {
        CampaignShop shop = UnityEngine.Object.FindFirstObjectByType<CampaignShop>();
        TurretUpgrades upgrades = TurretUpgrades.Current;
        foreach (CampaignTurret kind in Enum.GetValues(typeof(CampaignTurret)))
        {
            if (shop.Blueprint(kind) != null) continue;
            GameObject[] levels = Enumerable.Range(1, TurretUpgrades.MaxLevel).Select(l => Prefab(kind, l)).ToArray();
            if (levels[0] == null) continue;
            TurretStats stats = TurretStats.For(kind);
            var blueprint = new GameObject(stats.Name).AddComponent<TurretBlueprint>();
            blueprint.prefab = levels[0];
            blueprint.cost = stats.Price;
            shop.items = shop.items.Append(new CampaignShop.Item { kind = kind, blueprint = blueprint }).ToArray();
            upgrades.tracks = upgrades.tracks.Append(new TurretUpgrades.Track { name = stats.Name, kind = kind, baseCost = stats.Price,
                levels = levels }).ToArray();
        }
    }

    /// <summary>A phase 4 turret's prefab at one level.</summary>
    public static GameObject Prefab(CampaignTurret kind, int level)
    {
        string name = kind == CampaignTurret.RepairStation ? "RepairTurret" : kind + "Turret";
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            MapDefinition.SharedFolder + "/Prefabs/" + name + (level > 1 ? "_L" + level : "") + ".prefab");
    }

    private static bool Run(Order o, WaveSpawner spawner, CampaignShop shop, Dictionary<string, Node> pads, LockedPad[] rubble, Outcome outcome)
    {
        if (spawner.WaveNumber < o.afterWave) return false;
        Node node = pads["Pad" + o.pad];
        if (o.kind == 'G')   // upgrade the turret on the pad one level
        {
            if (TurretUpgrades.Current.Get(node) == null) return true;   // destroyed
            int cost = TurretUpgrades.Current.NextCost(node);
            if (budgetCap > 0 && (cost == 0 || outcome.spent + cost > budgetCap)) return true;   // over budget or nothing to upgrade
            if (cost == 0 || !TurretUpgrades.Current.TryUpgrade(node)) return false;
            outcome.spent += cost;
            outcome.upgrades++;
            return true;
        }
        if (o.kind == 'U')
        {
            LockedPad lp = rubble.First(r => r.node == node);
            int price = lp.price;
            if (budgetCap > 0 && outcome.spent + price > budgetCap) return true;
            if (!lp.TryUnlock()) return false;
            outcome.spent += price;
            return true;
        }
        int kind = TurretKeys.IndexOf(o.kind);
        TurretBlueprint bp = shop.Blueprint((CampaignTurret)kind);
        if (budgetCap > 0 && outcome.spent + bp.cost > budgetCap) return true;
        if (PlayerStats.Money < bp.cost || node.turret != null) return false;
        BuildManager.instance.SelectTurretToBuild(bp);
        BuildManager.instance.BuildTurretOn(node);
        BuildManager.instance.SelectTurretToBuild(null);
        outcome.spent += bp.cost;
        outcome.built[kind]++;
        return true;
    }
}
