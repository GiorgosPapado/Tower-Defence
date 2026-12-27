using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>
/// Every damage turret has a robot that beats it: the same build, for the same money, loses to that robot and stops a
/// group it is good at without a leak. The Medic, Splitter and Siege walker each beat one build and are stopped by their
/// listed answer for the same money. One road (Map1), one wave of one robot type with Map2's numbers, dice off, seeds 1-3.
/// Run: Unity -runTests -testPlatform PlayMode -testFilter TurretCounterTests
/// </summary>
public class TurretCounterTests
{
    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    /// <summary>A single wave of one of Map2's robots.</summary>
    public static WaveDefinition[] OneWave(string enemy, int count, float interval)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(MapDefinition.Map2.assetFolder + "/Prefabs/" + enemy + ".prefab");
        var wave = ScriptableObject.CreateInstance<WaveDefinition>();
        wave.groups = new[] { new WaveDefinition.Group { enemyPrefab = prefab.transform, count = count, spawnInterval = interval } };
        return new[] { wave };
    }

    private static IEnumerator Fight(Order[] build, int money, string enemy, int count, float interval, bool win, bool wrecked = false)
    {
        var options = new Options { money = money, allTurrets = true, waves = spawner => OneWave(enemy, count, interval) };
        foreach (int seed in new[] { 1, 2, 3 })
        {
            Outcome o = null;
            yield return Play("Map1", seed, build, options, r => o = r);
            string label = "$" + money + " vs " + count + " " + enemy + " seed " + seed + ": " + o;
            Debug.Log("COUNTER " + label);
            Assert.AreEqual(money, o.spent, "all the money is spent: " + label);
            if (win) Assert.IsTrue(o.win && o.leaks == 0, "must stop them all: " + label);
            else if (wrecked)
            {
                Assert.Greater(o.leaks, 0, "must leak: " + label);
                Assert.AreEqual(0, Object.FindObjectsByType<Turret>(FindObjectsSortMode.None).Length, "must lose every turret: " + label);
            }
            else Assert.IsFalse(o.win || o.hitCap, "must lose: " + label);
        }
    }

    [UnityTest]
    public IEnumerator Standards_Lose_To_Plated_And_Beat_A_Swarm()
    {
        Order[] build = { S(2), S(3), S(8), S(9), S(1), S(5) };
        yield return Fight(build, 600, "Plated", 12, 1f, false);
        yield return Fight(build, 600, "Swarm", 24, 0.25f, true);
    }

    [UnityTest]
    public IEnumerator Missiles_Lose_To_Runners_And_Beat_A_Swarm()
    {
        Order[] build = { M(2), M(3), M(8) };
        yield return Fight(build, 600, "Runner", 14, 0.4f, false);
        yield return Fight(build, 600, "Swarm", 14, 0.3f, true);
    }

    [UnityTest]
    public IEnumerator Lasers_Lose_To_A_Swarm_And_Beat_Plated()
    {
        Order[] build = { L(2), L(3), L(8) };
        yield return Fight(build, 750, "Swarm", 50, 0.12f, false);
        yield return Fight(build, 750, "Plated", 6, 1.5f, true);
    }

    [UnityTest]
    public IEnumerator Railguns_Lose_To_A_Swarm_And_Beat_Plated_And_Tanks()
    {
        Order[] build = { R(2), R(3), R(8) };
        yield return Fight(build, 900, "Swarm", 24, 0.25f, false);
        yield return Fight(build, 900, "Plated", 6, 1.5f, true);
        yield return Fight(build, 900, "Tank", 3, 2f, true);
    }

    [UnityTest]
    public IEnumerator Raiders_Wreck_Railguns_And_Lose_To_Standards()
    {
        yield return Fight(new[] { R(2), R(3), R(8) }, 900, AttackSpec.RaiderName, 12, 0.6f, false, true);
        yield return Fight(new[] { S(2), S(3), S(8), S(9), S(1), S(5), S(0), S(6), S(10) }, 900, AttackSpec.RaiderName, 12, 0.6f, true);
    }

    [UnityTest]
    public IEnumerator Medics_Beat_Missiles_And_Lose_To_Railguns()
    {
        yield return Fight(new[] { M(2), M(3), M(8), M(9), M(1), M(5) }, 1200, RobotSpec.MedicName, 16, 0.4f, false);
        yield return Fight(new[] { R(2), R(3), R(8), R(9) }, 1200, RobotSpec.MedicName, 16, 0.4f, true);
    }

    [UnityTest]
    public IEnumerator Splitters_Beat_Railguns_And_Lose_To_Standards_With_Splash_Behind()
    {
        yield return Fight(new[] { R(2), R(3), R(8), R(9) }, 1200, RobotSpec.SplitterName, 9, 0.8f, false);
        yield return Fight(new[] { S(2), S(3), S(8), S(9), S(1), S(5), M(6), M(10), M(12) }, 1200, RobotSpec.SplitterName, 9, 0.8f, true);
    }

    [UnityTest]
    public IEnumerator Siege_Walkers_Wreck_Lasers_And_Lose_To_Railguns()
    {
        yield return Fight(new[] { L(2), L(3), L(8), L(9), L(1), L(5) }, 1500, AttackSpec.SiegeName, 3, 2f, false, true);
        yield return Fight(new[] { R(2), R(3), R(8), R(9), R(5) }, 1500, AttackSpec.SiegeName, 3, 2f, true);
    }
}
