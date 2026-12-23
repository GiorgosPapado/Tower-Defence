using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>The Raider on Map2: it warns, it hits for exactly 40, and killing it while it charges cancels the shot.</summary>
public class TurretAttackerPlayTests
{
    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private static IEnumerator GameSeconds(float seconds)
    {
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; t < seconds - 1e-3f; t += Time.deltaTime) yield return null;
    }

    [UnityTest]
    public IEnumerator The_Raider_Warns_Hits_And_Is_Cancelled_By_Its_Death()
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync("Map2");
        yield return null;
        yield return null;
        TurretUpgrades upgrades = TurretUpgrades.Current;
        FirstWaveGate.Current.Release();
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        spawner.enabled = false;
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad0");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        BuildManager.instance.SelectTurretToBuild(null);
        upgrades.Advance(pad, 100f);
        pad.turret.GetComponent<Turret>().enabled = false;   // the Raider must live to shoot
        TurretCondition condition = upgrades.Get(pad).condition;

        Transform prefab = spawner.waves.SelectMany(w => w.groups).First(g => g.enemyPrefab.name == "Raider").enemyPrefab;
        TurretAttacker Spawn()
        {
            Transform robot = Object.Instantiate(prefab);
            robot.GetComponent<RouteMovement>().enabled = false;
            robot.position = pad.GetBuildPosition() + new Vector3(3f, 0f, 0f);
            return robot.GetComponent<TurretAttacker>();
        }

        TurretAttacker raider = Spawn();
        yield return GameSeconds(1f);
        Assert.IsTrue(raider.Cycle.IsCharging);
        Assert.IsTrue(raider.Aim.enabled, "the aiming line shows");
        Assert.IsNotNull(raider.PadFlash);
        Assert.AreEqual(100f, condition.Health, "nothing before the charge ends");
        yield return GameSeconds(1.5f);
        Assert.AreEqual(60f, condition.Health, 0.001f);
        Assert.IsFalse(raider.Aim.enabled);
        Assert.IsNotNull(pad.turret.GetComponent<Construction>().Bar);

        yield return GameSeconds(2.5f);
        Assert.IsTrue(raider.Cycle.IsCharging, "charging again");
        raider.GetComponent<Enemies>().TakeDamage(100000f);
        yield return GameSeconds(3f);
        Assert.AreEqual(60f, condition.Health, 0.001f, "the shot died with the Raider");
        Assert.IsNull(GameObject.Find("Aim line"));
        Assert.IsNull(GameObject.Find("Pad flash"));

        Spawn();
        yield return GameSeconds(9f);
        Assert.IsNull(pad.turret, "the second hit on the damaged turret destroys it");
        Assert.IsNull(upgrades.Get(pad));
    }
}
