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
    public static Order[] BuildAndUpgrade() { return Opener.Concat(new[] { L(6), L(10), G(3), G(6), G(10), G(3) }).ToArray(); }

    [UnityTest, Ignore("replaced in phase 6")]
    public IEnumerator Build_Plus_Upgrade_Beats_More_Towers_Alone_And_Upgrades_Alone_On_Every_Seed()
    {
        var cap = new Options { budget = 2000 };
        foreach (int seed in Seeds)
        {
            Outcome towers = null, upgrades = null, both = null;
            yield return Run("cap2000-towers", TowersOnly(), cap, seed, r => towers = r);
            yield return Run("cap2000-upgrades", UpgradesOnly(), cap, seed, r => upgrades = r);
            yield return Run("cap2000-both", BuildAndUpgrade(), cap, seed, r => both = r);
            Assert.AreEqual(0, towers.upgrades, "towers-only must not upgrade");
            Assert.Greater(upgrades.upgrades, 0);
            Assert.Greater(both.upgrades, 0);
            Assert.Greater(both.built[0] + both.built[1] + both.built[2], upgrades.built[0] + upgrades.built[1] + upgrades.built[2],
                "the mix must also build more towers than upgrades-only");
            Assert.LessOrEqual(both.spent, 2000);
            Assert.IsTrue(both.win, "mixed must win (seed " + seed + "): " + both);
            Assert.Greater(both.lives, towers.lives, "build + upgrade must beat towers alone (seed " + seed + "): " + both + " vs " + towers);
            Assert.Greater(both.lives, upgrades.lives, "build + upgrade must beat upgrades alone (seed " + seed + "): " + both + " vs " + upgrades);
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
