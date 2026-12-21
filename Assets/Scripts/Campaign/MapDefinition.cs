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
    }

    /// <summary>Grid and cell size shared by every generated map (the camera and the art are fitted to them).</summary>
    public const int Cols = 12, Rows = 9;
    public const float Cell = 3f;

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

    static GroupSpec G(string enemy, int count, float interval, float delay = 0f)
    {
        return new GroupSpec { enemy = enemy, count = count, interval = interval, delay = delay };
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
            P(5, 3, 90), P(2, 5), P(9, 3),          // 90: the lower pocket's best pad starts as rubble
            P(5, 5, 90), P(7, 5), P(5, 6),          // the upper pocket
            P(2, 7), P(9, 5, 120), P(10, 6), P(8, 8), // the last lane and the exit
        },
        startMoney = 280,
        startLives = 10,
        breakSeconds = 5f,
        enemies = new[]
        {
            E("Grunt", "Grunt", 0.9f, 110f, 6.5f, 12, 0f, new Color(0.85f, 0.25f, 0.25f)),
            E("Swarm", "Grunt", 0.6f, 35f, 7.5f, 5, 0f, new Color(0.90f, 0.55f, 0.20f)),
            E("Runner", "Fast", 0.7f, 70f, 15f, 14, 0f, new Color(0.95f, 0.80f, 0.20f)),
            E("Plated", "Armored", 1.2f, 260f, 4.5f, 40, 40f, new Color(0.30f, 0.45f, 0.65f)),
            E("Tank", "Tank", 1.4f, 500f, 3.8f, 45, 0f, new Color(0.45f, 0.20f, 0.60f)),
            E("Boss", "Boss", 2.0f, 2400f, 3.0f, 150, 28f, new Color(0.10f, 0.10f, 0.12f)),
        },
        waves = new[]
        {
            W(G("Grunt", 5, 0.9f)),
            W(G("Swarm", 12, 0.35f)),
            W(G("Grunt", 8, 0.6f), G("Runner", 4, 0.5f, 1f)),
            W(G("Plated", 4, 1.6f)),
            W(G("Swarm", 20, 0.3f), G("Plated", 3, 1.5f, 1f)),
            W(G("Runner", 10, 0.4f), G("Grunt", 6, 0.5f, 1f)),
            W(G("Tank", 2, 2f), G("Plated", 6, 1.2f, 1f)),
            W(G("Swarm", 30, 0.25f), G("Grunt", 8, 0.5f, 1f)),
            W(G("Tank", 4, 1.8f), G("Plated", 8, 1.0f, 1f), G("Runner", 8, 0.4f, 1f)),
            W(G("Swarm", 15, 0.3f), G("Plated", 6, 1.0f, 1f), G("Boss", 1, 1f, 3f)),
        },
    };

    public static readonly MapDefinition[] All = { Classic, Map1 };

    public static MapDefinition ById(string id) { return All.First(m => m.id == id); }

    public int TotalEnemies { get { return waves.SelectMany(w => w).Sum(g => g.count); } }

    /// <summary>Money paid for every kill in the map, the ceiling of what the player can earn.</summary>
    public int TotalReward { get { return waves.SelectMany(w => w).Sum(g => g.count * Enemy(g.enemy).value); } }

    /// <summary>Pad cells of an explicit list, in definition order.</summary>
    public IEnumerable<Vector2Int> PadCells { get { return pads.Select(p => p.cell); } }
}
