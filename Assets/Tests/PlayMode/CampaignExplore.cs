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

    [UnityTest, Explicit("Tuning aid")]
    public IEnumerator Explore_Upgrade_Comparison()
    {
        Order[] open = { S(2), S(8), S(9), L(3), M(5) };
        var lists = new (string, Order[])[]
        {
            ("m1", open.Concat(new[] { G(3), L(6), G(3), L(10), G(6), G(10), G(5) }).ToArray()),
            ("m2", open.Concat(new[] { L(6), G(3), L(10), G(3), G(6), G(10) }).ToArray()),
            ("m3", open.Concat(new[] { L(6), L(10), G(3), G(6), G(10), G(3) }).ToArray()),
            ("m4", open.Concat(new[] { G(5), L(6), G(3), G(5), L(10), G(3) }).ToArray()),
            ("m5", open.Concat(new[] { L(6), G(6), G(3), L(10), G(10), G(3), G(6) }).ToArray()),
            ("m6", open.Concat(new[] { L(6), G(3), G(6), M(12), G(3), G(6), L(10) }).ToArray()),
            ("m7", open.Concat(new[] { L(6), L(10), M(12), G(3), G(6), G(10) }).ToArray()),
        };
        foreach (int budget in new[] { 1500, 2000 })
            foreach (var b in lists)
                foreach (int seed in new[] { 1 })
                {
                    Outcome o = null;
                    yield return Play("Map1", seed, b.Item2, new Options { budget = budget }, r => o = r);
                    Debug.Log("EXPLORE budget=" + budget + " " + b.Item1 + " seed=" + seed + " " + o);
                }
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
