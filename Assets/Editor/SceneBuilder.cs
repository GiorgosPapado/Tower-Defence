using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Generates every asset (materials, prefabs, waves) and the Main and Title scenes from code. The third-party models listed in
/// docs/third-party-assets.md only dress it (ArtAssembler, ArtMap); without them it builds from primitives.
/// Run: Unity -executeMethod SceneBuilder.Build
/// </summary>
public static class SceneBuilder
{
    const int Cols = 12, Rows = 9;
    const float Cell = 3f;
    const string Gen = "Assets/Generated";

    // ---- turret balance knobs (enemy and wave numbers live in MapDefinition) ----
    const int PriceStd = 100, PriceMis = 200, PriceLas = 250;
    const int MisDamage = 45, StdDamage = 24;
    const int LaserDps = 52;

    static string dir = Gen;   // where Mat, Save and Wave write: the folder of the map being built

    // ---------- step 1: TextMeshPro essentials (own batch run) ----------
    public static void ImportTmp()
    {
        string path = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
        AssetDatabase.importPackageFailed += (_, e) => { Debug.LogError("TMP import failed: " + e); EditorApplication.Exit(1); };
        AssetDatabase.ImportPackage(path, false);
    }

    // ---------- step 2: build everything ----------

    /// <summary>Everything the maps share: materials, effects, bullets and the three turret prefabs (never map specific).</summary>
    sealed class Kit
    {
        public Material grass, road, node, ghostOk, ghostNo, ringMat;
        public GameObject tStd, tMis, tLas;
        // kept so the campaign can build upgraded versions of the same turrets
        public Material steel, dark, orange, cyan, beam;
        public GameObject impact, blast;
        /// <summary>Every campaign turret with its level prefabs; each map takes the ones it offers (MapUnlocks).</summary>
        public TurretUpgrades.Track[] tracks;
    }

    [MenuItem("TowerDefence/Build Scene")]
    public static void Build()
    {
        UnityEditorInternal.InternalEditorUtility.AddTag("Enemy");
        foreach (string f in new[] { "Generated", "Generated/Materials", "Generated/Prefabs", "Generated/Waves", "Scenes" })
            Directory.CreateDirectory(Path.Combine("Assets", f));
        foreach (MapDefinition def in MapDefinition.All.Where(m => m.isCampaign))
            foreach (string f in new[] { "", "/Materials", "/Prefabs", "/Waves" })
                Directory.CreateDirectory(def.assetFolder + f);
        foreach (string f in new[] { "/Materials", "/Prefabs" }) Directory.CreateDirectory(MapDefinition.SharedFolder + f);
        AssetDatabase.Refresh();
        ArtAssembler.EnsurePipeline();
        ArtLibrary.Prepare();

        Kit kit = MakeKit();

        // Main (the classic map) first: the Title scene is cut from it
        int nodeCount = BuildMap(MapDefinition.Classic, kit);
        TitleBuilder.Build();   // reuses this scene's map as its backdrop
        var listed = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(TitleBuilder.ScenePath, true),   // index 0: the player starts here
            new EditorBuildSettingsScene(MapDefinition.Classic.scene, true),
        };
        kit.tracks = MakeTracks(kit);
        string campaign = "";
        foreach (MapDefinition def in MapDefinition.All.Where(m => m.isCampaign))
        {
            campaign += " " + def.id + ":pads=" + BuildMap(def, kit);
            listed.Add(new EditorBuildSettingsScene(def.scene, true));
        }
        EditorBuildSettings.scenes = listed.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("BUILD OK: nodes=" + nodeCount + " path cells=" + PathCells(MapDefinition.Classic).Count + " waves="
            + MapDefinition.Classic.waves.Length + campaign);
    }

    static Kit MakeKit()
    {
        var kit = new Kit
        {
            grass = Mat("Grass", new Color(0.30f, 0.50f, 0.28f)),
            road = Mat("Road", new Color(0.55f, 0.45f, 0.33f)),
            node = Mat("Node", new Color(0.36f, 0.62f, 0.38f)),
        };
        Material steel = Mat("Steel", new Color(0.55f, 0.58f, 0.62f));
        Material dark = Mat("Dark", new Color(0.15f, 0.16f, 0.18f));
        Material orange = Mat("Orange", new Color(0.95f, 0.50f, 0.15f));
        Material cyan = Mat("Cyan", new Color(0.2f, 0.85f, 0.95f));
        Material spark = Mat("Spark", new Color(1f, 0.85f, 0.4f), ArtAssembler.EffectShader);
        Material beam = Mat("Beam", new Color(0.3f, 0.9f, 1f), ArtAssembler.EffectShader);
        spark.color = new Color(3f, 1.5f, 0.35f);
        beam.color = new Color(0.3f, 2.4f, 3.2f);
        ArtLibrary.Soft(spark);
        ArtLibrary.Additive(beam);
        ArtLibrary.Emit(orange, new Color(3f, 1.3f, 0.2f));
        ArtLibrary.Emit(dark, new Color(1.6f, 0.2f, 0.05f));   // missiles glow like a hot exhaust

        // --- effects / bullets
        GameObject impact = MakeImpact(spark, "Impact", false);
        GameObject blast = MakeImpact(spark, "Explosion", true);
        GameObject bulletStd = MakeBullet("Bullet", orange, 0.3f, StdDamage, 0f, impact);
        GameObject bulletMissile = MakeBullet("Missile", dark, 0.45f, MisDamage, 2.6f, blast);

        // --- turrets
        kit.steel = steel; kit.dark = dark; kit.orange = orange; kit.cyan = cyan; kit.beam = beam;
        kit.impact = impact; kit.blast = blast;
        kit.tStd = MakeTurret("StandardTurret", steel, orange, bulletStd, 9f, 2.2f, false, 0, beam);
        kit.tMis = MakeTurret("MissileTurret", dark, orange, bulletMissile, 12f, 0.7f, false, 0, beam);
        kit.tLas = MakeTurret("LaserTurret", dark, cyan, null, 8f, 1f, true, LaserDps, beam);

        kit.ghostOk = Mat("GhostAllowed", new Color(0.10f, 0.45f, 0.50f, 0.45f), ArtAssembler.EffectShader);
        kit.ghostNo = Mat("GhostDenied", new Color(0.55f, 0.10f, 0.08f, 0.45f), ArtAssembler.EffectShader);
        kit.ringMat = Mat("RangeRing", Color.white, ArtAssembler.EffectShader);
        foreach (Material m in new[] { kit.ghostOk, kit.ghostNo, kit.ringMat }) ArtLibrary.Additive(m);
        return kit;
    }

    /// <summary>Builds the enemy prefabs, wave assets and scene of one map definition and saves the scene. Returns the pad count.</summary>
    static int BuildMap(MapDefinition def, Kit kit)
    {
        dir = def.assetFolder;

        // --- enemies and waves
        var prefabs = new Dictionary<string, Transform>();
        foreach (MapDefinition.EnemySpec e in def.enemies)
            prefabs[e.name] = MakeEnemy(e, Mat(e.name, e.colour), def.isCampaign,
                prefabs.TryGetValue(SplitRules.ChildName, out Transform child) ? child : null);
        var waves = new List<WaveDefinition>();
        for (int i = 0; i < def.waves.Length; i++)
            waves.Add(Wave(i + 1, def.waves[i].Select(g => G(prefabs[g.enemy], g.count, g.interval, g.delay)).ToArray()));

        // ================= scene =================
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // map
        var map = new GameObject("Map").transform;
        var ground = Prim(PrimitiveType.Cube, "Ground", map, new Vector3(Cols * Cell / 2f, -0.05f, Rows * Cell / 2f),
            new Vector3(Cols * Cell + 8f, 0.1f, Rows * Cell + 8f), kit.grass, true);

        HashSet<Vector2Int> pathCells = PathCells(def);
        foreach (Vector2Int c in pathCells)
            Prim(PrimitiveType.Cube, "Road", map, CellPos(c, 0.05f), new Vector3(Cell, 0.1f, Cell), kit.road, true);

        var nodes = new GameObject("Nodes").transform;
        int nodeCount = 0;
        var locked = new List<LockedPad>();
        Material stone = null;   // one per map: creating the asset again would empty the slots of the pads before
        if (def.pads == null)
        {
            for (int x = 0; x < Cols; x++)
                for (int z = 0; z < Rows; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (pathCells.Contains(c) || !NextToPath(c, pathCells)) continue;
                    MakePad("Node", nodes, c, kit.node);
                    nodeCount++;
                }
        }
        else
        {
            foreach (MapDefinition.PadSpec pad in def.pads)
            {
                Node nd = MakePad("Pad" + nodeCount, nodes, pad.cell, kit.node);
                if (pad.price > 0)
                {
                    if (stone == null) stone = Mat("Rubble", new Color(0.34f, 0.31f, 0.28f));
                    locked.Add(MakeRubble(nd, pad.price, stone));
                }
                nodeCount++;
            }
        }

        // waypoints (classic) or routes (campaign): the same corner cells, but each its own mechanism
        Vector3 spawnAt = CellPos(def.routes[0].corners[0], 0.6f) + Vector3.left * Cell;
        if (!def.isCampaign)
        {
            var wp = new GameObject("WayPoints");
            wp.AddComponent<WayPoints>();
            Vector2Int[] corners = def.routes[0].corners;
            for (int i = 0; i < corners.Length; i++)
            {
                var p = new GameObject("WP" + i).transform;
                p.SetParent(wp.transform);
                p.position = CellPos(corners[i], 0.6f);
            }
        }
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.position = spawnAt;
        if (def.isCampaign) MakeRoutes(def);

        Vector2Int[] first = def.routes[0].corners;
        ArtMap.Dress(map, ground.GetComponent<Renderer>(), pathCells.Select(c => CellPos(c, 0f)).ToList(),
            nodes.GetComponentsInChildren<Node>(), spawn.position, CellPos(first[first.Length - 1], 0f), Cell,
            def.routes.Length > 1 ? def.routes.Skip(1).Select(r => CellPos(r.corners[0], 0.6f) + Vector3.left * Cell).ToArray() : null);

        // game master
        var gm = new GameObject("GameMaster");
        var stats = gm.AddComponent<PlayerStats>();
        stats.startLives = def.startLives;
        stats.startMoney = def.startMoney;
        var manager = gm.AddComponent<GameManager>();
        gm.AddComponent<BuildManager>();
        var spawner = gm.AddComponent<WaveSpawner>();
        spawner.spawnPoint = spawn;
        spawner.enemyPrefab = prefabs[def.enemies[0].name];
        spawner.timeBetweenWaves = def.breakSeconds;
        spawner.waves = waves.ToArray();
        var paused = gm.AddComponent<Paused>();
        TurretUpgrades upgrades = null;
        WaveCallBonus callBonus = null;
        if (def.isCampaign)
        {
            gm.AddComponent<CampaignRules>().mapId = def.id;
            upgrades = gm.AddComponent<TurretUpgrades>();
            upgrades.tracks = MapUnlocks.For(def.id).Select(k => kit.tracks.First(t => t.kind == k)).ToArray();
            callBonus = gm.AddComponent<WaveCallBonus>();
            callBonus.spawner = spawner;
        }

        var shopGo = new GameObject("Shop");
        shopGo.transform.SetParent(gm.transform);
        var shop = shopGo.AddComponent<Shop>();
        shop.standardTurret = Blueprint(shopGo.transform, "Standard", kit.tStd, PriceStd);
        shop.missileLauncher = Blueprint(shopGo.transform, "Missile", kit.tMis, PriceMis);
        shop.LaserLauncher = Blueprint(shopGo.transform, "Laser", kit.tLas, PriceLas);
        CampaignShop campaignShop = null;
        if (def.isCampaign)
        {
            // the first three blueprints are the shared Shop's
            var classic = new[] { shop.standardTurret, shop.missileLauncher, shop.LaserLauncher };
            campaignShop = shopGo.AddComponent<CampaignShop>();
            campaignShop.items = upgrades.tracks.Select(t => new CampaignShop.Item
            {
                kind = t.kind,
                blueprint = classic.FirstOrDefault(b => b.prefab == t.levels[0])
                    ?? Blueprint(shopGo.transform, t.name, t.levels[0], t.baseCost),
            }).ToArray();
        }

        // camera + light
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraController>();

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        ArtAssembler.Light(cam, light);
        ArtEffects.Director();

        // ================= UI =================
        // the builder AI reads the one static classic path: campaign scenes get none
        BuilderController builderAi = def.isCampaign ? null : gm.AddComponent<BuilderController>();
        UiBuilder.Build(shop, paused, manager, spawner, builderAi, kit.ghostOk, kit.ghostNo, kit.ringMat);
        if (def.isCampaign) UiBuilder.CampaignPanels(upgrades, campaignShop, callBonus, def, spawner);
        AudioForge.Place();

        EditorSceneManager.SaveScene(scene, def.scene);
        dir = Gen;
        return nodeCount;
    }

    static Node MakePad(string name, Transform parent, Vector2Int cell, Material material)
    {
        GameObject n = Prim(PrimitiveType.Cube, name, parent, CellPos(cell, 0.2f),
            new Vector3(Cell * 0.88f, 0.4f, Cell * 0.88f), material, false);
        Node nd = n.AddComponent<Node>();
        nd.hoverColor = new Color(0.55f, 0.85f, 0.55f);
        nd.notEnoughMoneyColor = new Color(0.85f, 0.35f, 0.35f);
        nd.positionOffset = new Vector3(0f, 0.2f, 0f);
        return nd;
    }

    /// <summary>Rubble over a pad: the pad stays locked (Node and collider off, rubble as its occupant) until paid for.</summary>
    static LockedPad MakeRubble(Node pad, int price, Material stone)
    {
        var rubble = new GameObject("Rubble " + pad.name);
        rubble.transform.position = pad.transform.position + Vector3.up * 0.2f;
        var box = rubble.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.4f, 0f);
        box.size = new Vector3(Cell * 0.88f, 0.8f, Cell * 0.88f);
        Vector3[] spots = { new Vector3(-0.6f, 0.25f, -0.4f), new Vector3(0.5f, 0.2f, -0.5f), new Vector3(0.1f, 0.3f, 0.5f),
            new Vector3(-0.5f, 0.15f, 0.6f) };
        for (int i = 0; i < spots.Length; i++)
        {
            GameObject chunk = Prim(PrimitiveType.Cube, "Chunk", rubble.transform, rubble.transform.position + spots[i],
                new Vector3(0.9f - 0.1f * i, 0.5f + 0.15f * (i % 2), 0.8f), stone, true);
            chunk.transform.rotation = Quaternion.Euler(0f, 23f + 31f * i, 6f * i);
        }
        var label = new GameObject("Price").AddComponent<TextMeshPro>();
        label.transform.SetParent(rubble.transform, false);
        label.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        label.fontSize = 7f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.80f, 0.65f, 0.40f);
        label.gameObject.AddComponent<Billboard>();

        var locked = rubble.AddComponent<LockedPad>();
        locked.node = pad;
        locked.price = price;
        locked.priceLabel = label;
        label.text = "$" + price;
        // saved locked as well, so an edit-mode check of the scene sees the same state as play mode
        pad.enabled = false;
        pad.GetComponent<Collider>().enabled = false;
        pad.turret = rubble;
        return locked;
    }

    static void MakeRoutes(MapDefinition def)
    {
        var holder = new GameObject("Routes").AddComponent<RouteSet>();
        holder.routes = def.routes.Select(r =>
        {
            var points = new List<Vector3> { CellPos(r.corners[0], 0.6f) + Vector3.left * Cell };
            points.AddRange(r.corners.Select(c => CellPos(c, 0.6f)));
            return new RouteSet.Route { name = r.name, points = points.ToArray() };
        }).ToArray();
    }

    // ---------- map helpers ----------
    static Vector3 CellPos(Vector2Int c, float y) { return new Vector3((c.x + 0.5f) * Cell, y, (c.y + 0.5f) * Cell); }

    static HashSet<Vector2Int> PathCells(MapDefinition def)
    {
        var set = new HashSet<Vector2Int>();
        foreach (MapDefinition.RouteSpec route in def.routes)
        {
            Vector2Int[] corners = route.corners;
            for (int i = 0; i < corners.Length - 1; i++)
            {
                Vector2Int a = corners[i], b = corners[i + 1];
                Vector2Int step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
                for (Vector2Int c = a; c != b; c += step) set.Add(c);
                set.Add(b);
            }
        }
        return set;
    }

    static bool NextToPath(Vector2Int c, HashSet<Vector2Int> path)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if ((dx != 0 || dz != 0) && path.Contains(new Vector2Int(c.x + dx, c.y + dz))) return true;
        return false;
    }

    // ---------- asset helpers ----------
    static Material Mat(string name, Color c, string shader = ArtAssembler.OpaqueShader)
    {
        var m = new Material(Shader.Find(shader)) { color = c };
        AssetDatabase.CreateAsset(m, dir + "/Materials/" + name + ".mat");
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool noCollider)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (noCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Save(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, dir + "/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakeImpact(Material m, string name, bool explosive)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = 0.45f;
        main.startSpeed = 4f;
        main.startSize = 0.28f;
        main.startColor = new Color(1f, 0.8f, 0.35f);
        main.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.2f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
        ArtEffects.DressImpact(go, explosive);
        return Save(go, name);
    }

    static GameObject MakeBullet(string name, Material m, float scale, int damage, float radius, GameObject impact)
    {
        var go = Prim(PrimitiveType.Sphere, name, null, Vector3.zero, Vector3.one * scale, m, true);
        var b = go.AddComponent<Bullet>();
        b.damage = damage;
        b.explosionRadius = radius;
        b.impactEffect = impact;
        ArtEffects.DressBullet(go, radius > 0f);
        return Save(go, name);
    }

    static GameObject MakeTurret(string name, Material body, Material accent, GameObject bullet, float range, float rate,
        bool laser, int dps, Material beam, int level = 1, System.Type field = null)
    {
        var root = new GameObject(level > 1 ? name + "_L" + level : name);
        var head = new GameObject("Head").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0, 0.7f, 0);
        if (!ArtAssembler.DressTurret(root.transform, head, name))
        {
            Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0, 0.2f, 0), new Vector3(1f, 0.4f, 1f), body, true);
            Prim(PrimitiveType.Cube, "Gun", head, Vector3.zero, new Vector3(0.7f, 0.5f, 0.7f), body, true).transform.localPosition = Vector3.zero;
            var barrel = Prim(PrimitiveType.Cube, "Barrel", head, Vector3.zero, new Vector3(0.22f, 0.22f, 1.1f), accent, true);
            barrel.transform.localPosition = new Vector3(0, 0, 0.6f);
        }
        var fp = new GameObject("FirePoint").transform;
        fp.SetParent(head, false);
        fp.localPosition = new Vector3(0, 0, 1.2f);

        var t = root.AddComponent<Turret>();
        t.partToRotate = head;
        t.firePoint = fp;
        t.range = range;
        t.fireRate = rate;
        t.bulletPrefab = bullet;
        t.useLaser = laser;
        if (level > 1) MarkLevel(root.transform, accent, level);
        if (laser)
        {
            var lgo = new GameObject("Laser");
            lgo.transform.SetParent(root.transform, false);
            var lr = lgo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = lr.endWidth = 0.18f;
            lr.useWorldSpace = true;
            lr.sharedMaterial = beam;
            lr.enabled = false;
            t.lineRenderer = lr;
            t.damageOverTime = dps;
            t.slowPct = 0.5f;
        }
        if (field != null)
        {
            root.AddComponent(field);
            t.enabled = false;
        }
        return Save(root, root.name);
    }

    /// <summary>Level 2 and 3 look different: a larger model and one glowing pip per level above the first, in front of the base.</summary>
    static void MarkLevel(Transform root, Material accent, int level)
    {
        root.localScale = Vector3.one * (1f + 0.1f * (level - 1));
        for (int i = 0; i < level - 1; i++)
        {
            GameObject pip = Prim(PrimitiveType.Cube, "LevelPip", root, Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), accent, true);
            pip.transform.localPosition = new Vector3((i - (level - 2) / 2f) * 0.5f, 0.3f, -1.0f);
            pip.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }
    }

    /// <summary>Level prefabs of the campaign turrets, once for all maps: the same models with stronger numbers (TurretUpgrades holds the factors).</summary>
    static TurretUpgrades.Track[] MakeTracks(Kit kit)
    {
        dir = MapDefinition.SharedFolder;
        var tracks = new List<TurretUpgrades.Track>();
        // name, shop prefab, price, body, accent, bullet colour material, bullet scale, damage, splash, range, rate, laser dps
        var specs = new[]
        {
            new { name = "Standard", prefab = kit.tStd, cost = PriceStd, body = kit.steel, accent = kit.orange, bulletMat = kit.orange,
                scale = 0.3f, damage = StdDamage, radius = 0f, range = 9f, rate = 2.2f, laser = false, impact = kit.impact, art = "StandardTurret" },
            new { name = "Missile", prefab = kit.tMis, cost = PriceMis, body = kit.dark, accent = kit.orange, bulletMat = kit.dark,
                scale = 0.45f, damage = MisDamage, radius = 2.6f, range = 12f, rate = 0.7f, laser = false, impact = kit.blast, art = "MissileTurret" },
            new { name = "Laser", prefab = kit.tLas, cost = PriceLas, body = kit.dark, accent = kit.cyan, bulletMat = kit.dark,
                scale = 0f, damage = LaserDps, radius = 0f, range = 8f, rate = 1f, laser = true, impact = kit.impact, art = "LaserTurret" },
        };
        foreach (var s in specs)
        {
            var levels = new GameObject[TurretUpgrades.MaxLevel];
            levels[0] = s.prefab;
            for (int level = 2; level <= TurretUpgrades.MaxLevel; level++)
            {
                GameObject bullet = null;
                if (!s.laser)
                    bullet = MakeBullet(s.art.Replace("Turret", "") + "Shot_L" + level, s.bulletMat, s.scale,
                        (int)TurretUpgrades.Damage(s.damage, level), s.radius, s.impact);
                levels[level - 1] = MakeTurret(s.art, s.body, s.accent, bullet, TurretUpgrades.Range(s.range, level),
                    TurretUpgrades.Rate(s.rate, level), s.laser, s.laser ? (int)TurretUpgrades.Damage(s.damage, level) : 0, kit.beam, level);
            }
            tracks.Add(new TurretUpgrades.Track { name = s.name,
                kind = (CampaignTurret)System.Enum.Parse(typeof(CampaignTurret), s.name), baseCost = s.cost, levels = levels });
        }
        tracks.Add(NewTrack(kit, CampaignTurret.RepairStation, "RepairTurret", new Color(0.35f, 0.85f, 0.45f), typeof(RepairField)));
        tracks.Add(NewTrack(kit, CampaignTurret.Railgun, "RailgunTurret", new Color(0.62f, 0.45f, 0.95f)));
        tracks.Add(NewTrack(kit, CampaignTurret.Frost, "FrostTurret", new Color(0.60f, 0.82f, 0.95f), typeof(SlowField)));
        dir = Gen;
        return tracks.ToArray();
    }

    /// <summary>The three prefabs of a turret that only the campaign has; its numbers are in TurretStats. A support turret has
    /// its field instead of a gun: the Turret component stays (range, pads and panel read it) but is off.</summary>
    static TurretUpgrades.Track NewTrack(Kit kit, CampaignTurret kind, string art, Color colour, System.Type field = null)
    {
        TurretStats s = TurretStats.For(kind);
        Material accent = Mat(art, colour);
        ArtLibrary.Emit(accent, colour * 0.6f);
        var levels = new GameObject[TurretUpgrades.MaxLevel];
        for (int level = 1; level <= levels.Length; level++)
        {
            GameObject bullet = field != null ? null : MakeBullet(art.Replace("Turret", "") + "Shot" + (level > 1 ? "_L" + level : ""),
                accent, 0.5f, (int)s.Damage(level), 0f, kit.impact);
            levels[level - 1] = MakeTurret(art, kit.dark, accent, bullet, s.Range(level), s.FireRate(level), false, 0, kit.beam, level, field);
        }
        return new TurretUpgrades.Track { name = s.Name, kind = kind, baseCost = s.Price, levels = levels };
    }

    static Transform MakeEnemy(MapDefinition.EnemySpec spec, Material m, bool route, Transform splitChild)
    {
        string name = spec.name;
        float scale = spec.scale;
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.localScale = Vector3.one;   // art is fitted at unit scale, the real scale is set below
        go.tag = "Enemy";
        go.GetComponent<Renderer>().sharedMaterial = m;
        ArtAssembler.DressEnemy(go, spec.artRole, scale);
        if (RobotSpec.For(name) != null) ArtAssembler.DressSpecial(go, name);
        go.transform.localScale = Vector3.one * scale;
        var e = go.AddComponent<Enemies>();
        e.health = spec.hp;
        e.startSpeed = spec.speed;
        e.value = spec.value;
        e.armor = spec.armor;
        if (AttackSpec.For(name) != null) MakeAttacker(go, name, scale);
        if (route) go.AddComponent<RouteMovement>();   // campaign: follows its own route, never the static WayPoints
        else go.AddComponent<EnemyMovement>();
        if (name == RobotSpec.MedicName)
            go.AddComponent<HealAura>().ring = ArtAssembler.HealRing(go.transform, HealRules.Range / scale, scale).gameObject;
        if (name == RobotSpec.SplitterName) go.AddComponent<SplitOnDeath>().child = splitChild;

        // world-space health bar
        var cgo = new GameObject("HealthBar", typeof(RectTransform), typeof(Canvas));
        cgo.transform.SetParent(go.transform, false);
        cgo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = cgo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(100, 9);
        cgo.transform.localPosition = new Vector3(0, 2.0f, 0);
        cgo.transform.localScale = Vector3.one * (1.6f / 100f / scale);
        cgo.AddComponent<Billboard>();

        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(cgo.transform, false);
        Stretch(bg.GetComponent<RectTransform>());
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite = sprite;
        bgImg.color = new Color(0.02f, 0.025f, 0.04f, 0.9f);
        var frame = bg.GetComponent<RectTransform>();
        frame.offsetMin = new Vector2(-2.5f, -2.5f);
        frame.offsetMax = new Vector2(2.5f, 2.5f);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(cgo.transform, false);
        Stretch(fill.GetComponent<RectTransform>());
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = sprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        fillImg.color = new Color(0.25f, 0.9f, 0.3f);
        e.HealthBar = fillImg;
        cgo.AddComponent<HealthBarStyle>().fill = fillImg;

        return Save(go, name).transform;
    }

    /// <summary>A turret attacker with its warning line material. The Raider is also repainted red with a gun on its back.</summary>
    static void MakeAttacker(GameObject go, string name, float scale)
    {
        Material warning = Mat("AimLine", new Color(1f, 0.18f, 0.12f), "Universal Render Pipeline/Unlit");
        if (name == AttackSpec.RaiderName) DressRaider(go, name, scale, warning);
        var attacker = go.AddComponent<TurretAttacker>();
        attacker.enemyName = name;
        attacker.warning = warning;
    }

    static void DressRaider(GameObject go, string name, float scale, Material warning)
    {
        var painted = new Dictionary<Material, Material>();
        foreach (Renderer r in go.transform.Find("Visual").GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                if (source == null || !source.HasProperty("_BaseColor")) continue;
                if (!painted.TryGetValue(source, out Material copy))
                {
                    copy = new Material(source);
                    copy.SetColor("_BaseColor", source.GetColor("_BaseColor") * new Color(1f, 0.35f, 0.4f));
                    AssetDatabase.CreateAsset(copy, dir + "/Materials/" + name + "_" + source.name + ".mat");
                    painted[source] = copy;
                }
                materials[i] = copy;
            }
            r.sharedMaterials = materials;
        }
        Prim(PrimitiveType.Cube, "Gun", go.transform, new Vector3(0f, 1.25f, 0.25f) / scale,
            new Vector3(0.22f, 0.22f, 1.1f) / scale, warning, true);
    }

    static TurretBlueprint Blueprint(Transform parent, string name, GameObject prefab, int cost)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var bp = go.AddComponent<TurretBlueprint>();
        bp.prefab = prefab;
        bp.cost = cost;
        return bp;
    }

    static WaveDefinition.Group G(Transform prefab, int count, float interval, float delay = 0f)
    {
        return new WaveDefinition.Group { enemyPrefab = prefab, count = count, spawnInterval = interval, delayBefore = delay };
    }

    static WaveDefinition Wave(int n, params WaveDefinition.Group[] groups)
    {
        var w = ScriptableObject.CreateInstance<WaveDefinition>();
        w.groups = groups;
        AssetDatabase.CreateAsset(w, dir + "/Waves/Wave" + n + ".asset");
        return w;
    }

    // ---------- UI helpers ----------
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
