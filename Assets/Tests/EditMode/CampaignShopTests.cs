using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The campaign's own shop and build bar, the "new" card, and the prefabs of the phase 4 turrets.
/// Needs the generated scenes: run SceneBuilder.Build first.
/// </summary>
public class CampaignShopTests
{
    private static readonly CampaignTurret[] New = { CampaignTurret.RepairStation, CampaignTurret.Railgun, CampaignTurret.Frost };

    private static IEnumerable<MapDefinition> Maps { get { return MapDefinition.All.Where(m => m.isCampaign); } }

    [Test]
    public void Each_Map_Offers_Exactly_Its_Listed_Turrets()
    {
        foreach (MapDefinition def in Maps)
        {
            EditorSceneManager.OpenScene(def.scene, OpenSceneMode.Single);
            var shop = Object.FindFirstObjectByType<CampaignShop>();
            var bar = Object.FindFirstObjectByType<CampaignBuildBar>();
            TurretUpgrades.Track[] tracks = Object.FindFirstObjectByType<TurretUpgrades>().tracks;
            CollectionAssert.AreEqual(MapUnlocks.For(def.id), shop.items.Select(i => i.kind), def.id);
            CollectionAssert.AreEqual(MapUnlocks.For(def.id), tracks.Select(t => t.kind), def.id);
            Assert.AreSame(shop, bar.shop);
            Assert.AreEqual(shop.items.Length, bar.cards.Length);
            for (int i = 0; i < tracks.Length; i++)
            {
                Assert.AreSame(tracks[i].levels[0], shop.items[i].blueprint.prefab, tracks[i].name);
                Assert.AreEqual(tracks[i].baseCost, shop.items[i].blueprint.cost, tracks[i].name);
                Assert.AreEqual("$" + tracks[i].baseCost, bar.cards[i].cost.text);
            }
            Assert.IsNull(Object.FindFirstObjectByType<BuildBar>(FindObjectsInactive.Include), "one build bar only");
        }
    }

    [Test]
    public void The_Classic_Scene_Keeps_Its_Own_Shop_And_Bar()
    {
        EditorSceneManager.OpenScene(MapDefinition.Classic.scene, OpenSceneMode.Single);
        Assert.IsNotNull(Object.FindFirstObjectByType<Shop>());
        Assert.AreEqual(3, Object.FindFirstObjectByType<BuildBar>().cards.Length);
        Assert.IsNull(Object.FindFirstObjectByType<CampaignShop>());
        Assert.IsNull(Object.FindFirstObjectByType<CampaignBuildBar>());
        Assert.IsNull(Object.FindFirstObjectByType<NewTurretCard>(FindObjectsInactive.Include));
    }

    [Test]
    public void Every_New_Turret_Has_Three_Level_Prefabs_With_Its_Numbers()
    {
        foreach (CampaignTurret kind in New)
        {
            TurretStats stats = TurretStats.For(kind);
            string name = kind == CampaignTurret.RepairStation ? "RepairTurret" : kind + "Turret";
            for (int level = 1; level <= TurretSpec.MaxLevel; level++)
            {
                string label = kind + " level " + level;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    MapDefinition.SharedFolder + "/Prefabs/" + name + (level > 1 ? "_L" + level : "") + ".prefab");
                Assert.IsNotNull(prefab, label);
                var turret = prefab.GetComponent<Turret>();
                Assert.AreEqual(stats.Range(level), turret.range, 1e-4f, label);
                Assert.IsNotNull(turret.partToRotate, label);
                Assert.IsFalse(turret.useLaser, label);
                Assert.IsNotNull(prefab.GetComponent<TurretVisual>(), label + " has its model");
                Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true), label);
                Assert.Greater(TurretSpec.For(kind).SecondsFor(level), 0f, label);
                Assert.Greater(TurretSpec.For(kind).MaxHealth(level), 0f, label);
                Assert.AreEqual(TurretStats.Fires(kind), turret.enabled, label + ": a support turret never shoots");
                Assert.AreEqual(kind == CampaignTurret.RepairStation, prefab.GetComponent<RepairField>() != null, label);
                Assert.AreEqual(kind == CampaignTurret.Frost, prefab.GetComponent<SlowField>() != null, label);
                if (stats.Damage(level) > 0f)
                {
                    Assert.AreEqual(stats.FireRate(level), turret.fireRate, 1e-4f, label);
                    Assert.AreEqual((int)stats.Damage(level), turret.bulletPrefab.GetComponent<Bullet>().damage, label);
                }
            }
        }
    }

    // the canvas is 1920 wide at UI size 100% on a 16:9 screen, and narrower at a larger UI size
    [TestCase(1f)]
    [TestCase(1.15f)]
    public void The_Cards_Stay_Clear_Of_The_Hint_And_The_Next_Wave_Button(float uiScale)
    {
        float width = 1920f / uiScale;
        foreach (MapDefinition def in Maps)
        {
            EditorSceneManager.OpenScene(def.scene, OpenSceneMode.Single);
            Transform ui = GameObject.Find("Canvas").transform;
            var bar = (RectTransform)ui.Find("BuildBar");
            var hint = (RectTransform)ui.Find("Hint");
            var next = (RectTransform)ui.Find("Next wave");
            AssertClear(def.id, bar.rect.width, bar.anchoredPosition.x, width, hint, next);
            // room for all six, which come with Map3
            if (def.id != "map1") AssertClear("six cards", 6 * 174f - 10f, bar.anchoredPosition.x, width, hint, next);
            foreach (RectTransform card in bar)
            {
                Assert.LessOrEqual(Mathf.Abs(card.anchoredPosition.x) + card.rect.width / 2f, bar.rect.width / 2f + 0.01f, card.name);
                foreach (TMP_Text label in card.GetComponentsInChildren<TMP_Text>(true))
                    Assert.LessOrEqual(label.GetPreferredValues().x, label.rectTransform.rect.width + 0.5f, def.id + " " + card.name + "/" + label.name);
            }
        }
    }

    private static void AssertClear(string what, float barWidth, float offset, float width, RectTransform hint, RectTransform next)
    {
        float left = width / 2f + offset - barWidth / 2f, right = left + barWidth;
        Assert.GreaterOrEqual(left, hint.anchoredPosition.x + hint.rect.width, what + " over the hint");
        Assert.LessOrEqual(right, width + next.anchoredPosition.x - next.rect.width, what + " over Next wave");
    }

    [Test]
    public void The_New_Card_Names_The_Turrets_Seen_First()
    {
        foreach (MapDefinition def in Maps)
        {
            EditorSceneManager.OpenScene(def.scene, OpenSceneMode.Single);
            var card = Object.FindFirstObjectByType<NewTurretCard>(FindObjectsInactive.Include);
            CampaignTurret[] fresh = MapUnlocks.NewOn(def.id).ToArray();
            Assert.AreEqual(fresh.Length > 0, card != null, def.id);
            if (card == null) continue;
            TMP_Text[] labels = card.GetComponentsInChildren<TMP_Text>(true);
            string text = string.Join("\n", labels.Select(l => l.text));
            foreach (CampaignTurret kind in fresh)
            {
                StringAssert.Contains(TurretStats.For(kind).Name, text);
                StringAssert.Contains(TurretWeakness.For(kind), text);
            }
            foreach (TMP_Text label in labels)
                Assert.LessOrEqual(label.GetPreferredValues().x, label.rectTransform.rect.width + 0.5f, label.name);
        }
    }
}
