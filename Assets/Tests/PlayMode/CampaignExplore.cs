using System.Collections;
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
