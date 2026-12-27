using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Pins the phase 4 turret rules: stats by level, Frost slow, Repair station healing, unlock lists, weakness lines.
/// Run: Unity -runTests -testPlatform EditMode -testFilter NewTurretRulesTests
/// </summary>
public class NewTurretRulesTests
{
    private readonly List<GameObject> made = new List<GameObject>();

    [TearDown]
    public void DestroyMade()
    {
        foreach (GameObject go in made) Object.DestroyImmediate(go);
        made.Clear();
    }

    private Enemies Robot(float x, float startSpeed = 10f)
    {
        var go = new GameObject("robot");
        made.Add(go);
        go.transform.position = new Vector3(x, 0f, 0f);
        Enemies e = go.AddComponent<Enemies>();
        e.startSpeed = startSpeed;
        e.speed = startSpeed;
        return e;
    }

    private static TurretCondition Finished(CampaignTurret kind)
    {
        var t = new TurretCondition(TurretSpec.For(kind), 100);
        t.Tick(t.StepSeconds);
        return t;
    }

    [Test]
    public void Level_1_Stats_Match_The_Plan()
    {
        TurretStats rail = TurretStats.For(CampaignTurret.Railgun);
        Assert.AreEqual(300, rail.Price);
        Assert.AreEqual(160f, rail.Damage(1));
        Assert.AreEqual(14f, rail.Range(1));
        Assert.AreEqual(1f / 3f, rail.FireRate(1), 1e-5f);

        TurretStats repair = TurretStats.For(CampaignTurret.RepairStation);
        Assert.AreEqual(150, repair.Price);
        Assert.AreEqual(6f, repair.Range(1));
        Assert.AreEqual(5f, repair.HealPerSecond(1));
        Assert.AreEqual(0f, repair.Damage(1));

        TurretStats frost = TurretStats.For(CampaignTurret.Frost);
        Assert.AreEqual(175, frost.Price);
        Assert.AreEqual(6f, frost.Range(1));
        Assert.AreEqual(0.35f, frost.SlowPct(1));
        Assert.AreEqual(0f, frost.Damage(1));
    }

    [TestCase(CampaignTurret.Railgun)]
    [TestCase(CampaignTurret.RepairStation)]
    [TestCase(CampaignTurret.Frost)]
    public void Each_Level_Is_Stronger_And_Priced_Like_The_Other_Turrets(CampaignTurret kind)
    {
        TurretStats s = TurretStats.For(kind);
        for (int level = 2; level <= TurretSpec.MaxLevel; level++)
        {
            Assert.Greater(s.Range(level), s.Range(level - 1));
            Assert.Greater(s.Damage(level) + s.HealPerSecond(level) + s.SlowPct(level),
                s.Damage(level - 1) + s.HealPerSecond(level - 1) + s.SlowPct(level - 1));
            Assert.AreEqual(TurretUpgrades.UpgradeCost(s.Price, level), s.UpgradeCost(level));
        }
        Assert.Less(s.SlowPct(3), 0.5f);
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Range(4));
    }

    [Test]
    public void The_Classic_Turrets_Have_No_Stats_Here()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TurretStats.For(CampaignTurret.Laser));
    }

    [Test]
    public void Frost_Slows_Every_Robot_In_Range_And_No_Other()
    {
        Enemies near = Robot(1f), edge = Robot(6f), far = Robot(6.1f);
        var all = new[] { near, edge, far };

        Assert.AreEqual(2, FrostSlow.Apply(Finished(CampaignTurret.Frost), Vector3.zero, all));
        Assert.AreEqual(6.5f, near.speed, 1e-4f);
        Assert.AreEqual(6.5f, edge.speed, 1e-4f);
        Assert.AreEqual(10f, far.speed);
    }

    [Test]
    public void Frost_Keeps_Its_Own_Slow_Alive()
    {
        Enemies e = Robot(1f);
        TurretCondition tower = Finished(CampaignTurret.Frost);
        for (int frame = 0; frame < 60; frame++)
        {
            FrostSlow.Apply(tower, Vector3.zero, new[] { e });
            e.ApplySlowDecay(0.02f);
            Assert.AreEqual(6.5f, e.speed, 1e-4f, "frame " + frame);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Frost_Never_Weakens_A_Laser_Slow(bool laserFirst)
    {
        Enemies e = Robot(1f);
        TurretCondition tower = Finished(CampaignTurret.Frost);
        for (int frame = 0; frame < 60; frame++)
        {
            if (laserFirst) e.Slow(0.5f);
            FrostSlow.Apply(tower, Vector3.zero, new[] { e });
            if (!laserFirst) e.Slow(0.5f);
            e.ApplySlowDecay(0.02f);
            Assert.AreEqual(5f, e.speed, 1e-4f, "frame " + frame);
        }
    }

    [Test]
    public void Frost_Does_Nothing_While_Building_Or_Upgrading()
    {
        Enemies e = Robot(1f);
        var building = new TurretCondition(TurretSpec.For(CampaignTurret.Frost), 175);
        Assert.AreEqual(0, FrostSlow.Apply(building, Vector3.zero, new[] { e }));

        TurretCondition upgrading = Finished(CampaignTurret.Frost);
        upgrading.TryStartUpgrade(105);
        Assert.AreEqual(0, FrostSlow.Apply(upgrading, Vector3.zero, new[] { e }));
        Assert.AreEqual(10f, e.speed);
    }

    [Test]
    public void A_Station_Heals_Finished_Turrets_In_Range_Also_Upgrading_Ones()
    {
        TurretCondition station = Finished(CampaignTurret.RepairStation);
        TurretCondition target = Finished(CampaignTurret.Laser);
        target.Damage(40f);

        Assert.AreEqual(10f, RepairHealing.Heal(station, target, 6f, 2f), 1e-4f);
        Assert.AreEqual(0f, RepairHealing.Heal(station, target, 6.1f, 2f), "out of range");

        target.TryStartUpgrade(150);
        Assert.AreEqual(5f, RepairHealing.Heal(station, target, 3f, 1f), 1e-4f);
    }

    [Test]
    public void A_Station_Heals_No_Unfinished_Turret_And_Not_Itself()
    {
        TurretCondition station = Finished(CampaignTurret.RepairStation);
        var building = new TurretCondition(TurretSpec.For(CampaignTurret.Laser), 250);
        building.Damage(10f);
        Assert.AreEqual(0f, RepairHealing.Heal(station, building, 1f, 1f));

        station.Damage(10f);
        Assert.AreEqual(0f, RepairHealing.Heal(station, station, 0f, 1f));
    }

    [Test]
    public void A_Station_Does_Not_Heal_While_Building_Or_Upgrading()
    {
        TurretCondition target = Finished(CampaignTurret.Laser);
        target.Damage(40f);

        var building = new TurretCondition(TurretSpec.For(CampaignTurret.RepairStation), 150);
        Assert.AreEqual(0f, RepairHealing.Heal(building, target, 1f, 1f));

        TurretCondition station = Finished(CampaignTurret.RepairStation);
        station.TryStartUpgrade(90);
        Assert.AreEqual(0f, RepairHealing.Heal(station, target, 1f, 1f));
        station.Tick(station.StepSeconds);
        Assert.AreEqual(7.5f, RepairHealing.Heal(station, target, 1f, 1f), 1e-4f);
    }

    [TestCase("classic", 3)]
    [TestCase("map1", 3)]
    [TestCase("map2", 5)]
    [TestCase("map3", 6)]
    [TestCase("map4", 6)]
    [TestCase("map5", 6)]
    public void A_Map_Offers_Exactly_Its_Listed_Turrets(string map, int count)
    {
        Assert.AreEqual(count, MapUnlocks.For(map).Count);
        CollectionAssert.AllItemsAreUnique(MapUnlocks.For(map));
    }

    [Test]
    public void New_Turrets_Are_Announced_Once()
    {
        CollectionAssert.IsEmpty(MapUnlocks.NewOn("map1"));
        CollectionAssert.AreEqual(new[] { CampaignTurret.RepairStation, CampaignTurret.Railgun }, MapUnlocks.NewOn("map2"));
        CollectionAssert.AreEqual(new[] { CampaignTurret.Frost }, MapUnlocks.NewOn("map3"));
        CollectionAssert.IsEmpty(MapUnlocks.NewOn("map4"));
        Assert.IsFalse(MapUnlocks.Offers("map2", CampaignTurret.Frost));
        Assert.Throws<ArgumentException>(() => MapUnlocks.For("map9"));
    }

    [Test]
    public void Every_Campaign_Map_Has_An_Unlock_List()
    {
        foreach (MapDefinition map in MapDefinition.All)
            Assert.IsNotEmpty(MapUnlocks.For(map.id), map.id);
    }

    [Test]
    public void Every_Turret_Has_One_Short_Weakness_Line()
    {
        foreach (CampaignTurret kind in Enum.GetValues(typeof(CampaignTurret)))
        {
            string line = TurretWeakness.For(kind);
            Assert.IsNotEmpty(line, kind.ToString());
            Assert.LessOrEqual(line.Length, 40, kind.ToString());
            StringAssert.DoesNotContain("\n", line);
        }
    }
}
