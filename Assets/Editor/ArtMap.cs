using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Dresses the map: ground, road, node pads and the outpost around the play area. Everything added here is a
/// renderer without a collider, placed with a fixed seed. The node objects keep their transform and collider and
/// only have their own renderer hidden.
/// </summary>
public static class ArtMap
{
    const int Seed = 4217;
    static readonly Rect Play = new Rect(-1.5f, -1f, 39f, 29f);   // x/z area that decor keeps clear of

    static System.Random random;
    static float Range(float a, float b) { return a + (float)random.NextDouble() * (b - a); }

    static Material Ground() { return Tiled("Ground", new Color(0.24f, 0.31f, 0.33f), ArtLibrary.Mottle("mottle_ground", 4f, 64f, 1.3f), 6f); }
    // calm and dark, so the lighter robots stand out on it
    static Material Road() { return Tiled("RoadBed", new Color(0.19f, 0.185f, 0.21f), ArtLibrary.Mottle("mottle_road", 6f, 90f, 0.8f), 1f); }
    static Material Kerb() { return ArtLibrary.Lit("Kerb", new Color(0.27f, 0.30f, 0.37f)); }
    // the pads sit close to the ground colour: they mark places, the turrets are the objects
    static Material Pad() { return ArtLibrary.Lit("Pad", new Color(0.19f, 0.235f, 0.27f)); }
    static Material PadRim() { return ArtLibrary.Lit("PadRim", new Color(0.15f, 0.185f, 0.22f)); }

    static Material Tiled(string name, Color tint, Texture2D map, float tiling)
    {
        Material m = ArtLibrary.Lit(name, tint, map);
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        m.SetColor("_SpecColor", Color.black);
        return m;
    }

    public static void Dress(Transform map, Renderer ground, List<Vector3> pathCells, Node[] nodes, Vector3 spawn,
        Vector3 exit, float cell, Vector3[] moreSpawns = null)
    {
        random = new System.Random(Seed);
        ground.transform.localScale = new Vector3(150f, 0.1f, 120f);
        ground.sharedMaterial = Ground();

        var road = new GameObject("RoadDetail").transform;
        road.SetParent(map, false);
        DressRoad(map, road, pathCells, spawn, exit, cell, moreSpawns);
        DressNodes(map, nodes);

        var decor = new GameObject("Decor").transform;
        decor.SetParent(map, false);
        DressInterior(decor, pathCells, nodes, cell);
        DressRing(decor);
        DressGate(decor, spawn, "Spawn", new Color(2.8f, 0.2f, 0.1f));
        DressGate(decor, exit, "Exit", new Color(0.1f, 1.6f, 2.6f));
        if (moreSpawns != null)
            foreach (Vector3 other in moreSpawns) DressGate(decor, other, "Spawn", new Color(2.8f, 0.2f, 0.1f));
        DressProps(decor);
        foreach (Transform t in decor.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        // grass and pebbles are too small for their shadows to be worth drawing
        foreach (Renderer r in map.GetComponentsInChildren<Renderer>())
        {
            string kind = r.transform.parent.parent != null ? r.transform.parent.parent.name : "";
            if (r.transform.parent.name.StartsWith("decor.grass") || r.transform.parent.name.StartsWith("decor.pebble")
                || kind.StartsWith("decor.grass") || kind.StartsWith("decor.pebble"))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // ---------- road ----------

    static void DressRoad(Transform map, Transform parent, List<Vector3> cells, Vector3 spawn, Vector3 exit, float cell,
        Vector3[] moreSpawns)
    {
        Material bed = Road(), kerb = Kerb();
        Mesh cube = ArtLibrary.Cube();
        var all = new List<Vector3>(cells);
        // The road runs on past the play area, so it does not start and stop in mid air.
        for (int i = 0; i < 9; i++) all.Add(new Vector3(spawn.x - i * cell, 0f, spawn.z));
        for (int i = 1; i < 9; i++) all.Add(new Vector3(exit.x + i * cell, 0f, exit.z));
        if (moreSpawns != null)
            foreach (Vector3 other in moreSpawns)
                for (int i = 0; i < 9; i++) all.Add(new Vector3(other.x - i * cell, 0f, other.z));
        foreach (Transform t in map)
            if (t.name == "Road") t.GetComponent<Renderer>().sharedMaterial = bed;

        bool IsRoad(Vector3 p) { return all.Any(c => Mathf.Abs(c.x - p.x) < 0.1f && Mathf.Abs(c.z - p.z) < 0.1f); }
        foreach (Vector3 c in all)
        {
            if (!cells.Contains(c))
                ArtLibrary.Part(parent, "RoadRun", cube, bed, new Vector3(c.x, 0.048f, c.z), new Vector3(cell, 0.1f, cell));
            foreach (Vector3 side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                if (IsRoad(c + side * cell)) continue;
                bool alongX = side.z != 0f;
                Vector3 edge = new Vector3(c.x, 0.09f, c.z) + side * (cell * 0.5f - 0.08f);
                ArtLibrary.Part(parent, "Kerb", cube, kerb, edge,
                    alongX ? new Vector3(cell, 0.14f, 0.2f) : new Vector3(0.2f, 0.14f, cell));
            }
            // loose stones give the flat bed some grain
            for (int i = 0; i < 2; i++)
                Place(parent, i == 0 ? "decor.pebble1" : "decor.pebble2",
                    new Vector3(c.x + Range(-1.1f, 1.1f), 0.08f, c.z + Range(-1.1f, 1.1f)), Range(0.22f, 0.45f));
        }
    }

    // ---------- build pads ----------

    static void DressNodes(Transform map, Node[] nodes)
    {
        var pads = new GameObject("Pads").transform;
        pads.SetParent(map, false);
        Mesh cube = ArtLibrary.Cube();
        Material tick = ArtLibrary.Lit("PadTick", new Color(0.20f, 0.36f, 0.42f));
        Material ok = ArtLibrary.Glow("HoverAllowed", new Color(0.15f, 1.4f, 0.55f, 0.9f));
        Material no = ArtLibrary.Glow("HoverDenied", new Color(1.6f, 0.1f, 0.08f, 0.9f));
        foreach (Node node in nodes)
        {
            Vector3 at = new Vector3(node.transform.position.x, 0f, node.transform.position.z);
            // top of the pad is the node's top (0.4), where turrets are placed
            ArtLibrary.Part(pads, "PadTop", ArtLibrary.Prism(8, 0.9f), Pad(), at, new Vector3(2.2f, 0.4f, 2.2f))
                .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                ArtLibrary.Part(pads, "Tick", cube, tick, at + turn * new Vector3(0f, 0.405f, 0.72f),
                    new Vector3(0.3f, 0.015f, 0.05f), new Vector3(0f, turn.eulerAngles.y, 0f));
            }

            Renderer marker = ArtLibrary.Pool(pads, ok, at + Vector3.up * 0.43f, 3.8f);
            marker.enabled = false;
            Renderer ring = ArtLibrary.Part(pads, "Ring", ArtLibrary.Ring(8, 0.82f), ok, at + Vector3.up * 0.44f,
                new Vector3(2.7f, 1f, 2.7f));
            ring.enabled = false;
            var highlight = node.gameObject.AddComponent<NodeHighlight>();
            highlight.marker = marker;
            highlight.ring = ring;
            highlight.allowed = ok;
            highlight.denied = no;
            node.GetComponent<Renderer>().enabled = false;
        }
    }

    // ---------- scenery ----------

    static GameObject Place(Transform parent, string role, Vector3 at, float size, float tilt = 0f)
    {
        var holder = new GameObject(role);
        GameObject model = ArtLibrary.Spawn(role, holder.transform);
        if (model == null)
        {
            Object.DestroyImmediate(holder);
            return null;
        }
        ArtLibrary.Fit(model, size, Vector3.zero, 0f);
        holder.transform.SetParent(parent, false);
        holder.transform.position = at;
        holder.transform.rotation = Quaternion.Euler(Range(-tilt, tilt), Range(0f, 360f), Range(-tilt, tilt));
        return holder;
    }

    static void Crystals(Transform parent, Vector3 at, float size)
    {
        if (Place(parent, size > 1.2f ? "decor.crystal2" : "decor.crystal1", at, size) == null) return;
        Material glow = ArtLibrary.Glow("CrystalPool", new Color(0.03f, 0.45f, 0.65f, 0.75f));
        ArtLibrary.Pool(parent, glow, new Vector3(at.x, 0.03f, at.z), size * 3.2f);
    }

    // Low scenery on the free cells inside the play area: it must never hide a pad or a robot.
    static void DressInterior(Transform parent, List<Vector3> path, Node[] nodes, float cell)
    {
        var taken = path.Concat(nodes.Select(n => n.transform.position)).ToList();
        for (float x = cell * 0.5f; x < 36f; x += cell)
            for (float z = cell * 0.5f; z < 27f; z += cell)
            {
                if (taken.Any(t => Mathf.Abs(t.x - x) < 0.5f && Mathf.Abs(t.z - z) < 0.5f)) continue;
                Vector3 At() { return new Vector3(x + Range(-1f, 1f), 0f, z + Range(-1f, 1f)); }
                Place(parent, "decor.rock" + (1 + random.Next(3)), At(), Range(0.8f, 1.7f), 8f);
                Place(parent, "decor.grass" + (1 + random.Next(2)), At(), Range(0.6f, 1.0f));
                if (random.Next(3) == 0) Crystals(parent, At(), Range(0.6f, 1.0f));
            }
    }

    static bool Clear(float x, float z)
    {
        bool onRoadRun = (x < 0f && Mathf.Abs(z - 4.5f) < 3f) || (x > 36f && Mathf.Abs(z - 22.5f) < 3f);
        return !Play.Contains(new Vector2(x, z)) && !onRoadRun;
    }

    static void DressRing(Transform parent)
    {
        // only what the camera can see: the ring costs triangles
        for (float x = -18f; x <= 54f; x += 3.6f)
            for (float z = -9f; z <= 38f; z += 3.6f)
            {
                float px = x + Range(-1.4f, 1.4f), pz = z + Range(-1.4f, 1.4f);
                if (!Clear(px, pz)) continue;
                var at = new Vector3(px, 0f, pz);
                int roll = random.Next(100);
                // tall trees stay behind and beside the map, never between it and the camera
                if (roll < 17 && pz > 3f)
                    Place(parent, random.Next(3) == 0 ? "decor.deadtree" + (1 + random.Next(3)) : "decor.pine" + (1 + random.Next(2)),
                        at, Range(3.8f, 6.8f), 3f);
                else if (roll < 50) Place(parent, "decor.rock" + (1 + random.Next(3)), at, Range(1.0f, 3.0f), 10f);
                else if (roll < 64) Place(parent, "decor.grass" + (1 + random.Next(2)), at, Range(0.7f, 1.3f));
                else if (roll < 68) Crystals(parent, at, Range(0.8f, 1.6f));
                else if (roll < 84) Place(parent, "decor.pebble" + (1 + random.Next(2)), at, Range(0.4f, 0.9f));
            }
    }

    // Two pylons and a light pool mark where the enemies come from and what they are heading for.
    static void DressGate(Transform parent, Vector3 at, string name, Color hdr)
    {
        Material light = ArtLibrary.Emit(ArtLibrary.Lit("Gate" + name, new Color(0.05f, 0.05f, 0.06f)), hdr);
        Material metal = ArtLibrary.Lit("Gunmetal", new Color(0.15f, 0.17f, 0.21f));
        Mesh cube = ArtLibrary.Cube();
        foreach (float side in new[] { -1.85f, 1.85f })
        {
            var p = new Vector3(at.x, 0f, at.z + side);
            ArtLibrary.Part(parent, "Pylon", ArtLibrary.Prism(6, 0.6f), metal, p, new Vector3(0.9f, 2.4f, 0.9f));
            ArtLibrary.Part(parent, "Lamp", ArtLibrary.Prism(6, 1f), light, p + Vector3.up * 2.4f, new Vector3(0.58f, 0.22f, 0.58f));
            ArtLibrary.Part(parent, "Seam", cube, light, p + new Vector3(0f, 1.0f, -side * 0.19f), new Vector3(0.09f, 1.3f, 0.09f));
        }
        Color pool = hdr * 0.2f;
        pool.a = 0.8f;
        ArtLibrary.Pool(parent, ArtLibrary.Glow("Gate" + name + "Pool", pool), new Vector3(at.x, 0.13f, at.z), 6.5f);
    }

    static void DressProps(Transform parent)
    {
        // supply dump behind the exit, the thing the robots are after
        Place(parent, "prop.cratelarge", new Vector3(39.5f, 0f, 26.5f), 3.0f);
        Place(parent, "prop.crate", new Vector3(40.5f, 0f, 18.5f), 1.7f);
        Place(parent, "prop.crate", new Vector3(42f, 0f, 19.6f), 1.3f);
        Place(parent, "prop.barrel", new Vector3(38.3f, 0f, 19f), 1.3f);
        Place(parent, "prop.barrel", new Vector3(38.9f, 0f, 17.7f), 1.3f);
        Place(parent, "prop.dish", new Vector3(34f, 0f, 29.5f), 4.2f);
        Place(parent, "prop.cratelarge", new Vector3(12f, 0f, 29.5f), 2.6f);
        Place(parent, "prop.barrel", new Vector3(14.2f, 0f, 29f), 1.3f);
        Place(parent, "prop.crate", new Vector3(-3.5f, 0f, 16f), 1.6f);
        Place(parent, "prop.barrel", new Vector3(-3f, 0f, 14.4f), 1.3f);
        foreach (Vector3 p in new[] { new Vector3(-5f, 0f, 7.6f), new Vector3(-8.5f, 0f, 1.4f), new Vector3(-3.2f, 0f, 1.2f) })
            Place(parent, "prop.mine", p, 1.0f);
    }
}
