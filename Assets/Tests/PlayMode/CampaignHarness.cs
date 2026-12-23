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
        public char kind;       // S standard, M missile, L laser, U clear a locked pad, G upgrade one level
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
        public int[] built = new int[3];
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
    }

    private static int budgetCap;

    public static Order S(int pad, int after = 0) { return new Order { kind = 'S', pad = pad, afterWave = after }; }
    public static Order M(int pad, int after = 0) { return new Order { kind = 'M', pad = pad, afterWave = after }; }
    public static Order L(int pad, int after = 0) { return new Order { kind = 'L', pad = pad, afterWave = after }; }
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
            Difficulty.HealthMultiplier = 1f + Difficulty.RelativeJitterFromSeed(seed, options.jitter);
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
            Shop shop = UnityEngine.Object.FindFirstObjectByType<Shop>();
            Dictionary<string, Node> pads = UnityEngine.Object.FindObjectsByType<Node>(FindObjectsSortMode.None)
                .ToDictionary(n => n.name);
            LockedPad[] rubble = UnityEngine.Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None);

            budgetCap = options.budget;
            Time.timeScale = SimClock.DefaultTimeScale;
            int next = 0;
            while (!GameManager.gameEnded && outcome.seconds < options.cap)
            {
                while (next < orders.Count && Run(orders[next], spawner, shop, pads, rubble, outcome)) next++;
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

    private static bool Run(Order o, WaveSpawner spawner, Shop shop, Dictionary<string, Node> pads, LockedPad[] rubble, Outcome outcome)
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
        TurretBlueprint bp = o.kind == 'S' ? shop.standardTurret : o.kind == 'M' ? shop.missileLauncher : shop.LaserLauncher;
        if (budgetCap > 0 && outcome.spent + bp.cost > budgetCap) return true;
        if (PlayerStats.Money < bp.cost || node.turret != null) return false;
        BuildManager.instance.SelectTurretToBuild(bp);
        BuildManager.instance.BuildTurretOn(node);
        BuildManager.instance.SelectTurretToBuild(null);
        outcome.spent += bp.cost;
        outcome.built[o.kind == 'S' ? 0 : o.kind == 'M' ? 1 : 2]++;
        return true;
    }
}
