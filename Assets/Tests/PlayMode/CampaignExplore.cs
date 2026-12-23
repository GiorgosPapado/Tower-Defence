using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>
/// Tuning aid, not a gate: plays candidate build orders on Map1 and logs "EXPLORE" lines. Explicit, run by name:
/// Unity -runTests -testPlatform PlayMode -testFilter CampaignExplore.Explore_Builds
/// </summary>
public class CampaignExplore
{
    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    /// <summary>
    /// Plays the builds, health factors, seeds and spawner holds named in environment variables, under a 2000 cap:
    /// TD_BUILDS "name:S2 S8 L3 G3;other:..." (required), TD_HEALTH "1,1.1", TD_SEEDS "1,2,3", TD_HOLDS "0,1,3".
    /// </summary>
    [UnityTest, Timeout(3600000), Explicit("Tuning aid")]
    public IEnumerator Explore_Upgrade_Comparison()
    {
        string builds = System.Environment.GetEnvironmentVariable("TD_BUILDS");
        Assert.IsNotEmpty(builds, "set TD_BUILDS");
        foreach (float health in Numbers("TD_HEALTH", "1"))
            foreach (string build in builds.Split(';'))
            {
                string[] named = build.Split(':');
                Order[] orders = named[1].Trim().Split(' ').Select(o => new Order { kind = o[0], pad = int.Parse(o.Substring(1)) }).ToArray();
                foreach (float seed in Numbers("TD_SEEDS", "1,2,3"))
                    foreach (float hold in Numbers("TD_HOLDS", "0"))
                    {
                        Outcome o = null;
                        yield return Play("Map1", (int)seed, orders,
                            new Options { budget = 2000, health = health, spawnHoldFrames = (int)hold }, r => o = r);
                        Debug.Log("EXPLORE " + named[0] + " health=" + health + " seed=" + seed + " hold=" + hold + " " + o);
                    }
            }
    }

    private static float[] Numbers(string variable, string fallback)
    {
        string text = System.Environment.GetEnvironmentVariable(variable);
        return (string.IsNullOrEmpty(text) ? fallback : text).Split(',')
            .Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }

    /// <summary>
    /// Map2's three builds with trial numbers. TD_ROBOTS "Raider 200 30,Medic 140 20,w10g2 4;..." (name, health, reward,
    /// or wave and group with a new count; one variant per ";"), TD_FACES "0,1" (0 is dice off), TD_SEEDS,
    /// TD_HOLDS, TD_BUDGET (spending cap, 0 is none), TD_BUILDS "name:S2 S5;..." instead of the three builds.
    /// </summary>
    [UnityTest, Timeout(3600000), Explicit("Tuning aid")]
    public IEnumerator Explore_Map2()
    {
        foreach (string variant in Text("TD_ROBOTS", "").Split(';'))
        {
            var undo = new List<System.Action>();
            SetRobots(variant, undo);
            try
            {
                string custom = Text("TD_BUILDS", "");
                var builds = custom != ""
                    ? custom.Split(';').Select(b => (b.Split(':')[0], Orders(b.Split(':')[1]))).ToArray()
                    : new[] { ("both", Phase2cPlayTests.BothArms()), ("south", Phase2cPlayTests.SouthOnly()), ("north", Phase2cPlayTests.NorthOnly()) };
                foreach (var b in builds)
                    foreach (float face in b.Item1 == "south" || b.Item1 == "north" ? new[] { 0f } : Numbers("TD_FACES", "0"))
                        foreach (float seed in Numbers("TD_SEEDS", "1,2,3"))
                            foreach (float hold in Numbers("TD_HOLDS", "0"))
                            {
                                Outcome o = null;
                                var options = new Options { face = face > 0f ? (DiceFace?)(int)face : null, waves = Counted,
                                    spawnHoldFrames = (int)hold, budget = (int)Numbers("TD_BUDGET", "0")[0] };
                                yield return Play("Map2", (int)seed, b.Item2, options, r => o = r);
                                Debug.Log("EXPLORE [" + variant + "] " + b.Item1 + " face=" + face + " seed=" + seed + " hold=" + hold + " " + o);
                            }
            }
            finally { undo.ForEach(u => u()); }
        }
    }

    /// <summary>
    /// One wave of one robot on Map1's road: TD_FIGHTS "money count interval robot:R2 R3 R8;...", with TD_ROBOTS and TD_SEEDS as above.
    /// </summary>
    [UnityTest, Timeout(3600000), Explicit("Tuning aid")]
    public IEnumerator Explore_Fights()
    {
        foreach (string variant in Text("TD_ROBOTS", "").Split(';'))
        {
            var undo = new List<System.Action>();
            SetRobots(variant, undo);
            try
            {
                foreach (string fight in Text("TD_FIGHTS", "").Split(';'))
                {
                    string[] parts = fight.Split(':'), rule = parts[0].Split(' ');
                    Order[] orders = Orders(parts[1]);
                    foreach (float seed in Numbers("TD_SEEDS", "1,2,3"))
                    {
                        Outcome o = null;
                        yield return Play("Map1", (int)seed, orders, new Options
                        {
                            money = int.Parse(rule[0]),
                            allTurrets = true,
                            waves = s => TurretCounterTests.OneWave(rule[3], int.Parse(rule[1]),
                                float.Parse(rule[2], System.Globalization.CultureInfo.InvariantCulture)),
                        }, r => o = r);
                        int left = Object.FindObjectsByType<Turret>(FindObjectsSortMode.None).Length;
                        Debug.Log("EXPLORE [" + variant + "] " + fight + " seed=" + seed + " turretsLeft=" + left + " " + o);
                    }
                }
            }
            finally { undo.ForEach(u => u()); }
        }
    }

    /// <summary>Changes the loaded prefabs in memory only; <paramref name="undo"/> puts the old numbers back.</summary>
    private static void SetRobots(string variant, List<System.Action> undo)
    {
        foreach (string robot in variant.Split(',').Where(r => r.Length > 0))
        {
            string[] part = robot.Split(' ');
            if (part.Length == 2)
            {
                string[] at = part[0].Substring(1).Split('g');
                MapDefinition.GroupSpec group = MapDefinition.Map2.waves[int.Parse(at[0]) - 1][int.Parse(at[1]) - 1];
                int count = group.count;
                undo.Add(() => group.count = count);
                group.count = int.Parse(part[1]);
                continue;
            }
            Enemies e = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                MapDefinition.Map2.assetFolder + "/Prefabs/" + part[0] + ".prefab").GetComponent<Enemies>();
            float health = e.health;
            int value = e.value;
            undo.Add(() => { e.health = health; e.value = value; });
            e.health = int.Parse(part[1]);
            e.value = int.Parse(part[2]);
        }
    }

    /// <summary>The scene's Map2 waves with the group counts of the definition (which SetRobots may have changed).</summary>
    private static WaveDefinition[] Counted(WaveSpawner spawner)
    {
        return spawner.waves.Select((w, i) =>
        {
            WaveDefinition copy = Object.Instantiate(w);
            for (int g = 0; g < copy.groups.Length; g++) copy.groups[g].count = MapDefinition.Map2.waves[i][g].count;
            return copy;
        }).ToArray();
    }

    private static Order[] Orders(string text)
    {
        return text.Trim().Split(' ').Select(o => new Order { kind = o[0], pad = int.Parse(o.Substring(1)) }).ToArray();
    }

    private static string Text(string variable, string fallback)
    {
        string text = System.Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrEmpty(text) ? fallback : text;
    }

    [UnityTest, Explicit("Tuning aid")]
    public IEnumerator Explore_Builds()
    {
        var builds = new (string, Order[])[]
        {
            ("C", new[] { S(2), S(8), S(9), M(3), L(5), U(4), L(4), L(6), U(7), L(7), M(12), L(10), L(1), M(13) }),
            ("K", new[] { S(2), S(8), S(9), L(3), M(5), U(4), L(4), U(7), M(7), L(7), L(6), L(10), M(12), L(1) }),
            ("P", new[] { S(2), S(8), S(9), L(3), M(5), U(4), L(4), U(7), L(7), M(12), L(6), L(10), M(13), L(1) }),
            ("Q", new[] { S(2), S(8), S(9), M(3), L(5), U(4), L(4), U(7), L(7), L(6), M(12), L(10), L(1), M(13) }),
        };
        foreach (var b in builds)
        {
            Outcome o = null;
            yield return Play("Map1", 1, b.Item2, null, r => o = r);
            Debug.Log("EXPLORE " + b.Item1 + " " + o);
        }
    }
}
