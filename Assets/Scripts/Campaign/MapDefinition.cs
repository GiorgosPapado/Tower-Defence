using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Everything that makes one map: routes, pads (open or locked, with a price), money, lives, break length, the enemy
/// types and the waves. SceneBuilder turns a definition into a scene; tests read the same definition to check the scene.
/// Pure data, no scene access. <see cref="Classic"/> reproduces the original Main map exactly (frozen: the goldens and
/// the trained policy depend on it). Campaign maps are new definitions with their own scene and prefabs.
/// </summary>
public sealed class MapDefinition
{
    /// <summary>One road: corner cells in order. The spawn sits one cell left of the first corner, the last corner is the exit.</summary>
    public sealed class RouteSpec
    {
        public string name;
        public Vector2Int[] corners;
    }

    /// <summary>A build pad on a grid cell. Price 0 is an open pad; a price above 0 is rubble to clear first.</summary>
    public sealed class PadSpec
    {
        public Vector2Int cell;
        public int price;
    }

    public sealed class EnemySpec
    {
        public string name;
        public string artRole;   // which existing robot model dresses it
        public float scale, hp, speed, armor;
        public int value;
        public Color colour;
    }

    public sealed class GroupSpec
    {
        public string enemy;
        public int count;
        public float interval, delay;
        /// <summary>Route this group enters by; null or "alternate" splits it round robin by spawn index.</summary>
        public string route;
    }

    /// <summary>Grid and cell size shared by every generated map (the camera and the art are fitted to them).</summary>
    public const int Cols = 12, Rows = 9;
    public const float Cell = 3f;

    /// <summary>Turret prefabs and materials used by every campaign map.</summary>
    public const string SharedFolder = "Assets/Generated/Campaign/Shared";

    public static Vector3 CellPos(Vector2Int c, float y) { return new Vector3((c.x + 0.5f) * Cell, y, (c.y + 0.5f) * Cell); }

    public string id;
    public string scene;        // asset path of the generated scene
    public string assetFolder;  // where prefabs, materials and waves of this map are written
    public bool isCampaign;
    public RouteSpec[] routes;
    /// <summary>Explicit pad list. Null means every free cell beside the road (the classic rule).</summary>
    public PadSpec[] pads;
    public int startMoney, startLives;
    public float breakSeconds;
    public EnemySpec[] enemies;
    public GroupSpec[][] waves;

    public EnemySpec Enemy(string name) { return enemies.First(e => e.name == name); }

    // ---------------- helpers for the tables below ----------------

    static EnemySpec E(string name, string art, float scale, float hp, float speed, int value, float armor, Color colour)
    {
        return new EnemySpec { name = name, artRole = art, scale = scale, hp = hp, speed = speed, value = value, armor = armor, colour = colour };
    }

    static EnemySpec E(RobotSpec robot, string art, float scale, Color colour)
    {
        return E(robot.Name, art, scale, robot.Health, robot.Speed, robot.Reward, robot.Armor, colour);
    }

    static GroupSpec G(string enemy, int count, float interval, float delay = 0f)
    {
        return new GroupSpec { enemy = enemy, count = count, interval = interval, delay = delay };
    }

    static GroupSpec On(string route, string enemy, int count, float interval, float delay = 0f)
    {
        GroupSpec g = G(enemy, count, interval, delay);
        g.route = route;
        return g;
    }

    static GroupSpec[] W(params GroupSpec[] groups) { return groups; }

    static PadSpec P(int x, int z, int price = 0) { return new PadSpec { cell = new Vector2Int(x, z), price = price }; }

    static Vector2Int[] Cells(params int[] xz)
    {
        var cells = new Vector2Int[xz.Length / 2];
        for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2Int(xz[2 * i], xz[2 * i + 1]);
        return cells;
    }

    // ---------------- the classic map (frozen) ----------------

    public static readonly MapDefinition Classic = new MapDefinition
    {
        id = "classic",
        scene = "Assets/Scenes/Main.unity",
        assetFolder = "Assets/Generated",
        isCampaign = false,
        routes = new[] { new RouteSpec { name = "main", corners = Cells(0, 1, 10, 1, 10, 4, 1, 4, 1, 7, 11, 7) } },
        pads = null,
        startMoney = 500,
        startLives = 10,
        breakSeconds = 7f,
        enemies = new[]
        {
            E("Grunt", "Grunt", 0.9f, 110f, 6.5f, 12, 0f, new Color(0.85f, 0.25f, 0.25f)),
            E("Fast", "Fast", 0.7f, 60f, 12f, 17, 0f, new Color(0.95f, 0.80f, 0.20f)),
            E("Tank", "Tank", 1.4f, 500f, 3.8f, 45, 0f, new Color(0.45f, 0.20f, 0.60f)),
            E("Armored", "Armored", 1.1f, 220f, 5.5f, 30, 20f, new Color(0.35f, 0.40f, 0.45f)),
            E("Boss", "Boss", 2.0f, 2200f, 3.0f, 150, 28f, new Color(0.10f, 0.10f, 0.12f)),
        },
        waves = new[]
        {
            W(G("Grunt", 6, 0.9f)),
            W(G("Grunt", 8, 0.8f)),
            W(G("Grunt", 8, 0.6f), G("Fast", 4, 0.5f, 1f)),
            W(G("Fast", 10, 0.4f), G("Armored", 3, 1.5f, 1f)),
            W(G("Tank", 2, 2f), G("Grunt", 10, 0.5f, 1f), G("Armored", 4, 1.2f, 1f)),
            W(G("Grunt", 12, 0.4f), G("Armored", 6, 1.0f, 1f), G("Tank", 2, 2f, 1f)),
            W(G("Tank", 4, 1.8f), G("Fast", 10, 0.3f, 1f), G("Armored", 8, 0.9f, 1f)),
            W(G("Tank", 4, 1.5f), G("Grunt", 14, 0.3f, 1f), G("Armored", 8, 0.9f, 1f), G("Boss", 1, 1f, 3f)),
        },
    };

    // ---------------- campaign map 1: one road, few pads, counters needed ----------------
    // Tuned with the scripted build orders in CampaignBalanceTests (numbers recorded in docs/evaluation/campaign-map1.md).

    public static readonly MapDefinition Map1 = new MapDefinition
    {
        id = "map1",
        scene = "Assets/Scenes/Map1.unity",
        assetFolder = "Assets/Generated/Campaign/Map1",
        isCampaign = true,
        routes = new[] { new RouteSpec { name = "main", corners = Cells(0, 1, 8, 1, 8, 4, 3, 4, 3, 7, 11, 7) } },
        pads = new[]
        {
            P(1, 0), P(2, 2), P(5, 2), P(7, 2),     // along the first lane and the lower pocket
            P(5, 3, 70), P(2, 5), P(9, 3),          // 70: the lower pocket's best pad starts as rubble
            P(5, 5, 70), P(7, 5), P(5, 6),          // the upper pocket
            P(2, 7), P(9, 5, 100), P(10, 6), P(8, 8), // the last lane and the exit
        },
        startMoney = 300,
        startLives = 10,
        breakSeconds = 5f,
        enemies = new[]
        {
            E("Grunt", "Grunt", 0.9f, 102f, 6.5f, 18, 0f, new Color(0.85f, 0.25f, 0.25f)),
            E("Swarm", "Grunt", 0.6f, 32f, 6.5f, 10, 0f, new Color(0.90f, 0.55f, 0.20f)),
            E("Runner", "Fast", 0.7f, 65f, 15f, 18, 0f, new Color(0.95f, 0.80f, 0.20f)),
            E("Plated", "Armored", 1.2f, 185f, 4.5f, 70, 40f, new Color(0.30f, 0.45f, 0.65f)),
            E("Tank", "Tank", 1.4f, 460f, 3.8f, 70, 0f, new Color(0.45f, 0.20f, 0.60f)),
            E("Boss", "Boss", 2.0f, 1300f, 3.0f, 250, 28f, new Color(0.10f, 0.10f, 0.12f)),
        },
        waves = new[]
        {
            W(G("Grunt", 4, 0.9f)),
            W(G("Swarm", 8, 0.25f)),
            W(G("Grunt", 6, 0.6f), G("Runner", 3, 0.6f, 1f)),
            W(G("Plated", 3, 1.6f)),
            W(G("Swarm", 10, 0.3f), G("Plated", 1, 1.5f, 1f)),
            W(G("Runner", 6, 0.5f), G("Grunt", 5, 0.5f, 1f)),
            W(G("Tank", 2, 2f), G("Plated", 3, 1.2f, 1f)),
            W(G("Swarm", 20, 0.3f), G("Grunt", 6, 0.5f, 1f)),
            W(G("Tank", 2, 1.8f), G("Plated", 4, 1.0f, 1f), G("Runner", 5, 0.45f, 1f)),
            W(G("Swarm", 10, 0.3f), G("Plated", 3, 1.0f, 1f), G("Boss", 1, 1f, 3f)),
        },
    };

    // the robots of Map2: Map1's before its health retune, a tougher Boss, plus the Raider, which shoots turrets, and the Medic, which heals.
    // The Splitter and the Siege walker are built and tested here but no wave uses them before Map3 and Map4 (RobotSpec.FirstMap)
    static readonly EnemySpec[] Map2Enemies = new[]
    {
        E("Grunt", "Grunt", 0.9f, 110f, 6.5f, 18, 0f, new Color(0.85f, 0.25f, 0.25f)),
        E("Swarm", "Grunt", 0.6f, 35f, 6.5f, 10, 0f, new Color(0.90f, 0.55f, 0.20f)),
        E("Runner", "Fast", 0.7f, 70f, 15f, 18, 0f, new Color(0.95f, 0.80f, 0.20f)),
        E("Plated", "Armored", 1.2f, 200f, 4.5f, 70, 40f, new Color(0.30f, 0.45f, 0.65f)),
        E("Tank", "Tank", 1.4f, 500f, 3.8f, 70, 0f, new Color(0.45f, 0.20f, 0.60f)),
        E("Boss", "Boss", 2.0f, 2600f, 3.0f, 250, 28f, new Color(0.10f, 0.10f, 0.12f)),
        E(AttackSpec.RaiderName, "Grunt", 1.05f, 200f, 5.5f, 30, 0f, new Color(0.75f, 0.15f, 0.30f)),
        E(RobotSpec.Medic, "Fast", 0.85f, new Color(0.35f, 0.85f, 0.55f)),
        E(RobotSpec.Splitter, "Grunt", 1.15f, new Color(0.90f, 0.55f, 0.20f)),
        E(RobotSpec.SiegeWalker, "Tank", 1.5f, new Color(0.55f, 0.15f, 0.12f)),
    };

    // ---------------- campaign map 2: two spawns merging into one road ----------------
    // Both roads start at the left edge, meet at cell (7,4) and leave to the right. Every wave group names its spawn.
    // Tuned with Map2BalanceTests (numbers recorded in docs/evaluation/campaign-map2.md).

    public static readonly MapDefinition Map2 = new MapDefinition
    {
        id = "map2",
        scene = "Assets/Scenes/Map2.unity",
        assetFolder = "Assets/Generated/Campaign/Map2",
        isCampaign = true,
        routes = new[]
        {
            new RouteSpec { name = "south", corners = Cells(0, 1, 7, 1, 7, 4, 11, 4) },
            new RouteSpec { name = "north", corners = Cells(0, 7, 7, 7, 7, 4, 11, 4) },
        },
        pads = new[]
        {
            P(1, 2), P(3, 0), P(5, 2),              // 0-2: south arm only
            P(1, 6), P(3, 8), P(5, 6),              // 3-5: north arm only
            P(6, 3, 80), P(6, 5, 80),               // 6-7: by the merge, under rubble
            P(9, 3), P(9, 5),                       // 8-9: the shared road
        },
        startMoney = 450,
        startLives = 10,
        breakSeconds = 5f,
        enemies = Map2Enemies,
        waves = new[]
        {
            W(On("south", "Grunt", 4, 0.9f)),
            W(On("north", "Swarm", 6, 0.3f)),
            W(On("south", "Grunt", 5, 0.7f), On("north", "Runner", 2, 0.8f, 1f)),
            W(On("north", "Plated", 2, 1.8f), On("south", "Raider", 1, 1f, 1f)),
            W(On("south", "Swarm", 9, 0.3f), On("north", "Plated", 1, 1.5f, 1f), On("north", "Medic", 1, 1f)),
            W(On("north", "Runner", 4, 0.6f), On("south", "Grunt", 5, 0.6f, 1f), On("north", "Raider", 1, 1f, 1f)),
            W(On("south", "Tank", 1, 2f), On("north", "Plated", 2, 1.5f, 1f), On("north", "Medic", 1, 1f)),
            W(On("north", "Swarm", 14, 0.3f), On("south", "Grunt", 10, 0.5f, 1f), On("south", "Raider", 1, 1f, 1f)),
            W(On("north", "Tank", 4, 1.8f), On("north", "Medic", 1, 1f), On("south", "Plated", 7, 1.2f, 1f), On("north", "Runner", 6, 0.5f, 1f), On("south", "Raider", 1, 1f, 2f)),
            W(On("south", "Swarm", 10, 0.3f), On("north", "Plated", 8, 1.2f, 1f), On("south", "Boss", 1, 1f, 3f), On("north", "Raider", 1, 1f, 1f)),
        },
    };

    public static readonly MapDefinition[] All = { Classic, Map1, Map2 };

    public static MapDefinition ById(string id) { return All.First(m => m.id == id); }

    public int TotalEnemies { get { return waves.SelectMany(w => w).Sum(g => g.count); } }

    /// <summary>Money paid for every kill in the map, the ceiling of what the player can earn.</summary>
    public int TotalReward { get { return waves.SelectMany(w => w).Sum(g => g.count * Enemy(g.enemy).value); } }

    /// <summary>Pad cells of an explicit list, in definition order.</summary>
    public IEnumerable<Vector2Int> PadCells { get { return pads.Select(p => p.cell); } }
}
