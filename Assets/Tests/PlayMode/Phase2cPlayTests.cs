using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>
/// Map2 balance on fixed seeds, the routes its waves really take, the first-wave wait, tutorial, stars, play log and
/// the title menu. Pins the CURRENT tuning of MapDefinition.Map2 (docs/evaluation/campaign-map2.md).
/// </summary>
public class Phase2cPlayTests
{
    private static readonly int[] Seeds = { 1, 2, 3 };
    private string savedLog;
    private int savedTutorial;

    [SetUp]
    public void Remember()
    {
        savedLog = PlayerPrefs.GetString(PlayLog.Key, "");
        savedTutorial = PlayerPrefs.GetInt(Tutorial.DoneKey, 0);
        PlayerPrefs.DeleteKey(PlayLog.Key);
        PlayerPrefs.DeleteKey(Tutorial.DoneKey);
    }

    [TearDown]
    public void Restore()
    {
        CampaignHarness.Restore();
        PlayerPrefs.SetString(PlayLog.Key, savedLog);
        PlayerPrefs.SetInt(Tutorial.DoneKey, savedTutorial);
    }

    private static IEnumerator Load(string scene)
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        yield return null;
    }

    private static IEnumerator Seconds(float seconds)
    {
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
    }

    // --- Map2 balance ---

    /// <summary>Only the south arm (pads 0-2): as many turrets and upgrades as money buys.</summary>
    public static Order[] SouthOnly()
    {
        return new[] { S(0), S(2), L(1), G(1), G(0), G(2), G(1), G(0), G(2) };
    }

    /// <summary>Only the north arm (pads 3-5), the mirror of SouthOnly.</summary>
    public static Order[] NorthOnly()
    {
        return new[] { S(3), S(5), L(4), G(4), G(3), G(5), G(4), G(3), G(5) };
    }

    /// <summary>The stated winning build: both arms and the shared road, early upgrades, then the merge pads.</summary>
    public static Order[] BothArms()
    {
        return new[] { S(2), S(5), L(8), L(9), G(2), G(5), U(6), L(6), G(2), G(5), G(8), G(9), G(6), U(7), L(7), G(7), L(4), M(1) };
    }

    private static IEnumerator Run(string label, Order[] orders, bool win)
    {
        foreach (int seed in Seeds)
        {
            Outcome o = null;
            yield return Play("Map2", seed, orders, null, r => o = r);
            Debug.Log("CAMPAIGN2 " + label + " seed=" + seed + " stars=" + StarRating.For(o.win, o.lives, 10) + " " + o);
            Assert.AreEqual(win, o.win, label + " seed " + seed + ": " + o);
        }
    }

    [UnityTest]
    public IEnumerator Covering_Only_One_Spawn_Loses_Map2()
    {
        yield return Run("south-only", SouthOnly(), false);
        yield return Run("north-only", NorthOnly(), false);
    }

    [UnityTest]
    public IEnumerator The_Stated_Build_Covering_Both_Spawns_Wins_Map2() { yield return Run("both", BothArms(), true); }

    /// <summary>
    /// At Map2's own health, a 2000 cap and dice off, on seeds 1-3 with the spawner held back 0, 1 or 3 frames: a mix of
    /// building and upgrading ends at least 1.5 lives ahead of the best towers-only and upgrades-only orders found.
    /// </summary>
    [UnityTest, Timeout(900000)]
    public IEnumerator Build_Plus_Upgrade_Beats_Towers_Only_And_Upgrades_Only_On_Map2()
    {
        Order[] opener = { S(2), S(5), L(8), L(9) };
        var orders = new[]
        {
            opener.Concat(new[] { S(0), S(3), U(6), L(6), U(7), L(7), L(4) }).ToArray(),
            opener.Concat(new[] { L(4), U(6), L(6), U(7), L(7), L(1), S(0), S(3) }).ToArray(),
            opener.Concat(new[] { G(2), G(5), G(2), G(5), G(8), G(9), G(8), G(9) }).ToArray(),
            opener.Concat(new[] { G(2), G(5), U(6), L(6), G(2), G(5), G(8), G(9), G(6) }).ToArray(),
        };
        string[] names = { "towers A", "towers B", "upgrades", "both" };
        var average = new double[orders.Length];
        string table = "";
        for (int b = 0; b < orders.Length; b++)
        {
            table += "\n" + names[b] + ":";
            foreach (int seed in Seeds)
                foreach (int hold in new[] { 0, 1, 3 })
                {
                    Outcome o = null;
                    yield return Play("Map2", seed, orders[b], new Options { budget = 2000, spawnHoldFrames = hold }, r => o = r);
                    Assert.IsTrue(o.spent <= 2000 && !o.hitCap, names[b] + ": " + o);
                    if (names[b] == "both") Assert.IsTrue(o.win, "the mix must win every run: " + o);
                    average[b] += o.lives / 9.0;
                    table += " " + o.lives;
                }
            table += " average " + average[b].ToString("F2");
        }
        Debug.Log("CAMPAIGN2 comparison" + table);
        for (int b = 0; b < 3; b++) Assert.GreaterOrEqual(average[3] - average[b], 1.5 - 1e-6, "ahead of " + names[b] + table);
    }

    [UnityTest]
    public IEnumerator Every_Enemy_Enters_By_The_Spawn_Its_Wave_Names()
    {
        yield return Load("Map2");
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        FirstWaveGate.Current.Release();
        PlayerStats.Lives = 100000;
        var seen = new HashSet<Enemies>();
        var counted = new Dictionary<string, int>();   // "wave route enemy"
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; !GameManager.gameEnded && t < 600f; t += Time.deltaTime)
        {
            if (spawner.WaveNumber < spawner.TotalWaves) spawner.SkipCountdown();
            foreach (Enemies e in Object.FindObjectsByType<Enemies>(FindObjectsSortMode.None))
            {
                if (!seen.Add(e)) continue;
                string key = spawner.WaveNumber + " " + e.GetComponent<RouteMovement>().RouteName + " "
                    + e.name.Replace("(Clone)", "");
                counted[key] = counted.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            yield return null;
        }
        var expected = new Dictionary<string, int>();
        MapDefinition def = MapDefinition.Map2;
        for (int w = 0; w < def.waves.Length; w++)
            foreach (MapDefinition.GroupSpec g in def.waves[w])
            {
                string key = (w + 1) + " " + g.route + " " + g.enemy;
                expected[key] = expected.TryGetValue(key, out int n) ? n + g.count : g.count;
            }
        CollectionAssert.AreEquivalent(expected, counted);
    }

    // --- playable slice ---

    [UnityTest]
    public IEnumerator The_First_Wave_Waits_For_The_First_Turret()
    {
        yield return Load("Map1");
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        yield return Seconds(12f);
        Assert.AreEqual(0, spawner.WaveNumber, "no wave before a turret");
        Assert.AreEqual(0, WaveCallBonus.Current.Offer());
        WaveCallBonus.Current.Call();
        yield return Seconds(1f);
        Assert.AreEqual(0, spawner.WaveNumber, "Next wave does nothing before a turret");

        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        yield return Seconds(6f);
        Assert.AreEqual(1, spawner.WaveNumber);
    }

    [UnityTest]
    public IEnumerator Tutorial_Steps_Follow_What_The_Player_Does_And_Stays_Away_Afterwards()
    {
        yield return Load("Map1");
        var tutorial = Object.FindFirstObjectByType<Tutorial>();
        Assert.AreEqual(Tutorial.Step.Place, tutorial.Current);
        PlayerStats.Money = 1000;
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        yield return null;
        Assert.AreEqual(Tutorial.Step.Upgrade, tutorial.Current);
        TurretUpgrades.Current.Advance(pad, 100f);
        Assert.IsTrue(TurretUpgrades.Current.TryUpgrade(pad));
        yield return null;
        Assert.AreEqual(Tutorial.Step.CallEarly, tutorial.Current);
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        WaveCallBonus.Current.Call();   // sends wave 1: not an early call
        yield return null;
        Assert.AreEqual(Tutorial.Step.CallEarly, tutorial.Current);
        PlayerStats.Lives = 1000;
        Time.timeScale = SimClock.DefaultTimeScale;
        for (int guard = 0; (spawner.WaveNumber < 1 || spawner.IsSpawning) && guard < 3000; guard++) yield return null;
        yield return null;
        WaveCallBonus.Current.Call();
        yield return null;
        Assert.AreEqual(Tutorial.Step.Done, tutorial.Current);
        Assert.IsFalse(tutorial.root.activeSelf);

        yield return SceneManager.LoadSceneAsync("Map1");
        yield return null;
        Assert.AreEqual(Tutorial.Step.Done, Object.FindFirstObjectByType<Tutorial>().Current);
    }

    [UnityTest]
    public IEnumerator Win_Card_Shows_Stars_And_Leads_To_The_Next_Map_And_The_Run_Is_Logged()
    {
        yield return Load("Map1");
        PlayerStats.Money = 1000;
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        TurretUpgrades.Current.Advance(pad, 100f);
        TurretUpgrades.Current.TryUpgrade(pad);
        TurretUpgrades.Current.Sell(pad);
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Transform grunt = spawner.waves[0].groups[0].enemyPrefab;
        spawner.enabled = false;
        Object.Instantiate(grunt).GetComponent<Enemies>().Leak();
        yield return null;
        GameManager.Instance.Win();
        var end = Object.FindFirstObjectByType<CampaignEndCard>();
        Assert.IsNotNull(end, "the win card is open");
        Assert.AreEqual(2, end.Stars);
        Assert.IsTrue(end.nextButton.activeSelf);
        yield return null;

        PlayLog.Record record = PlayLog.Read().records.Single();
        Assert.AreEqual("map1", record.map);
        Assert.AreEqual("win", record.result);
        Assert.AreEqual(2, record.stars);
        Assert.AreEqual(1, record.upgrades);
        Assert.AreEqual(1, record.sells);
        Assert.AreEqual("main", record.leaks.Single().route);
        Assert.AreEqual(1, record.leaks.Single().leaks);

        end.NextMap();
        yield return null;
        yield return null;
        Assert.AreEqual("Map2", SceneManager.GetActiveScene().name);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(GameManager.gameEnded);
    }

    [UnityTest]
    public IEnumerator An_Unfinished_Run_Is_Already_Stored_At_Each_Wave_And_Lost_Life()
    {
        yield return Load("Map1");
        PlayerPrefs.DeleteKey(PlayLog.Key);   // the scene just left may have stored its own run
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Transform grunt = spawner.waves[0].groups[0].enemyPrefab;
        Assert.IsEmpty(PlayLog.Read().records, "nothing before the first wave");
        TurretUpgrades.Current.Advance(pad, 100f);
        yield return null;   // the gate opens

        Time.timeScale = SimClock.DefaultTimeScale;
        WaveCallBonus.Current.Call();
        for (int guard = 0; spawner.WaveNumber < 1 && guard < 600; guard++) yield return null;
        PlayLog.Record record = PlayLog.Read().records.Single();   // nothing was destroyed or quit: a closed tab keeps it
        Assert.AreEqual("left", record.result);
        Assert.AreEqual(1, record.waves);

        spawner.enabled = false;
        Object.Instantiate(grunt).GetComponent<Enemies>().Leak();
        record = PlayLog.Read().records.Single();
        Assert.AreEqual(1, record.leaks.Single().leaks);

        GameManager.Instance.Win();
        yield return null;
        Assert.AreEqual("win", PlayLog.Read().records.Single().result, "the same record, finished");
    }

    [UnityTest]
    public IEnumerator Title_Opens_The_Campaign_Maps_And_Can_Hide_The_Classic_Items()
    {
        yield return Load(SceneFlow.TitleScene);
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.IsTrue(menu.classicOnly.All(o => o.activeInHierarchy), "desktop keeps Training and the AI");
        float height = menu.card.sizeDelta.y;
        menu.HideClassic();
        Assert.IsFalse(menu.classicOnly.Any(o => o.activeInHierarchy));
        Assert.AreEqual(height - menu.shift, menu.card.sizeDelta.y);

        Object.FindFirstObjectByType<SceneFlow>().PlayMap("Map2");
        yield return null;
        yield return null;
        Assert.AreEqual("Map2", SceneManager.GetActiveScene().name);
    }
}
