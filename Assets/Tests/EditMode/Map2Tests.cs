using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Map2 data and scene (two spawns merging into one road), the spawn preview, star thresholds and the map order.
/// Needs the generated scenes: run SceneBuilder.Build first.
/// </summary>
public class Map2Tests
{
    private const float StandardRange = 9f;
    private const int PadsPerRoute = 6;
    private static readonly MapDefinition Map2 = MapDefinition.Map2;

    private static float Distance(Vector3 p, MapDefinition.RouteSpec route)
    {
        Vector3[] road = route.corners.Select(c => MapDefinition.CellPos(c, 0f)).ToArray();
        return road.Zip(road.Skip(1), (a, b) =>
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }).Min();
    }

    [Test]
    public void Definition_Has_Two_Routes_Merging_Into_One_And_Every_Group_Names_Its_Spawn()
    {
        Assert.AreEqual(2, Map2.routes.Length);
        Vector2Int[] south = Map2.routes[0].corners, north = Map2.routes[1].corners;
        CollectionAssert.AreEqual(south.Skip(south.Length - 2), north.Skip(north.Length - 2), "shared road after the merge");
        Assert.AreNotEqual(south[0], north[0]);
        Assert.That(Map2.pads.Length, Is.InRange(9, 11));
        Assert.AreEqual(Map2.pads.Length, Map2.pads.Select(p => p.cell).Distinct().Count(), "duplicate pad");
        Assert.AreEqual(10, Map2.waves.Length);
        string[] names = Map2.routes.Select(r => r.name).ToArray();
        foreach (MapDefinition.GroupSpec g in Map2.waves.SelectMany(w => w))
        {
            CollectionAssert.Contains(names, g.route);
            Assert.IsNotNull(Map2.enemies.FirstOrDefault(e => e.name == g.enemy), g.enemy);
        }
    }

    [Test]
    public void Every_Route_Has_At_Least_Six_Pads_In_Standard_Range()
    {
        foreach (MapDefinition.RouteSpec route in Map2.routes)
        {
            int covering = Map2.pads.Count(p => Distance(MapDefinition.CellPos(p.cell, 0f), route) <= StandardRange);
            Assert.GreaterOrEqual(covering, PadsPerRoute, route.name);
        }
    }

    [Test]
    public void Scene_Holds_Both_Routes_With_Their_Own_Spawn_And_A_Shared_Exit()
    {
        EditorSceneManager.OpenScene(Map2.scene, OpenSceneMode.Single);
        var set = Object.FindFirstObjectByType<RouteSet>();
        Assert.AreEqual(2, set.routes.Length);
        for (int r = 0; r < 2; r++)
        {
            Assert.AreEqual(Map2.routes[r].name, set.routes[r].name);
            Assert.AreEqual(Map2.routes[r].corners.Length + 1, set.routes[r].points.Length);
        }
        Assert.AreNotEqual(set.routes[0].points[0], set.routes[1].points[0]);
        Assert.AreEqual(set.routes[0].points.Last(), set.routes[1].points.Last());
        Assert.AreEqual(Map2.pads.Length, Object.FindObjectsByType<Node>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(Map2.pads.Count(p => p.price > 0), Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None).Length);
        Assert.IsNull(Object.FindFirstObjectByType<BuilderController>());
        Assert.IsNull(Object.FindFirstObjectByType<WayPoints>());
        Assert.IsNotNull(Object.FindFirstObjectByType<RoutePreview>());
        Assert.IsNotNull(Object.FindFirstObjectByType<FirstWaveGate>());
    }

    [Test]
    public void The_Preview_Names_The_Right_Spawn_For_Every_Wave()
    {
        for (int w = 0; w < Map2.waves.Length; w++)
        {
            CollectionAssert.AreEquivalent(Map2.waves[w].Select(g => g.route.ToUpperInvariant()).Distinct(),
                RoutePreview.Spawns(Map2, w), "wave " + (w + 1));
            string[] parts = RoutePreview.Describe(Map2, w).Split(new[] { "    " }, System.StringSplitOptions.None);
            foreach (MapDefinition.GroupSpec g in Map2.waves[w])
            {
                string part = parts.Single(p => p.StartsWith(g.route.ToUpperInvariant() + ":"));
                StringAssert.Contains(g.count + " " + g.enemy, part, "wave " + (w + 1));
            }
        }
        Assert.AreEqual("SOUTH: 5 Grunt    NORTH: 2 Runner", RoutePreview.Describe(Map2, 2));
    }

    [Test]
    public void The_Preview_Marks_Attackers_In_The_Wave_Ahead_Only()
    {
        int first = System.Array.FindIndex(Map2.waves, w => w.Any(g => g.enemy == AttackSpec.RaiderName));
        Assert.Greater(first, 0, "no Raider in the opening wave");
        for (int w = 0; w < Map2.waves.Length; w++)
            Assert.AreEqual(Map2.waves[w].Any(g => g.enemy == AttackSpec.RaiderName),
                RoutePreview.Line(Map2, w).Contains(AttackPreview.Mark), "wave " + (w + 1));
        Assert.IsFalse(MapDefinition.Map1.waves.SelectMany(w => w).Any(g => AttackPreview.HitsTurrets(g.enemy)), "none on Map1");
    }

    [Test]
    public void New_Robots_Carry_Their_Numbers_And_Wait_For_Their_First_Map()
    {
        string[] fights = Map2.waves.SelectMany(w => w).Select(g => g.enemy).ToArray();
        foreach (RobotSpec robot in new[] { RobotSpec.Medic, RobotSpec.Splitter, RobotSpec.SiegeWalker })
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Map2.assetFolder + "/Prefabs/" + robot.Name + ".prefab");
            var enemy = prefab.GetComponent<Enemies>();
            Assert.AreEqual(robot.Health, enemy.health, robot.Name);
            Assert.AreEqual(robot.Speed, enemy.startSpeed, robot.Name);
            Assert.AreEqual(robot.Armor, enemy.armor, robot.Name);
            Assert.AreEqual(robot.Reward, enemy.value, robot.Name);
            Assert.AreEqual(robot == RobotSpec.Medic, prefab.GetComponent<HealAura>() != null, robot.Name);
            Assert.AreEqual(robot == RobotSpec.Splitter, prefab.GetComponent<SplitOnDeath>() != null, robot.Name);
            Assert.AreEqual(robot == RobotSpec.SiegeWalker, prefab.GetComponent<TurretAttacker>() != null, robot.Name);
            Assert.AreEqual(robot.FirstMap == Map2.id, fights.Contains(robot.Name), robot.Name + " in Map2's waves");
            Assert.IsFalse(MapDefinition.Map1.enemies.Any(e => e.name == robot.Name), robot.Name + " on Map1");
        }
    }

    [TestCase(true, 10, 3)]
    [TestCase(true, 9, 2)]
    [TestCase(true, 5, 2)]
    [TestCase(true, 4, 1)]
    [TestCase(true, 1, 1)]
    [TestCase(true, 0, 0)]
    [TestCase(false, 10, 0)]
    public void Star_Thresholds(bool win, int lives, int stars)
    {
        Assert.AreEqual(stars, StarRating.For(win, lives, 10));
    }

    [Test]
    public void Next_Map_Follows_The_Campaign_Order()
    {
        Assert.AreSame(Map2, CampaignEndCard.Next("map1"));
        Assert.IsNull(CampaignEndCard.Next("map2"));
    }
}
