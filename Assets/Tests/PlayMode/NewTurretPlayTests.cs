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
