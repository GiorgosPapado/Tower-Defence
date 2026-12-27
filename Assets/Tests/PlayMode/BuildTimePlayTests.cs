using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Build and upgrade time on Map1: a busy turret does nothing, money is exact after build, upgrade and cancel, timers
/// run on game time, the first wave waits for a finished turret, and classic turrets are unchanged.
/// </summary>
public class BuildTimePlayTests
{
    private TurretUpgrades upgrades;
    private Shop shop;
    private Node pad;

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private IEnumerator Load()
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync("Map1");
        yield return null;
        yield return null;
        upgrades = TurretUpgrades.Current;
        shop = Object.FindFirstObjectByType<Shop>();
        pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        PlayerStats.Money = 1000;
    }

    private void Build(TurretBlueprint kind)
    {
        BuildManager.instance.SelectTurretToBuild(kind);
        BuildManager.instance.BuildTurretOn(pad);
        BuildManager.instance.SelectTurretToBuild(null);
    }

    private static IEnumerator GameSeconds(float seconds)
    {
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; t < seconds - 1e-3f; t += Time.deltaTime) yield return null;
    }

    private static Enemies Dummy(Vector3 at)
    {
        var go = new GameObject("Dummy") { tag = "Enemy" };
        go.transform.position = at;
        var e = go.AddComponent<Enemies>();
        e.health = 100000f;
        e.value = 0;
        return e;
    }

    private Construction Site { get { return pad.turret.GetComponent<Construction>(); } }

    [UnityTest]
    public IEnumerator Nothing_Fires_Until_It_Is_Built_And_An_Upgrading_Turret_Deals_No_Damage()
    {
        yield return Load();
        FirstWaveGate.Current.Release();
        Object.FindFirstObjectByType<WaveSpawner>().enabled = false;   // only the dummy to shoot at
        foreach (TurretBlueprint kind in new[] { shop.standardTurret, shop.LaserLauncher })
        {
            Build(kind);
            Enemies dummy = Dummy(pad.GetBuildPosition() + new Vector3(2f, 0f, 0f));
            Turret turret = pad.turret.GetComponent<Turret>();
            float build = TurretSpec.For(turret.useLaser ? CampaignTurret.Laser : CampaignTurret.Standard).SecondsFor(1);

            Assert.IsNotNull(Site.Ring, "a ring over the new turret");
            yield return GameSeconds(build - 0.3f);
            Assert.AreEqual(100000f, dummy.health, "nothing before it is finished");
            yield return GameSeconds(2f);
            Assert.Less(dummy.health, 100000f, "fires once finished");
            Assert.IsTrue(turret.enabled);
            Assert.IsNull(Site.Ring);

            Assert.IsTrue(upgrades.TryUpgrade(pad));
            yield return GameSeconds(1.5f);   // bullets already in the air land
            float health = dummy.health;
            yield return GameSeconds(1f);
            Assert.AreEqual(health, dummy.health, "no damage while upgrading");
            Assert.IsFalse(turret.enabled);
            if (turret.useLaser) Assert.IsFalse(turret.lineRenderer.enabled, "the beam is hidden");
            Assert.AreEqual(1, upgrades.Get(pad).level, "the old level until it finishes");
            yield return GameSeconds(8f);
            Assert.AreEqual(2, upgrades.Get(pad).level);
            StringAssert.Contains("_L2", pad.turret.name);
            Assert.Less(dummy.health, health);

            Object.Destroy(dummy.gameObject);
            Assert.IsTrue(upgrades.Sell(pad));
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator Money_Is_Exact_After_Build_Upgrade_And_Cancel()
    {
        yield return Load();
        var panel = Object.FindFirstObjectByType<TurretPanel>();
        Build(shop.standardTurret);
        Assert.AreEqual(900, PlayerStats.Money);
        panel.Select(pad);
        StringAssert.Contains("Building", panel.upgradeLabel.text);
        StringAssert.Contains("Cancel  +$100", panel.sellLabel.text);
        Assert.IsFalse(upgrades.TryUpgrade(pad), "not while building");
        Assert.AreEqual(900, PlayerStats.Money);
        panel.sellButton.onClick.Invoke();
        Assert.AreEqual(1000, PlayerStats.Money, "a cancelled build is refunded in full");
        Assert.IsNull(pad.turret);
        yield return null;
        Assert.AreEqual(0, Object.FindObjectsByType<ProgressRing>(FindObjectsSortMode.None).Length, "the ring goes too");

        Build(shop.standardTurret);
        upgrades.Advance(pad, 100f);
        panel.Select(pad);
        StringAssert.Contains("offline 3 s", panel.upgradeLabel.text);
        Assert.IsTrue(upgrades.TryUpgrade(pad));
        Assert.AreEqual(830, PlayerStats.Money, "paid at the start");
        yield return null;
        StringAssert.Contains("Offline for", panel.upgradeLabel.text);
        StringAssert.Contains("Cancel  +$70", panel.sellLabel.text);
        panel.sellButton.onClick.Invoke();
        Assert.AreEqual(900, PlayerStats.Money, "the cancelled upgrade is refunded");
        Assert.IsNotNull(pad.turret, "the old level stays");
        Assert.IsTrue(pad.turret.GetComponent<Turret>().enabled, "and works");
        Assert.AreEqual(1, upgrades.Get(pad).level);
        Assert.AreEqual(100, upgrades.Get(pad).spent);
        Assert.IsFalse(upgrades.TryCancel(pad), "nothing left to cancel");

        Assert.IsTrue(upgrades.TryUpgrade(pad));
        upgrades.Advance(pad, 100f);
        Assert.AreEqual(830, PlayerStats.Money);
        Assert.AreEqual(170, upgrades.Get(pad).spent);
        Assert.AreEqual(119, upgrades.SellValueOf(pad));
    }

    [UnityTest]
    public IEnumerator A_Cancel_Click_Never_Sells_When_The_Step_Has_Just_Finished()
    {
        yield return Load();
        Time.timeScale = 0f;   // no wave during the real-time waits; the pause must run on real time
        var panel = Object.FindFirstObjectByType<TurretPanel>();
        Build(shop.standardTurret);
        panel.Select(pad);
        StringAssert.Contains("Cancel", panel.sellLabel.text);
        upgrades.Advance(pad, 100f);
        panel.sellButton.onClick.Invoke();   // the label still says Cancel
        Assert.IsNotNull(pad.turret, "the click was meant as Cancel");
        Assert.AreEqual(900, PlayerStats.Money);
        yield return null;
        StringAssert.Contains("Sell", panel.sellLabel.text);
        Assert.IsFalse(panel.sellButton.interactable, "shown disabled for a moment");
        panel.sellButton.onClick.Invoke();
        Assert.IsNotNull(pad.turret, "too soon after the change");

        yield return new WaitForSecondsRealtime(1f);
        yield return null;
        Assert.IsTrue(panel.sellButton.interactable);

        // a double click on Cancel must not sell the turret either
        Assert.IsTrue(upgrades.TryUpgrade(pad));
        yield return null;
        Assert.IsTrue(panel.sellButton.interactable, "Cancel is always on");
        panel.sellButton.onClick.Invoke();
        panel.sellButton.onClick.Invoke();
        Assert.IsNotNull(pad.turret);
        Assert.AreEqual(900, PlayerStats.Money);

        yield return new WaitForSecondsRealtime(1f);
        yield return null;
        panel.sellButton.onClick.Invoke();
        Assert.IsNull(pad.turret, "a real Sell click still sells");
        Assert.AreEqual(970, PlayerStats.Money);
    }

    [UnityTest]
    public IEnumerator Timers_Stop_On_Pause_And_Follow_Game_Speed()
    {
        yield return Load();
        Build(shop.missileLauncher);
        TurretCondition c = upgrades.Get(pad).condition;
        Time.timeScale = 0f;
        for (int i = 0; i < 30; i++) yield return null;
        Assert.AreEqual(4f, c.SecondsLeft, 0.001f, "paused");

        foreach (float speed in new[] { 1f, 3f })
        {
            Time.timeScale = speed;
            yield return null;
            float left = c.SecondsLeft, start = Time.time;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(Time.time - start, left - c.SecondsLeft, 0.001f, "game time at speed " + speed);
        }
    }

    [UnityTest]
    public IEnumerator The_First_Wave_Waits_For_A_Finished_Turret_And_Cancelling_Keeps_The_Wait()
    {
        yield return Load();
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Build(shop.standardTurret);
        yield return GameSeconds(1f);
        Assert.IsTrue(FirstWaveGate.Current.Waiting, "placed is not finished");
        Assert.IsTrue(upgrades.TryCancel(pad));
        yield return GameSeconds(5f);
        Assert.IsTrue(FirstWaveGate.Current.Waiting, "cancelled");
        Assert.IsFalse(spawner.enabled);
        Assert.AreEqual(0, spawner.WaveNumber);

        Build(shop.standardTurret);
        yield return GameSeconds(2.2f);
        Assert.IsFalse(FirstWaveGate.Current.Waiting);
        yield return GameSeconds(6f);
        Assert.AreEqual(1, spawner.WaveNumber);
    }

    [UnityTest]
    public IEnumerator Classic_Turrets_Fire_At_Once_And_Have_No_Construction()
    {
        yield return Load();
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        yield return null;
        Assert.IsNull(TurretUpgrades.Current);
        PlayerStats.Money = 1000;
        pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.turret == null);
        Build(Object.FindFirstObjectByType<Shop>().standardTurret);
        Assert.IsTrue(pad.turret.GetComponent<Turret>().enabled);
        Enemies dummy = Dummy(pad.GetBuildPosition() + new Vector3(2f, 0f, 0f));
        yield return GameSeconds(1f);
        Assert.Less(dummy.health, 100000f);
        foreach (System.Type type in new[] { typeof(Construction), typeof(ProgressRing), typeof(TurretHealth), typeof(TurretUpgrades) })
            Assert.AreEqual(0, Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None).Length, type.Name);
        Object.Destroy(dummy.gameObject);
    }
}
