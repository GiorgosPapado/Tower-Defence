using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pins what SceneBuilder makes from a MapDefinition: the classic definition equals the Main scene (so the frozen
/// classic map cannot drift from its data), and a campaign scene holds exactly its definition and none of the classic
/// machinery (no BuilderController, no WayPoints, no classic waves). Needs the generated scenes: run SceneBuilder.Build first.
/// Run: Unity -runTests -testPlatform EditMode -testFilter CampaignMapTests
/// </summary>
public class CampaignMapTests
{
    private static readonly MapDefinition Map1 = MapDefinition.Map1;

    // --- 1. the classic definition reproduces Main ---

    [Test]
    public void Classic_Definition_Matches_The_Main_Scene()
    {
        MapDefinition def = MapDefinition.Classic;
        EditorSceneManager.OpenScene(def.scene, OpenSceneMode.Single);

        var stats = Object.FindFirstObjectByType<PlayerStats>();
        Assert.AreEqual(def.startMoney, stats.startMoney);
        Assert.AreEqual(def.startLives, stats.startLives);
        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        Assert.AreEqual(def.breakSeconds, spawner.timeBetweenWaves);
        AssertWaves(def, spawner);

        Transform wp = Object.FindFirstObjectByType<WayPoints>().transform;
        var corners = def.routes[0].corners;
        Assert.AreEqual(corners.Length, wp.childCount);
        for (int i = 0; i < corners.Length; i++)
            Assert.AreEqual(MapDefinition.CellPos(corners[i], 0.6f), wp.GetChild(i).position, "waypoint " + i);

        // every free cell beside the road is a pad, the rule the definition stands for (pads == null)
        Assert.IsNull(def.pads);
        HashSet<Vector2Int> road = RoadCells(def);
        int expected = 0;
        for (int x = 0; x < MapDefinition.Cols; x++)
            for (int z = 0; z < MapDefinition.Rows; z++)
                if (!road.Contains(new Vector2Int(x, z)) && NextToRoad(new Vector2Int(x, z), road)) expected++;
        Assert.AreEqual(expected, Object.FindObjectsByType<Node>(FindObjectsSortMode.None).Length);

        Assert.IsNull(Object.FindFirstObjectByType<RouteSet>(), "the classic scene has no RouteSet");
        Assert.IsNull(Object.FindFirstObjectByType<CampaignRules>());
        Assert.IsNull(Object.FindFirstObjectByType<LockedPad>());
        Assert.IsNotNull(Object.FindFirstObjectByType<BuilderController>(), "classic keeps its AI");
        foreach (MapDefinition.EnemySpec e in def.enemies)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(def.assetFolder + "/Prefabs/" + e.name + ".prefab");
            AssertEnemy(e, prefab);
            Assert.IsNotNull(prefab.GetComponent<EnemyMovement>(), e.name);
            Assert.IsNull(prefab.GetComponent<RouteMovement>(), e.name);
        }
    }

    // --- 2. a campaign scene holds its definition and none of the classic machinery ---

    [Test]
    public void Campaign_Scene_Has_No_Ai_No_Waypoints_And_No_Classic_Waves()
    {
        EditorSceneManager.OpenScene(Map1.scene, OpenSceneMode.Single);
        Assert.IsNull(Object.FindFirstObjectByType<BuilderController>(), "no BuilderController");
        Assert.IsNull(Object.FindFirstObjectByType<WayPoints>(), "no WayPoints");
        Assert.AreEqual(1, Object.FindObjectsByType<RouteSet>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(Map1.id, Object.FindFirstObjectByType<CampaignRules>().mapId);

        var spawner = Object.FindFirstObjectByType<WaveSpawner>();
        AssertWaves(Map1, spawner);
        foreach (WaveDefinition wave in spawner.waves)
        {
            StringAssert.StartsWith(Map1.assetFolder, AssetDatabase.GetAssetPath(wave), "a classic wave asset is in use");
            foreach (WaveDefinition.Group g in wave.groups)
            {
                string path = AssetDatabase.GetAssetPath(g.enemyPrefab.gameObject);
                StringAssert.StartsWith(Map1.assetFolder, path, "a classic enemy prefab is in use");
                Assert.IsNull(g.enemyPrefab.GetComponent<EnemyMovement>(), g.enemyPrefab.name + " still walks the classic path");
                Assert.IsNotNull(g.enemyPrefab.GetComponent<RouteMovement>(), g.enemyPrefab.name);
            }
        }
        var stats = Object.FindFirstObjectByType<PlayerStats>();
        Assert.AreEqual(Map1.startMoney, stats.startMoney);
        Assert.AreEqual(Map1.startLives, stats.startLives);
        Assert.AreEqual(Map1.breakSeconds, spawner.timeBetweenWaves);
    }

    [Test]
    public void Campaign_Enemy_Prefabs_Carry_Their_Definition_Stats()
    {
        foreach (MapDefinition.EnemySpec e in Map1.enemies)
            AssertEnemy(e, AssetDatabase.LoadAssetAtPath<GameObject>(Map1.assetFolder + "/Prefabs/" + e.name + ".prefab"));
    }

    [Test]
    public void Campaign_Pads_Equal_The_Definition_List()
    {
        EditorSceneManager.OpenScene(Map1.scene, OpenSceneMode.Single);
        Node[] pads = Object.FindObjectsByType<Node>(FindObjectsSortMode.None)
            .OrderBy(n => int.Parse(n.name.Substring("Pad".Length))).ToArray();
        Assert.AreEqual(Map1.pads.Length, pads.Length);
        for (int i = 0; i < pads.Length; i++)
        {
            Assert.AreEqual("Pad" + i, pads[i].name);
            Assert.AreEqual(MapDefinition.CellPos(Map1.pads[i].cell, 0.2f), pads[i].transform.position, "pad " + i);
        }
        var locked = Object.FindObjectsByType<LockedPad>(FindObjectsSortMode.None);
        Assert.AreEqual(Map1.pads.Count(p => p.price > 0), locked.Length);
        foreach (LockedPad rubble in locked)
        {
            int i = System.Array.IndexOf(pads, rubble.node);
            Assert.AreEqual(Map1.pads[i].price, rubble.price, "price of pad " + i);
            Assert.IsFalse(rubble.node.enabled, "locked pad " + i + " must start with its Node off");
            Assert.IsFalse(rubble.node.GetComponent<Collider>().enabled);
            Assert.AreEqual(rubble.gameObject, rubble.node.turret, "the rubble occupies the pad");
        }
        foreach (Node open in pads.Where((n, i) => Map1.pads[i].price == 0))
        {
            Assert.IsTrue(open.enabled, open.name);
            Assert.IsNull(open.turret, open.name);
        }
    }

    [Test]
    public void Campaign_Route_Follows_The_Definition_Corners()
    {
        EditorSceneManager.OpenScene(Map1.scene, OpenSceneMode.Single);
        var set = Object.FindFirstObjectByType<RouteSet>();
        Assert.AreEqual(Map1.routes.Length, set.routes.Length);
        for (int r = 0; r < set.routes.Length; r++)
        {
            RouteSet.Route route = set.routes[r];
            Vector2Int[] corners = Map1.routes[r].corners;
            Assert.AreEqual(Map1.routes[r].name, route.name);
            Assert.AreEqual(corners.Length + 1, route.points.Length, "spawn plus corners");
            for (int i = 0; i < corners.Length; i++)
                Assert.AreEqual(MapDefinition.CellPos(corners[i], 0.6f), route.points[i + 1], "corner " + i);
            Assert.AreEqual(Object.FindFirstObjectByType<WaveSpawner>().spawnPoint.position, route.points[0]);
        }
    }

    [Test]
    public void Campaign_Scenes_Have_No_Empty_Material_And_No_Second_Stat_Card()
    {
        var empty = new List<string>();
        var cards = new List<string>();
        foreach (MapDefinition def in MapDefinition.All.Where(m => m.isCampaign))
        {
            EditorSceneManager.OpenScene(def.scene, OpenSceneMode.Single);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // a particle system without trails keeps an unused, empty trail slot
                Material[] used = r is ParticleSystemRenderer ? new[] { r.sharedMaterial } : r.sharedMaterials;
                if (used.Any(m => m == null)) empty.Add(def.id + ": " + r.transform.parent?.name + "/" + r.name);
            }
            if (Object.FindFirstObjectByType<BoardInspector>().infoPanel != null
                || GameObject.Find("Canvas").transform.Find("TurretInfo") != null) cards.Add(def.id);
        }
        Assert.IsEmpty(empty, string.Join(", ", empty));
        Assert.IsEmpty(cards, "second stat card on: " + string.Join(", ", cards));
    }

    // --- 3. the definition itself ---

    [Test]
    public void Map1_Definition_Is_Valid_And_Meets_The_Plan_Shape()
    {
        Assert.That(Map1.pads.Length, Is.InRange(12, 16));
        int locked = Map1.pads.Count(p => p.price > 0);
        Assert.That(locked, Is.InRange(2, 3));
        Assert.AreEqual(Map1.pads.Length, Map1.pads.Select(p => p.cell).Distinct().Count(), "duplicate pad");
        HashSet<Vector2Int> road = RoadCells(Map1);
        foreach (MapDefinition.PadSpec p in Map1.pads)
        {
            Assert.IsFalse(road.Contains(p.cell), "pad on the road: " + p.cell);
            Assert.That(p.cell.x, Is.InRange(0, MapDefinition.Cols - 1));
            Assert.That(p.cell.y, Is.InRange(0, MapDefinition.Rows - 1));
        }
        Assert.That(Map1.startMoney, Is.InRange(250, 300));
        Assert.AreEqual(10, Map1.startLives);
        Assert.AreEqual(5f, Map1.breakSeconds);
        Assert.AreEqual(10, Map1.waves.Length);
        Assert.IsTrue(Map1.waves.Last().Any(g => g.enemy == "Boss"), "the boss ends the map");
        Assert.AreEqual(1, Map1.routes.Length);
        foreach (string name in new[] { "Plated", "Swarm", "Runner" })
            Assert.IsTrue(Map1.waves.SelectMany(w => w).Any(g => g.enemy == name), name + " never appears");
        foreach (MapDefinition.GroupSpec g in Map1.waves.SelectMany(w => w))
            Assert.IsNotNull(Map1.enemies.FirstOrDefault(e => e.name == g.enemy), "unknown enemy " + g.enemy);
    }

    [Test]
    public void Every_Open_Pad_Of_Map1_Is_Within_Standard_Range_Of_The_Road()
    {
        const float standardRange = 9f;
        Vector3[] road = Map1.routes[0].corners.Select(c => MapDefinition.CellPos(c, 0f)).ToArray();
        foreach (MapDefinition.PadSpec p in Map1.pads)
        {
            Vector3 at = MapDefinition.CellPos(p.cell, 0f);
            Assert.LessOrEqual(road.Zip(road.Skip(1), (a, b) => DistanceToSegment(at, a, b)).Min(), standardRange, "pad " + p.cell);
        }
    }

    // --- 4. route arithmetic ---

    [Test]
    public void Route_Remaining_Distance_Falls_Along_The_Points()
    {
        var route = new RouteSet.Route { points = new[] { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(10, 0, 5) } };
        Assert.AreEqual(15f, route.Length);
        Assert.AreEqual(15f, route.Remaining(route.points[0], 1));
        Assert.AreEqual(12f, route.Remaining(new Vector3(3, 0, 0), 1));
        Assert.AreEqual(5f, route.Remaining(route.points[1], 2));
        Assert.AreEqual(0f, route.Remaining(route.points[2], 2));
    }

    // ---- helpers ----

    private static void AssertWaves(MapDefinition def, WaveSpawner spawner)
    {
        Assert.AreEqual(def.waves.Length, spawner.waves.Length);
        for (int w = 0; w < def.waves.Length; w++)
        {
            WaveDefinition.Group[] groups = spawner.waves[w].groups;
            Assert.AreEqual(def.waves[w].Length, groups.Length, "wave " + (w + 1));
            for (int g = 0; g < groups.Length; g++)
            {
                MapDefinition.GroupSpec want = def.waves[w][g];
                Assert.AreEqual(want.enemy, groups[g].enemyPrefab.name, "wave " + (w + 1));
                Assert.AreEqual(want.count, groups[g].count);
                Assert.AreEqual(want.interval, groups[g].spawnInterval);
                Assert.AreEqual(want.delay, groups[g].delayBefore);
            }
        }
    }

    private static void AssertEnemy(MapDefinition.EnemySpec e, GameObject prefab)
    {
        Assert.IsNotNull(prefab, e.name);
        var enemy = prefab.GetComponent<Enemies>();
        Assert.AreEqual(e.hp, enemy.health, e.name + " hp");
        Assert.AreEqual(e.speed, enemy.startSpeed, e.name + " speed");
        Assert.AreEqual(e.armor, enemy.armor, e.name + " armor");
        Assert.AreEqual(e.value, enemy.value, e.name + " value");
        Assert.AreEqual(Vector3.one * e.scale, prefab.transform.localScale, e.name + " scale");
        Assert.AreEqual("Enemy", prefab.tag, e.name);
    }

    private static HashSet<Vector2Int> RoadCells(MapDefinition def)
    {
        var set = new HashSet<Vector2Int>();
        foreach (MapDefinition.RouteSpec r in def.routes)
            for (int i = 0; i + 1 < r.corners.Length; i++)
            {
                Vector2Int a = r.corners[i], b = r.corners[i + 1];
                var step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
                for (Vector2Int c = a; c != b; c += step) set.Add(c);
                set.Add(b);
            }
        return set;
    }

    private static bool NextToRoad(Vector2Int c, HashSet<Vector2Int> road)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if ((dx != 0 || dz != 0) && road.Contains(new Vector2Int(c.x + dx, c.y + dz))) return true;
        return false;
    }

    private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector3.Distance(p, a + ab * t);
    }
}
