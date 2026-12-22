using System.Collections;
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
