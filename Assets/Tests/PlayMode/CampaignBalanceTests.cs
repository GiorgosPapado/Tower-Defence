using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>
/// Scripted build orders on Map1 (no AI), fixed seeds 1-3: Standard-only spam loses, one stated mixed build wins, and
/// each new enemy variant is killed by its counter turret alone. Pins the CURRENT tuning of MapDefinition.Map1, not
/// "correct" balance; change a number there and these tell you what it did. Every case logs a "CAMPAIGN" line.
/// Needs the generated scenes. Run: Unity -runTests -testPlatform PlayMode -testFilter CampaignBalanceTests
/// </summary>
public class CampaignBalanceTests
{
    private static readonly int[] Seeds = { 1, 2, 3 };

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    /// <summary>Only Standards, on every pad in turn, as fast as money allows (open pads, then the rubble is cleared).</summary>
    public static Order[] StandardSpam()
    {
        var orders = new List<Order>();
        int[] open = { 2, 3, 8, 9, 1, 5, 6, 10, 12, 13, 0 };
        for (int round = 0; round < 3; round++)
            foreach (int pad in open) orders.Add(S(pad));   // later rounds find the pad taken and wait: spam is what money buys
        return orders.Take(open.Length).ToArray();
    }

    /// <summary>The stated winning build: three Standards for the early grunts and swarms, a Laser at the lower pocket for the
    /// first Plated wave, a Missile against swarms, both rubble pads cleared, then Lasers along the road and a second Missile.</summary>
    public static Order[] MixedBuild()
    {
        return new[]
        {
            S(2), S(8), S(9), L(3), M(5), U(4), L(4), U(7), L(7), M(12), L(6), L(10), M(13), L(1),
        };
    }

    private IEnumerator Run(string label, Order[] orders, Options options, int seed, System.Action<Outcome> done)
    {
        Outcome o = null;
        yield return Play("Map1", seed, orders, options, r => o = r);
        Debug.Log("CAMPAIGN " + label + " seed=" + seed + " " + o);
        done(o);
    }

    [UnityTest]
    public IEnumerator Standard_Only_Spam_Loses_Map1_On_Every_Seed()
    {
        foreach (int seed in Seeds)
        {
            Outcome o = null;
            yield return Run("standard-spam", StandardSpam(), null, seed, r => o = r);
            Assert.IsFalse(o.win, "Standard-only spam must lose Map1 (seed " + seed + "): " + o);
            Assert.AreEqual(0, o.built[1] + o.built[2], "the spam build must be Standards only");
        }
    }

    [UnityTest]
    public IEnumerator Stated_Mixed_Build_Wins_Map1_On_Every_Seed()
    {
        foreach (int seed in Seeds)
        {
            Outcome o = null;
            yield return Run("mixed", MixedBuild(), null, seed, r => o = r);
            Assert.IsTrue(o.win, "the stated mixed build must win Map1 (seed " + seed + "): " + o);
            Assert.Greater(o.built[0], 0);
            Assert.Greater(o.built[1], 0);
            Assert.Greater(o.built[2], 0);
        }
    }

    // --- each variant is killable by its counter turret alone, from the variant's own groups of Map1 ---

    private static Options OnlyGroupsOf(string enemy, int money)
    {
        return new Options
        {
            money = money,
            waves = spawner =>
            {
                // the first wave of the map that holds this enemy, only that enemy's groups
                WaveDefinition source = spawner.waves.First(w => w.groups.Any(g => g.enemyPrefab.name == enemy));
                var groups = source.groups.Where(g => g.enemyPrefab.name == enemy)
                    .Select(g => new WaveDefinition.Group { enemyPrefab = g.enemyPrefab, count = g.count, spawnInterval = g.spawnInterval })
                    .ToArray();
                var wave = ScriptableObject.CreateInstance<WaveDefinition>();
                wave.groups = groups;
                return new[] { wave };
            },
        };
    }

    private static IEnumerator Counter(string enemy, Order[] build, int money)
    {
        foreach (int seed in Seeds)
        {
            Outcome o = null;
            yield return Play("Map1", seed, build, OnlyGroupsOf(enemy, money), r => o = r);
            Debug.Log("CAMPAIGN counter-" + enemy + " seed=" + seed + " " + o);
            Assert.IsTrue(o.win && o.leaks == 0, enemy + " must die to its counter alone with no leak (seed " + seed + "): " + o);
        }
    }

    [UnityTest]
    public IEnumerator Plated_Dies_To_Lasers_Alone() { yield return Counter("Plated", new[] { L(2), L(3), L(8) }, 750); }

    [UnityTest]
    public IEnumerator Swarm_Dies_To_Missiles_Alone() { yield return Counter("Swarm", new[] { M(2), M(3), M(8), M(9) }, 800); }

    [UnityTest]
    public IEnumerator Runner_Dies_To_Lasers_Alone() { yield return Counter("Runner", new[] { L(2), L(3) }, 500); }

    // --- Phase 2b: the same spending cap (2000) put into more towers, into upgrades, or into both ---

    private static readonly Order[] Opener = { S(2), S(8), S(9), L(3), M(5) };   // 750, the same first five towers in every case

    public static Order[] TowersOnly() { return Opener.Concat(new[] { L(6), L(10), M(12), M(13), L(1), S(1), S(0) }).ToArray(); }
    public static Order[] UpgradesOnly() { return Opener.Concat(new[] { G(3), G(3), G(5), G(5), G(2), G(2), G(8), G(8), G(9), G(9) }).ToArray(); }
    public static Order[] BuildAndUpgrade() { return Opener.Concat(new[] { G(3), U(4), L(4), G(4), G(5), G(5), L(6) }).ToArray(); }

    /// <summary>The comparison plays 15% healthier robots than the map: at the map's own health the lives of the three strategies bunch up.</summary>
    private const float ComparisonHealth = 1.15f;
    private const double MinLivesAhead = 1.5;
    private const int MaxLivesBehind = 1;

    /// <summary>27 runs: three strategies, seeds 1-3, the spawner held back 0, 1 or 3 frames so no result hangs on one frame. Dice off.</summary>
    [UnityTest, Timeout(900000)]
    public IEnumerator Build_Plus_Upgrade_Beats_Towers_Only_And_Upgrades_Only_Over_27_Runs()
    {
        var towers = new List<Outcome>();
        var upgrades = new List<Outcome>();
        var both = new List<Outcome>();
        var runs = new List<string>();
        foreach (int seed in Seeds)
            foreach (int hold in new[] { 0, 1, 3 })
            {
                var options = new Options { budget = 2000, spawnHoldFrames = hold, health = ComparisonHealth };
                yield return Run("cap2000-towers hold=" + hold, TowersOnly(), options, seed, towers.Add);
                yield return Run("cap2000-upgrades hold=" + hold, UpgradesOnly(), options, seed, upgrades.Add);
                yield return Run("cap2000-both hold=" + hold, BuildAndUpgrade(), options, seed, both.Add);
                runs.Add("seed " + seed + " hold " + hold + ": towers " + towers.Last().lives + ", upgrades " + upgrades.Last().lives
                    + ", both " + both.Last().lives);
            }
        string table = "\n" + string.Join("\n", runs) + "\naverage lives: towers " + towers.Average(o => o.lives).ToString("F2")
            + ", upgrades " + upgrades.Average(o => o.lives).ToString("F2") + ", both " + both.Average(o => o.lives).ToString("F2");
        Debug.Log("CAMPAIGN comparison" + table);

        Assert.AreEqual(9, both.Count);
        Assert.IsTrue(towers.All(o => o.upgrades == 0), "towers-only must not upgrade");
        Assert.IsTrue(upgrades.All(o => o.upgrades > 0 && o.built.Sum() == Opener.Length), "upgrades-only must only upgrade the opener");
        Assert.IsTrue(both.All(o => o.upgrades > 0 && o.built.Sum() > Opener.Length), "the mix must do both");
        Assert.IsTrue(towers.Concat(upgrades).Concat(both).All(o => o.spent <= 2000 && !o.hitCap), "over the cap or not finished");

        Assert.IsTrue(both.All(o => o.win), "build + upgrade must win every run" + table);
        foreach (List<Outcome> other in new[] { towers, upgrades })
        {
            string name = other == towers ? "towers only" : "upgrades only";
            Assert.GreaterOrEqual(both.Average(o => o.lives) - other.Average(o => o.lives), MinLivesAhead, "average lives ahead of " + name + table);
            for (int i = 0; i < both.Count; i++)
                Assert.GreaterOrEqual(both[i].lives, other[i].lives - MaxLivesBehind, "behind " + name + ", " + runs[i] + table);
        }
    }

    [UnityTest]
    public IEnumerator Plated_Wave_Is_Not_Killable_By_Standards_Alone()
    {
        Outcome o = null;
        yield return Play("Map1", 1, new[] { S(2), S(3), S(8), S(9), S(1), S(5), S(6), S(10) }, OnlyGroupsOf("Plated", 800), r => o = r);
        Debug.Log("CAMPAIGN standards-vs-plated " + o);
        Assert.Greater(o.leaks, 0, "armour 40 must blunt Standards: " + o);
    }
}
