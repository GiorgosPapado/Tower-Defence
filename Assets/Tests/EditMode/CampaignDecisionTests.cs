using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pins the numbers and the scene wiring of the campaign decisions (Phase 2b): upgrade prices, sell value, the early-call
/// bonus curve, and that only campaign scenes hold the turret panel, the upgrades and the bonus (classic Main has none).
/// Pins the CURRENT numbers, not "correct" balance. Needs the generated scenes (SceneBuilder.Build).
/// Run: Unity -runTests -testPlatform EditMode -testFilter CampaignDecisionTests
/// </summary>
public class CampaignDecisionTests
{
    [TestCase(100, 2, 60)]
    [TestCase(100, 3, 90)]
    [TestCase(200, 2, 120)]
    [TestCase(200, 3, 180)]
    [TestCase(250, 2, 150)]
    [TestCase(250, 3, 225)]
    [TestCase(250, 1, 0)]
    [TestCase(250, 4, 0)]
    public void Upgrade_Prices(int baseCost, int toLevel, int expected)
    {
        Assert.AreEqual(expected, TurretUpgrades.UpgradeCost(baseCost, toLevel));
    }

    [TestCase(100, 70)]
    [TestCase(160, 112)]
    [TestCase(250, 175)]
    [TestCase(475, 332)]   // rounds down
    [TestCase(0, 0)]
    public void Sell_Value_Is_70_Percent_Rounded_Down(int spent, int expected)
    {
        Assert.AreEqual(expected, TurretRules.SellValue(spent, 1f));
    }

    [Test]
    public void Bonus_Scales_With_Time_Left_And_Is_Zero_When_The_Countdown_Is_Over()
    {
        Assert.AreEqual(WaveCallBonus.MaxBonus, WaveCallBonus.Bonus(5f, 5f));
        Assert.AreEqual(WaveCallBonus.MaxBonus, WaveCallBonus.Bonus(9f, 5f), "never above the maximum");
        Assert.AreEqual(7, WaveCallBonus.Bonus(2.5f, 5f));
        Assert.AreEqual(3, WaveCallBonus.Bonus(1f, 5f));
        Assert.AreEqual(0, WaveCallBonus.Bonus(0.1f, 5f), "rounds down");
        Assert.AreEqual(0, WaveCallBonus.Bonus(0f, 5f));
        Assert.AreEqual(0, WaveCallBonus.Bonus(-1f, 5f));
        Assert.AreEqual(0, WaveCallBonus.Bonus(3f, 0f));
        float last = 0f;
        for (float t = 0f; t <= 5f; t += 0.25f)
        {
            Assert.GreaterOrEqual(WaveCallBonus.Bonus(t, 5f), last, "bonus fell as time left rose at " + t);
            last = WaveCallBonus.Bonus(t, 5f);
        }
    }

    [Test]
    public void Campaign_Scene_Has_Panel_Upgrades_And_Bonus_With_Level_Prefabs()
    {
        EditorSceneManager.OpenScene(MapDefinition.Map1.scene, OpenSceneMode.Single);
        var upgrades = Object.FindFirstObjectByType<TurretUpgrades>();
        Assert.IsNotNull(upgrades);
        Assert.IsNotNull(Object.FindFirstObjectByType<TurretPanel>(FindObjectsInactive.Include));
        var bonus = Object.FindFirstObjectByType<WaveCallBonus>();
        Assert.IsNotNull(bonus);
        Assert.AreSame(Object.FindFirstObjectByType<WaveSpawner>(), bonus.spawner);
        var shop = Object.FindFirstObjectByType<Shop>();

        Assert.AreEqual(3, upgrades.tracks.Length);
        int[] costs = { shop.standardTurret.cost, shop.missileLauncher.cost, shop.LaserLauncher.cost };
        GameObject[] firsts = { shop.standardTurret.prefab, shop.missileLauncher.prefab, shop.LaserLauncher.prefab };
        for (int i = 0; i < 3; i++)
        {
            TurretUpgrades.Track t = upgrades.tracks[i];
            Assert.AreEqual(costs[i], t.baseCost, t.name + " price");
            Assert.AreSame(firsts[i], t.levels[0], t.name + " level 1 is the shop prefab");
            Assert.AreEqual(TurretUpgrades.MaxLevel, t.levels.Length);
            Turret baseTurret = t.levels[0].GetComponent<Turret>();
            float damage = Damage(baseTurret);
            for (int level = 2; level <= TurretUpgrades.MaxLevel; level++)
            {
                GameObject p = t.levels[level - 1];
                StringAssert.StartsWith(MapDefinition.Map1.assetFolder, AssetDatabase.GetAssetPath(p), t.name + " level " + level);
                Turret turret = p.GetComponent<Turret>();
                Assert.Greater(Damage(turret), damage, t.name + " level " + level + " must hit harder");
                Assert.Greater(turret.range, baseTurret.range, t.name + " level " + level + " range");
                Assert.Greater(p.transform.localScale.x, 1f, t.name + " level " + level + " must look different");
                damage = Damage(turret);
            }
        }
    }

    private static float Damage(Turret t)
    {
        return t.useLaser ? t.damageOverTime : t.bulletPrefab.GetComponent<Bullet>().damage;
    }

    [Test]
    public void Classic_Scene_Has_No_Panel_No_Upgrades_And_No_Bonus()
    {
        EditorSceneManager.OpenScene(MapDefinition.Classic.scene, OpenSceneMode.Single);
        Assert.IsNull(Object.FindFirstObjectByType<TurretPanel>(FindObjectsInactive.Include), "panel");
        Assert.IsNull(Object.FindFirstObjectByType<TurretUpgrades>(FindObjectsInactive.Include), "upgrades");
        Assert.IsNull(Object.FindFirstObjectByType<WaveCallBonus>(FindObjectsInactive.Include), "bonus");
        var canvas = GameObject.Find("Canvas");
        Assert.IsNull(canvas.transform.Find("TurretPanel"), "classic canvas holds no campaign card");
        // its Next-wave button still calls the plain SkipCountdown
        var next = canvas.transform.Find("Next wave").GetComponent<UnityEngine.UI.Button>();
        Assert.AreEqual("SkipCountdown", next.onClick.GetPersistentMethodName(0));
        Assert.AreEqual(1, next.onClick.GetPersistentEventCount());
    }

    [Test]
    public void Campaign_Next_Wave_Button_Calls_The_Bonus_Not_The_Plain_Skip()
    {
        EditorSceneManager.OpenScene(MapDefinition.Map1.scene, OpenSceneMode.Single);
        var next = GameObject.Find("Canvas").transform.Find("Next wave").GetComponent<UnityEngine.UI.Button>();
        Assert.AreEqual(1, next.onClick.GetPersistentEventCount());
        Assert.AreEqual("Call", next.onClick.GetPersistentMethodName(0));
        Assert.IsInstanceOf<WaveCallBonus>(next.onClick.GetPersistentTarget(0));
        var panel = Object.FindFirstObjectByType<TurretPanel>(FindObjectsInactive.Include);
        foreach (var b in new[] { panel.upgradeButton, panel.targetButton, panel.sellButton })
            Assert.AreEqual(1, b.onClick.GetPersistentEventCount(), b.name);
        Assert.IsFalse(panel.root.activeSelf, "hidden until a turret is picked");
        Assert.IsTrue(panel.gameObject.activeSelf, "its logic must run while the card is hidden");
    }
}
