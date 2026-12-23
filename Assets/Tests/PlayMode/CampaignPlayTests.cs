using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Campaign runtime rules on Map1: an enemy walks its route and costs exactly one life, distanceToGoal only falls,
/// a locked pad takes no turret until paid and paying costs exactly its price, and a classic scene played after a
/// campaign scene still follows WayPoints. Needs the generated scenes (SceneBuilder.Build) and Map1 in the build list.
/// Run: Unity -runTests -testPlatform PlayMode -testFilter CampaignPlayTests
/// </summary>
public class CampaignPlayTests
{
    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private static IEnumerator Load(string scene)
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        yield return null;
    }

    private static Enemies Spawn(WaveSpawner spawner, string name)
    {
        Transform prefab = spawner.waves.SelectMany(w => w.groups).Select(g => g.enemyPrefab).First(t => t.name == name);
        spawner.enabled = false;   // no waves: only the enemy under test
        return Object.Instantiate(prefab, spawner.spawnPoint.position, spawner.spawnPoint.rotation).GetComponent<Enemies>();
    }

    [UnityTest]
    public IEnumerator Enemy_Walks_Its_Route_To_The_Exit_And_Costs_Exactly_One_Life()
    {
        yield return Load("Map1");
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Enemies enemy = Spawn(spawner, "Grunt");
        RouteSet.Route route = RouteSet.Current.routes[0];
        yield return null;
        Assert.Less(Vector3.Distance(route.points[0], enemy.transform.position), 0.5f, "starts at its route's spawn, not the spawn point's");

        int lives = PlayerStats.Lives;
        float previous = enemy.distanceToGoal;
        Assert.AreEqual(route.Length, previous, 0.5f, "full route length before the first step");
        Time.timeScale = SimClock.DefaultTimeScale;
        int frames = 0;
        while (enemy != null && !enemy.IsDead && frames++ < 3000)
        {
            yield return null;
            if (enemy == null || enemy.IsDead) break;
            Assert.LessOrEqual(enemy.distanceToGoal, previous + 0.0001f, "distanceToGoal rose at frame " + frames);
            previous = enemy.distanceToGoal;
        }
        yield return null;
        Assert.AreEqual(lives - 1, PlayerStats.Lives, "a leak costs exactly one life");
        Assert.AreEqual(0, EnemyRegistry.Count);
        Assert.Less(frames, 3000, "never reached the exit");
    }

    [UnityTest]
    public IEnumerator Clearing_Rubble_Before_The_First_Turret_Always_Leaves_Money_For_One()
    {
        yield return Load("Map1");
        Shop shop = Object.FindFirstObjectByType<Shop>();
        int cheapest = shop.standardTurret.cost;
        var refused = new List<LockedPad>();
        foreach (LockedPad rubble in Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None).OrderBy(r => r.price))
        {
            int before = PlayerStats.Money;
            if (rubble.TryUnlock()) continue;
            Assert.AreEqual(before, PlayerStats.Money, "a refusal costs nothing");
            Assert.IsTrue(rubble.IsLocked);
            refused.Add(rubble);
        }
        Assert.IsNotEmpty(refused, "Map1 starts with less than all its rubble plus a turret");
        Assert.GreaterOrEqual(PlayerStats.Money, cheapest);
        LockedPad last = refused.Last();
        Assert.GreaterOrEqual(PlayerStats.Money, last.price, "refused for the reserve, not for the price");
        Assert.IsTrue(last.WouldStrand());

        last.SendMessage("OnMouseDown");
        StringAssert.Contains("Build a turret first", Object.FindFirstObjectByType<Toasts>().text.text);

        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(shop.standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        TurretUpgrades.Current.Advance(pad, 100f);
        yield return null;
        Assert.IsFalse(FirstWaveGate.Current.Waiting);
        PlayerStats.Money = last.price;
        Assert.IsTrue(last.TryUnlock(), "no reserve once the first wave is on its way");
    }

    [UnityTest]
    public IEnumerator Locked_Pad_Takes_No_Turret_Until_Paid_And_Paying_Costs_Exactly_Its_Price()
    {
        yield return Load("Map1");
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        FirstWaveGate.Current.Release();   // the reserve for a first turret is tested below
        spawner.enabled = false;
        LockedPad rubble = Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None).First();
        Node node = rubble.node;
        Shop shop = Object.FindFirstObjectByType<Shop>();
        PlayerStats.Money = 5000;

        BuildManager.instance.SelectTurretToBuild(shop.standardTurret);
        BuildManager.instance.BuildTurretOn(node);
        Assert.IsNull(node.turret.GetComponent<Turret>(), "no turret on a locked pad");
        Assert.AreEqual(5000, PlayerStats.Money, "a refused build costs nothing");
        Assert.AreEqual(0, Object.FindObjectsByType<Turret>(FindObjectsSortMode.None).Length);

        PlayerStats.Money = rubble.price - 1;
        Assert.IsFalse(rubble.TryUnlock(), "too little money");
        Assert.IsTrue(rubble.IsLocked);
        Assert.AreEqual(rubble.price - 1, PlayerStats.Money);

        PlayerStats.Money = rubble.price + 37;
        Assert.IsTrue(rubble.TryUnlock());
        Assert.AreEqual(37, PlayerStats.Money, "paying costs exactly the price");
        Assert.IsFalse(rubble.TryUnlock(), "already open");
        Assert.AreEqual(37, PlayerStats.Money);

        PlayerStats.Money = 1000;
        BuildManager.instance.BuildTurretOn(node);
        Assert.IsNotNull(node.turret);
        Assert.IsNotNull(node.turret.GetComponent<Turret>(), "the pad takes a turret once paid");
        Assert.AreEqual(1000 - shop.standardTurret.cost, PlayerStats.Money);
    }

    [UnityTest]
    public IEnumerator Classic_Enemy_Still_Follows_WayPoints_After_A_Campaign_Scene()
    {
        yield return Load("Map1");
        Assert.IsNotNull(RouteSet.Current);
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        yield return null;
        Assert.IsNull(RouteSet.Current, "the campaign route set must not outlive its scene");

        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Enemies enemy = Spawn(spawner, "Grunt");
        Assert.IsNotNull(enemy.GetComponent<EnemyMovement>());
        Assert.IsNull(enemy.GetComponent<RouteMovement>());
        int lives = PlayerStats.Lives;
        Time.timeScale = SimClock.DefaultTimeScale;
        int frames = 0;
        while (enemy != null && !enemy.IsDead && frames++ < 3000) yield return null;
        yield return null;
        Assert.AreEqual(lives - 1, PlayerStats.Lives);
    }
}
