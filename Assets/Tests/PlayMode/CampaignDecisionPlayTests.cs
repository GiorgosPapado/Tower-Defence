using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Campaign decisions inside a run (Phase 2b) on Map1: exact money after build, upgrade and sell, no upgrade without
/// money, a sold pad can be rebuilt, a targeting change is used at the next retarget, and the early-call bonus is paid
/// once per wave, scales with the time left and is zero once the countdown has ended. Everything goes through the
/// panel's buttons or the services behind them, not through private state.
/// Needs the generated scenes (SceneBuilder.Build). Run: Unity -runTests -testPlatform PlayMode -testFilter CampaignDecisionPlayTests
/// </summary>
public class CampaignDecisionPlayTests
{
    private Node pad2, pad3;
    private Shop shop;
    private WaveSpawner spawner;
    private TurretUpgrades upgrades;
    private TurretPanel panel;

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private IEnumerator Load(bool spawning = false)
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        DicePanel.Off = true;   // fixed money and speeds: no die in these tests
        yield return SceneManager.LoadSceneAsync("Map1");
        yield return null;
        yield return null;
        spawner = Object.FindFirstObjectByType<WaveSpawner>();
        FirstWaveGate.Current.Release();   // these tests drive the spawner themselves
        spawner.enabled = spawning;
        shop = Object.FindFirstObjectByType<Shop>();
        upgrades = TurretUpgrades.Current;
        panel = Object.FindFirstObjectByType<TurretPanel>(FindObjectsInactive.Include);
        var nodes = new System.Collections.Generic.Dictionary<string, Node>();
        foreach (Node n in Object.FindObjectsByType<Node>(FindObjectsSortMode.None)) nodes[n.name] = n;
        pad2 = nodes["Pad2"];
        pad3 = nodes["Pad3"];
    }

    private void Build(TurretBlueprint bp, Node node)
    {
        BuildManager.instance.SelectTurretToBuild(bp);
        BuildManager.instance.BuildTurretOn(node);
        BuildManager.instance.SelectTurretToBuild(null);
        Finish(node);
    }

    // skips the build or upgrade time (BuildTimePlayTests covers the timing itself)
    private void Finish(Node node) { upgrades.Advance(node, 100f); }

    private bool Upgrade(Node node)
    {
        bool started = upgrades.TryUpgrade(node);
        Finish(node);
        return started;
    }

    [UnityTest]
    public IEnumerator Money_Is_Exact_After_Build_Upgrade_Sell_And_Rebuild()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.standardTurret, pad2);
        Assert.AreEqual(900, PlayerStats.Money, "build");
        Assert.AreEqual(100, upgrades.Get(pad2).spent);

        Assert.IsTrue(Upgrade(pad2));
        Assert.AreEqual(830, PlayerStats.Money, "level 2 costs 70");
        Assert.AreEqual(2, upgrades.Get(pad2).level);
        StringAssert.StartsWith("StandardTurret_L2", pad2.turret.name);
        Assert.IsTrue(Upgrade(pad2));
        Assert.AreEqual(710, PlayerStats.Money, "level 3 costs 120");
        StringAssert.StartsWith("StandardTurret_L3", pad2.turret.name);
        Assert.IsFalse(upgrades.TryUpgrade(pad2), "no level 4");
        Assert.AreEqual(710, PlayerStats.Money);
        Assert.AreEqual(290, upgrades.Get(pad2).spent);

        Assert.IsTrue(upgrades.Sell(pad2));
        Assert.AreEqual(710 + 203, PlayerStats.Money, "70% of the 290 spent");
        Assert.IsNull(pad2.turret);
        Assert.IsNull(upgrades.Get(pad2));

        Build(shop.standardTurret, pad2);
        Assert.AreEqual(913 - 100, PlayerStats.Money, "a sold pad can be rebuilt");
        Assert.IsNotNull(pad2.turret.GetComponent<Turret>());
        Assert.AreEqual(1, upgrades.Get(pad2).level);
        Assert.AreEqual(100, upgrades.Get(pad2).spent, "the new turret starts its own tally");
    }

    [UnityTest]
    public IEnumerator Panel_Shows_Each_Levels_Stats_In_Rows_That_Fit()
    {
        yield return Load();
        PlayerStats.Money = 5000;
        TurretBlueprint[] kinds = { shop.standardTurret, shop.missileLauncher, shop.LaserLauncher };
        foreach (TurretBlueprint kind in kinds)
        {
            Build(kind, pad2);
            panel.Select(pad2);
            for (int level = 1; level <= TurretUpgrades.MaxLevel; level++)
            {
                if (level > 1) { panel.Upgrade(); Finish(pad2); panel.Select(pad2); }
                Turret turret = pad2.turret.GetComponent<Turret>();
                string[] rows = panel.body.text.Split('\n');
                Assert.AreEqual(turret.useLaser ? 4 : 5, rows.Length, panel.body.text);
                string damage = turret.useLaser ? turret.damageOverTime.ToString()
                    : turret.bulletPrefab.GetComponent<Bullet>().damage.ToString();
                StringAssert.Contains("<pos=45%>" + damage, rows[1], kind.prefab.name + " level " + level);
                StringAssert.Contains(level < TurretUpgrades.MaxLevel ? "Next" : "Top level", rows[0]);

                panel.body.ForceMeshUpdate();
                Assert.AreEqual(rows.Length, panel.body.textInfo.lineCount, "no row wraps: " + panel.body.text);
                Assert.LessOrEqual(panel.body.textBounds.max.x, panel.body.rectTransform.rect.xMax + 0.5f, "too wide");
                Assert.LessOrEqual(panel.body.preferredHeight, panel.body.rectTransform.rect.height + 0.5f, "too tall");
            }
            Time.timeScale = 0f;   // no wave meanwhile
            yield return new WaitForSecondsRealtime(1f);   // Sell pauses after a step finishes
            yield return null;
            panel.Sell();
            Assert.IsNull(pad2.turret);
        }
    }

    [UnityTest]
    public IEnumerator The_Range_Ring_Follows_The_Upgraded_Turret()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        var inspector = Object.FindFirstObjectByType<BoardInspector>();
        Build(shop.standardTurret, pad2);
        inspector.InspectPad(pad2);
        inspector.Preview(null);
        float Radius() { return inspector.ring.GetPosition(0).x - pad2.turret.transform.position.x; }
        float before = Radius();

        Assert.IsTrue(Upgrade(pad2));
        yield return null;   // the old turret is gone
        inspector.Preview(null);
        Assert.IsTrue(inspector.ring.enabled);
        Assert.AreEqual(pad2.turret.GetComponent<Turret>().range, Radius(), 0.001f);
        Assert.Greater(Radius(), before);

        Assert.IsTrue(upgrades.Sell(pad2));
        inspector.Preview(null);
        Assert.IsFalse(inspector.ring.enabled, "no ring after selling");
    }

    [UnityTest]
    public IEnumerator Sell_At_Level_One_Refunds_70_Percent_Of_Each_Turret_Kind()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.missileLauncher, pad2);   // 200
        Build(shop.LaserLauncher, pad3);     // 250
        Assert.AreEqual(550, PlayerStats.Money);
        upgrades.Sell(pad2);
        Assert.AreEqual(550 + 140, PlayerStats.Money);
        upgrades.Sell(pad3);
        Assert.AreEqual(690 + 175, PlayerStats.Money);
        Assert.IsFalse(upgrades.Sell(pad3), "nothing left to sell");
        Assert.AreEqual(865, PlayerStats.Money);
    }

    [UnityTest]
    public IEnumerator No_Upgrade_Without_Money_And_Nothing_Is_Taken()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.standardTurret, pad2);
        PlayerStats.Money = 69;
        Assert.IsFalse(upgrades.TryUpgrade(pad2));
        Assert.AreEqual(69, PlayerStats.Money);
        Assert.AreEqual(1, upgrades.Get(pad2).level);
        PlayerStats.Money = 70;
        Assert.IsTrue(Upgrade(pad2));
        Assert.AreEqual(0, PlayerStats.Money, "exactly enough");
        Assert.IsFalse(upgrades.TryUpgrade(pad3), "an empty pad has nothing to upgrade");
    }

    [UnityTest]
    public IEnumerator Panel_Buttons_Do_The_Same_As_The_Services_And_Clicking_A_Pad_Opens_It()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.standardTurret, pad2);
        Assert.IsFalse(panel.root.activeSelf);

        // a ray through the pad finds it, as a mouse click would
        Camera cam = Camera.main;
        Vector3 screen = cam.WorldToScreenPoint(pad2.GetBuildPosition());
        Assert.AreSame(pad2, panel.NodeAt(cam.ScreenPointToRay(screen)), "the click ray must hit the pad");
        panel.Select(panel.NodeAt(cam.ScreenPointToRay(screen)));
        yield return null;
        Assert.IsTrue(panel.root.activeSelf);
        StringAssert.Contains("LV 1", panel.title.text);
        StringAssert.Contains("$70", panel.upgradeLabel.text);
        StringAssert.Contains("+$70", panel.sellLabel.text);
        StringAssert.Contains("Closest", panel.targetLabel.text);

        panel.upgradeButton.onClick.Invoke();
        Assert.AreEqual(830, PlayerStats.Money);
        Finish(pad2);
        yield return null;
        StringAssert.Contains("LV 2", panel.title.text);
        StringAssert.Contains("+$119", panel.sellLabel.text);   // 170 spent

        panel.targetButton.onClick.Invoke();
        StringAssert.Contains("First", panel.targetLabel.text);
        Assert.AreEqual(TargetPriority.First, pad2.turret.GetComponent<Turret>().priority);

        Time.timeScale = 0f;   // no wave meanwhile
        yield return new WaitForSecondsRealtime(1f);   // Sell pauses after a step finishes
        yield return null;
        panel.sellButton.onClick.Invoke();
        Assert.AreEqual(830 + 119, PlayerStats.Money);
        yield return null;
        Assert.IsFalse(panel.root.activeSelf, "closed after selling");

        panel.Select(pad3);   // an empty pad closes it too
        Assert.IsFalse(panel.IsOpen);
    }

    [UnityTest]
    public IEnumerator Panel_Upgrade_Button_Is_Off_Without_Money_And_At_The_Top_Level()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.standardTurret, pad2);
        panel.Select(pad2);
        PlayerStats.Money = 10;
        yield return null;
        Assert.IsFalse(panel.upgradeButton.interactable);
        PlayerStats.Money = 1000;
        panel.Upgrade();
        Finish(pad2);
        panel.Upgrade();
        Finish(pad2);
        yield return null;
        Assert.IsFalse(panel.upgradeButton.interactable);
        StringAssert.Contains("Fully upgraded", panel.upgradeLabel.text);
    }

    // --- targeting ---

    private static Enemies Dummy(Vector3 at, float health, float distanceToGoal)
    {
        var go = new GameObject("Dummy") { tag = "Enemy" };
        go.transform.position = at;
        var e = go.AddComponent<Enemies>();
        e.health = health;
        e.distanceToGoal = distanceToGoal;
        e.value = 0;
        return e;
    }

    private static Enemies TargetOf(Turret t)
    {
        return (Enemies)typeof(Turret).GetField("targetEnemy", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(t);
    }

    private static IEnumerator RetargetAfterHalfSecond()
    {
        float until = Time.time + 0.7f;
        int guard = 0;
        while (Time.time < until && guard++ < 2000) yield return null;
    }

    [UnityTest]
    public IEnumerator Targeting_Change_Takes_Effect_At_The_Next_Retarget_And_Survives_An_Upgrade()
    {
        yield return Load();
        PlayerStats.Money = 1000;
        Build(shop.standardTurret, pad2);
        Vector3 at = pad2.turret.transform.position;
        Enemies near = Dummy(at + new Vector3(2f, 0f, 0f), 100000f, 100f);    // closest, far from the exit
        Enemies lead = Dummy(at + new Vector3(0f, 0f, 6f), 50000f, 10f);       // nearest the exit
        Time.timeScale = SimClock.DefaultTimeScale;
        Turret turret = pad2.turret.GetComponent<Turret>();

        yield return RetargetAfterHalfSecond();
        Assert.AreSame(near, TargetOf(turret), "Closest is the default");

        upgrades.SetMode(pad2, TargetPriority.First);
        Assert.AreSame(near, TargetOf(turret), "nothing changes before the next retarget");
        yield return RetargetAfterHalfSecond();
        Assert.AreSame(lead, TargetOf(turret), "First takes the enemy nearest the exit");

        upgrades.SetMode(pad2, TargetPriority.Strongest);
        yield return RetargetAfterHalfSecond();
        Assert.AreSame(near, TargetOf(turret), "Strongest takes the most health (100000 vs 50000)");

        upgrades.SetMode(pad2, TargetPriority.First);
        PlayerStats.Money = 500;
        Assert.IsTrue(Upgrade(pad2));
        Assert.AreEqual(TargetPriority.First, pad2.turret.GetComponent<Turret>().priority, "an upgrade keeps the mode");
        yield return RetargetAfterHalfSecond();
        Assert.AreSame(lead, TargetOf(pad2.turret.GetComponent<Turret>()));
        Object.Destroy(near.gameObject);
        Object.Destroy(lead.gameObject);
    }

    // --- early-call bonus ---

    private void SetCountdown(float seconds)
    {
        typeof(WaveSpawner).GetField("countdown", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(spawner, seconds);
    }

    private void SetWaveNumber(int number)
    {
        typeof(WaveSpawner).GetField("waveIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(spawner, number);
    }

    [UnityTest]
    public IEnumerator No_Bonus_Before_The_First_Wave_But_The_Call_Still_Starts_It()
    {
        yield return Load(spawning: true);
        WaveCallBonus bonus = WaveCallBonus.Current;
        Time.timeScale = SimClock.DefaultTimeScale;
        PlayerStats.Money = 100;
        PlayerStats.Lives = 1000;
        SetCountdown(5f);
        Assert.AreEqual(0, bonus.Offer());
        bonus.Call();
        Assert.AreEqual(100, PlayerStats.Money);
        Assert.AreEqual(0, bonus.Calls, "not an early call for the tutorial either");
        int guard = 0;
        while (spawner.WaveNumber < 1 && guard++ < 60) yield return null;
        Assert.AreEqual(1, spawner.WaveNumber, "sent at once, not after the countdown");
    }

    [UnityTest]
    public IEnumerator Early_Call_Bonus_Scales_With_Time_Left_And_Is_Zero_After_The_Countdown()
    {
        yield return Load();
        WaveCallBonus bonus = WaveCallBonus.Current;
        Assert.IsNotNull(bonus);
        float window = spawner.timeBetweenWaves;
        Assert.AreEqual(5f, window);
        SetWaveNumber(1);

        PlayerStats.Money = 100;
        SetCountdown(window);
        Assert.AreEqual(15, bonus.Offer(), "full break left");
        SetCountdown(2.5f);
        Assert.AreEqual(7, bonus.Offer(), "half the break left");
        SetCountdown(1f);
        Assert.AreEqual(3, bonus.Offer());
        SetCountdown(0f);
        Assert.AreEqual(0, bonus.Offer(), "countdown over");

        // pays once: a second press for the same wave pays nothing
        SetCountdown(2.5f);
        bonus.Call();
        Assert.AreEqual(107, PlayerStats.Money);
        Assert.AreEqual(7, bonus.TotalPaid);
        SetCountdown(4f);
        bonus.Call();
        Assert.AreEqual(107, PlayerStats.Money, "paid once for this wave");
        Assert.AreEqual(0, bonus.Offer());
    }

    [UnityTest]
    public IEnumerator Early_Call_Pays_Again_For_The_Next_Wave_But_Not_While_Spawning_Or_After_The_Countdown()
    {
        yield return Load(spawning: true);
        WaveCallBonus bonus = WaveCallBonus.Current;
        Time.timeScale = SimClock.DefaultTimeScale;
        PlayerStats.Money = 100;
        PlayerStats.Lives = 1000;   // nothing defends the road in this test

        bonus.Call();   // wave 1: sent without a bonus
        int guard = 0;
        while (!spawner.IsSpawning && guard++ < 600) yield return null;
        Assert.IsTrue(spawner.IsSpawning, "the call must start the wave");
        Assert.AreEqual(1, spawner.WaveNumber);

        int before = PlayerStats.Money;
        bonus.Call();
        Assert.AreEqual(before, PlayerStats.Money, "nothing while a wave is spawning");

        guard = 0;
        while (spawner.IsSpawning && guard++ < 3000) yield return null;
        Assert.IsFalse(spawner.IsSpawning);
        yield return null;
        int offer = bonus.Offer();
        Assert.Greater(offer, 0, "the countdown of wave 2 is running");
        before = PlayerStats.Money;
        bonus.Call();
        Assert.AreEqual(before + offer, PlayerStats.Money, "wave 2 pays its own bonus");

        // a wave that starts on its own countdown pays nothing afterwards
        guard = 0;
        while (spawner.WaveNumber < 3 && guard++ < 6000) yield return null;
        Assert.AreEqual(3, spawner.WaveNumber);
        guard = 0;
        while (spawner.IsSpawning && guard++ < 3000) yield return null;
        SetCountdown(0f);
        before = PlayerStats.Money;
        bonus.Call();
        Assert.AreEqual(before, PlayerStats.Money, "no bonus at zero time left");
        Assert.AreEqual(offer, bonus.TotalPaid);
    }
}
