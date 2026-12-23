using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>
/// The stated builds of Map1 and Map2 still win with each die face forced on all three rolls, seeds 1-3. A face that
/// makes one lose is weakened in WaveModifier (docs/evaluation), not the map.
/// </summary>
public class DiceBalanceTests
{
    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    [UnityTest]
    public IEnumerator Stated_Builds_Win_With_The_Face_Forced([Values] DiceFace face, [Values("Map1", "Map2")] string map)
    {
        Order[] build = map == "Map1" ? CampaignBalanceTests.MixedBuild() : Phase2cPlayTests.BothArms();
        var lost = new List<string>();
        foreach (int seed in new[] { 1, 2, 3 })
        {
            Outcome o = null;
            yield return Play(map, seed, build, new Options { face = face }, r => o = r);
            Debug.Log("DICE " + map + " " + face + " seed=" + seed + " " + o);
            StringAssert.Contains(face.ToString(), o.dice);
            if (!o.win) lost.Add("seed " + seed + ": " + o);
        }
        Assert.IsEmpty(lost, string.Join("\n", lost));
    }
}
