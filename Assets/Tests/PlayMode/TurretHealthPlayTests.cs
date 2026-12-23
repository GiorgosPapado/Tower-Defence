using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Turret damage, repair, sale and destruction on Map1, with exact money and health.</summary>
public class TurretHealthPlayTests
{
    private TurretUpgrades upgrades;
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
        pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        PlayerStats.Money = 1000;
    }

    private void Build()
    {
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        BuildManager.instance.SelectTurretToBuild(null);
    }

    [UnityTest]
    public IEnumerator Damage_Repair_And_Sale_Are_Exact()
    {
        yield return Load();
        var panel = Object.FindFirstObjectByType<TurretPanel>();
        Build();
        upgrades.Advance(pad, 100f);
        TurretCondition c = upgrades.Get(pad).condition;
        Construction site = pad.turret.GetComponent<Construction>();
        yield return null;
        Assert.IsNull(site.Bar, "no bar while unhurt");
        panel.Select(pad);
        Assert.AreEqual("No damage", panel.repairLabel.text);

        Assert.AreEqual(40f, upgrades.Hit(pad, 40f).Lost, 0.001f);
        yield return null;
        Assert.IsNotNull(site.Bar);
        Assert.AreEqual(0.6f, site.Bar.fill.fillAmount, 0.001f);
        Assert.AreEqual(42, upgrades.SellValueOf(pad), "70 percent of 100, scaled by health");
        StringAssert.Contains("Repair  $16", panel.repairLabel.text);
        StringAssert.Contains("60 / 100", panel.body.text);

        panel.repairButton.onClick.Invoke();
        Assert.AreEqual(884, PlayerStats.Money);
        Assert.IsTrue(pad.turret.GetComponent<Turret>().enabled, "keeps firing");
        Assert.IsFalse(upgrades.TryRepair(pad), "one at a time");
        upgrades.Advance(pad, 3f);
        Assert.AreEqual(100f, c.Health, 0.001f);
        yield return null;
        Assert.IsNull(site.Bar);

        upgrades.Hit(pad, 50f);
        Assert.IsTrue(upgrades.Sell(pad));
        Assert.AreEqual(919, PlayerStats.Money, "sold at half health for 35");
    }

    [UnityTest]
    public IEnumerator A_Damaged_Turret_Has_One_Bar_After_Its_Upgrade_And_None_After_Its_Sale()
    {
        yield return Load();
        FirstWaveGate.Current.Release();
        Object.FindFirstObjectByType<WaveSpawner>().enabled = false;
        Build();
        upgrades.Advance(pad, 100f);
        upgrades.Hit(pad, 40f);
        Assert.IsTrue(upgrades.TryUpgrade(pad));

        // the turret's own Update finishes the upgrade, as in the game
        Time.timeScale = SimClock.DefaultTimeScale;
        for (int i = 0; i < 300 && upgrades.Get(pad).level < 2; i++) yield return null;
        Assert.AreEqual(2, upgrades.Get(pad).level);
        yield return null;
        yield return null;
        Assert.AreEqual(1, Bars(), "only the new turret's bar");

        Assert.IsTrue(upgrades.Sell(pad));
        yield return null;
        yield return null;
        Assert.AreEqual(0, Bars(), "the bar goes with the turret");
    }

    private static int Bars() { return Object.FindObjectsByType<TurretHealth>(FindObjectsSortMode.None).Length; }

    [UnityTest]
    public IEnumerator A_Destroyed_Turret_Frees_Its_Pad_And_Pays_Salvage()
    {
        yield return Load();
        Build();
        upgrades.Advance(pad, 100f);
        var panel = Object.FindFirstObjectByType<TurretPanel>();
        panel.Select(pad);

        Assert.IsFalse(upgrades.Hit(pad, 1000f).Destroyed, "one hit never destroys a full-health finished turret");
        Assert.AreEqual(1f, upgrades.Get(pad).condition.Health, 0.001f);
        TurretHit hit = upgrades.Hit(pad, 5f);
        Assert.IsTrue(hit.Destroyed);
        Assert.AreEqual(30, hit.Salvage);
        Assert.AreEqual(930, PlayerStats.Money);
        Assert.IsNull(pad.turret);
        Assert.IsNull(upgrades.Get(pad));
        yield return null;
        yield return null;
        Assert.IsFalse(panel.IsOpen);
        Assert.AreEqual(0, Object.FindObjectsByType<TurretHealth>(FindObjectsSortMode.None).Length);
        Build();
        Assert.IsNotNull(pad.turret, "the pad can be built on again");
    }
}
