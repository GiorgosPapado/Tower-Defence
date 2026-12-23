using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>The phase 4 turrets in a real scene: bought from the campaign build bar, built, upgraded and shown in the panel.</summary>
public class NewTurretPlayTests
{
    private TurretUpgrades upgrades;
    private CampaignBuildBar bar;
    private TurretPanel panel;

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private IEnumerator Load()
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync("Map2");
        yield return null;
        yield return null;
        upgrades = TurretUpgrades.Current;
        bar = Object.FindFirstObjectByType<CampaignBuildBar>();
        panel = Object.FindFirstObjectByType<TurretPanel>();
        FirstWaveGate.Current.Release();
        Object.FindFirstObjectByType<WaveSpawner>().enabled = false;   // only the test's own robots
        PlayerStats.Money = 5000;
        Time.timeScale = SimClock.DefaultTimeScale;
    }

    private static Node Pad(int index) { return Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad" + index); }

    private Node Buy(CampaignTurret kind, int pad)
    {
        int card = System.Array.FindIndex(bar.shop.items, i => i.kind == kind);
        if (card < bar.cards.Length) bar.Select(card);   // the way a click or a key does it
        else BuildManager.instance.SelectTurretToBuild(bar.shop.items[card].blueprint);
        Node node = Pad(pad);
        BuildManager.instance.BuildTurretOn(node);
        BuildManager.instance.SelectTurretToBuild(null);
        return node;
    }

    private static IEnumerator GameSeconds(float seconds)
    {
        for (float t = 0f; t < seconds - 1e-3f; t += Time.deltaTime) yield return null;
    }

    private static Enemies Dummy(Vector3 at, float armor = 0f)
    {
        var go = new GameObject("Dummy") { tag = "Enemy" };
        go.transform.position = at;
        var e = go.AddComponent<Enemies>();
        e.health = 100000f;
        e.value = 0;
        e.armor = armor;
        e.startSpeed = e.speed = 10f;
        return e;
    }

    [UnityTest]
    public IEnumerator The_Railgun_Is_Built_Fires_One_Heavy_Shot_And_Upgrades()
    {
        yield return Load();
        Node pad = Buy(CampaignTurret.Railgun, 8);
        Assert.AreEqual(4700, PlayerStats.Money);
        Enemies dummy = Dummy(pad.GetBuildPosition() + new Vector3(13f, 0f, 0f), 40f);
        yield return GameSeconds(4.7f);
        Assert.AreEqual(100000f, dummy.health, "nothing before it is built");
        yield return GameSeconds(2f);
        Assert.AreEqual(100000f - 120f, dummy.health, 0.01f, "one shot of 160 through armour 40");
        yield return GameSeconds(3f);
        Assert.AreEqual(100000f - 240f, dummy.health, 0.01f, "one shot every 3 seconds");

        panel.Select(pad);
        yield return null;
        StringAssert.Contains("Railgun", panel.title.text);
        Assert.AreEqual(TurretWeakness.For(CampaignTurret.Railgun), panel.weakness.text);
        StringAssert.Contains("160", panel.body.text);
        StringAssert.Contains("240", panel.body.text);
        Assert.IsTrue(upgrades.TryUpgrade(pad));
        Assert.AreEqual(4520, PlayerStats.Money, "level 2 costs 180");
        yield return GameSeconds(5.3f);
        Assert.AreEqual(2, upgrades.Get(pad).level);
        Assert.IsTrue(upgrades.TryUpgrade(pad));
        yield return GameSeconds(7.3f);
        StringAssert.StartsWith("RailgunTurret_L3", pad.turret.name);
        Assert.AreEqual(160f, upgrades.Get(pad).condition.MaxHealth, 0.01f);
    }

    [UnityTest]
    public IEnumerator The_Frost_Tower_Slows_All_In_Range_Once_Built_And_Never_Weakens_A_Laser()
    {
        yield return Load();
        CampaignHarness.OfferAll();   // no map lists it before Map3
        Node pad = Buy(CampaignTurret.Frost, 8);
        Enemies a = Dummy(pad.GetBuildPosition() + new Vector3(2f, 0f, 0f)), b = Dummy(pad.GetBuildPosition() + new Vector3(-3f, 0f, 0f));
        Enemies far = Dummy(pad.GetBuildPosition() + new Vector3(7f, 0f, 0f));
        yield return GameSeconds(3.7f);
        Assert.AreEqual(10f, a.speed, "nothing before it is built");
        yield return GameSeconds(1f);
        Assert.AreEqual(6.5f, a.speed, 1e-3f);
        Assert.AreEqual(6.5f, b.speed, 1e-3f);
        Assert.AreEqual(10f, far.speed);
        Assert.AreEqual(100000f, a.health, "no damage");

        // a Laser next to it: its target keeps the full 50% in every frame
        Node laser = Buy(CampaignTurret.Laser, 9);
        upgrades.Advance(laser, 100f);
        a.transform.position = laser.GetBuildPosition() + new Vector3(0f, 0f, -2f);
        yield return GameSeconds(1f);
        Assert.Less(a.health, 100000f, "the Laser has it");
        for (int i = 0; i < 60; i++)
        {
            Assert.AreEqual(5f, a.speed, 1e-3f, "frame " + i);
            yield return null;
        }

        Assert.IsTrue(upgrades.Sell(laser));
        Assert.IsTrue(upgrades.TryUpgrade(pad));
        yield return GameSeconds(1f);
        Assert.AreEqual(10f, b.speed, "no slow while it is upgraded");
        yield return GameSeconds(4f);
        Assert.AreEqual(6f, b.speed, 1e-3f, "level 2 slows by 40%");
    }

    [UnityTest]
    public IEnumerator The_Repair_Station_Heals_Only_Finished_Turrets_In_Range()
    {
        yield return Load();
        // pads 0, 1 and 2 are 6.7, 0 and 8.5 units from pad 1; pads 6, 8 and 9 stand close together
        Node station = Buy(CampaignTurret.RepairStation, 8), near = Buy(CampaignTurret.Standard, 9), far = Buy(CampaignTurret.Standard, 0);
        upgrades.Advance(near, 100f);
        upgrades.Advance(far, 100f);
        upgrades.Hit(near, 50f);
        upgrades.Hit(far, 50f);
        yield return GameSeconds(3.7f);
        Assert.AreEqual(50f, upgrades.Get(near).condition.Health, 0.001f, "nothing before it is built");
        yield return GameSeconds(0.5f);
        float before = upgrades.Get(near).condition.Health;
        yield return GameSeconds(2f);
        Assert.AreEqual(10f, upgrades.Get(near).condition.Health - before, 0.3f, "5 per second");
        Assert.AreEqual(50f, upgrades.Get(far).condition.Health, 0.001f, "out of range");

        upgrades.Hit(station, 30f);
        upgrades.Sell(near);
        Node building = Buy(CampaignTurret.Laser, 9);
        upgrades.Hit(building, 20f);
        float unfinished = upgrades.Get(building).condition.Health;
        yield return GameSeconds(1f);
        Assert.AreEqual(unfinished, upgrades.Get(building).condition.Health, "not a turret still being built");
        Assert.AreEqual(70f, upgrades.Get(station).condition.Health, 0.001f, "not itself");
        Assert.IsFalse(station.turret.GetComponent<Turret>().enabled, "it never shoots");
    }

    [UnityTest]
    public IEnumerator The_Panel_Shows_Every_Turrets_Weakness_On_One_Line()
    {
        yield return Load();
        CampaignHarness.OfferAll();
        Time.timeScale = 0f;
        int pad = 0;
        foreach (CampaignShop.Item item in bar.shop.items)
        {
            Node node = Pad(pad++);
            BuildManager.instance.SelectTurretToBuild(item.blueprint);
            BuildManager.instance.BuildTurretOn(node);
            BuildManager.instance.SelectTurretToBuild(null);
            panel.Select(node);
            Assert.AreEqual(TurretWeakness.For(item.kind), panel.weakness.text);
            Assert.LessOrEqual(panel.weakness.GetPreferredValues().x, panel.weakness.rectTransform.rect.width, item.kind.ToString());
            string[] rows = panel.body.text.Split('\n');
            panel.body.ForceMeshUpdate();
            Assert.AreEqual(rows.Length, panel.body.textInfo.lineCount, "no row wraps: " + panel.body.text);
            Assert.LessOrEqual(panel.body.preferredHeight, panel.body.rectTransform.rect.height + 0.5f, "too tall");
            foreach (TMPro.TMP_Text label in new[] { panel.upgradeLabel, panel.repairLabel, panel.targetLabel, panel.sellLabel })
                Assert.LessOrEqual(label.GetPreferredValues().x, label.rectTransform.rect.width, item.kind + " " + label.text);
        }
    }

    [UnityTest]
    public IEnumerator The_New_Card_Goes_When_A_Turret_Is_Picked()
    {
        yield return Load();
        var card = Object.FindFirstObjectByType<NewTurretCard>();
        Assert.IsNotNull(card, "shown at the start of Map2");
        yield return null;
        Assert.IsTrue(card.gameObject.activeSelf);
        bar.Select(0);
        yield return null;
        Assert.IsFalse(card.gameObject.activeSelf);
    }
}
