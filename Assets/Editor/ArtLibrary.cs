using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Asset helpers for ArtAssembler and ArtMap: import settings, palette materials, generated meshes and textures,
/// and the role to model catalog. Everything is created or updated in place, so rebuilding keeps asset ids.
/// </summary>
public static class ArtLibrary
{
    const string Root = "Assets/Art";
    const string Packs = "Assets/ThirdParty";
    const string SciFi = Packs + "/Quaternius/SciFiEssentialsKit/";
    const string Nature = Packs + "/Quaternius/StylizedNatureMegaKit/";
    const string Kenney = Packs + "/Kenney/TowerDefenseKit/";
    const string CatalogPath = Root + "/ArtCatalog.asset";

    static readonly string[,] Roles =
    {
        { "turret.std.gun", SciFi + "Gun_Rifle" }, { "turret.las.gun", SciFi + "Gun_Sniper" },
        { "enemy.grunt", SciFi + "Enemy_QuadShell" }, { "enemy.fast", SciFi + "Enemy_EyeDrone" },
        { "enemy.tank", SciFi + "Enemy_Trilobite" }, { "enemy.armored", SciFi + "Enemy_QuadShell" },
        { "enemy.boss", SciFi + "Enemy_Trilobite" },
        { "prop.barrel", SciFi + "Prop_Barrel1" }, { "prop.crate", SciFi + "Prop_Crate" },
        { "prop.cratelarge", SciFi + "Prop_Crate_Large" }, { "prop.dish", SciFi + "Prop_SatelliteDish" },
        { "prop.mine", SciFi + "Prop_Mine" },
        { "decor.deadtree1", Nature + "DeadTree_1" }, { "decor.deadtree2", Nature + "DeadTree_2" },
        { "decor.deadtree3", Nature + "DeadTree_3" }, { "decor.pine1", Nature + "Pine_1" },
        { "decor.pine2", Nature + "Pine_3" }, { "decor.rock1", Nature + "Rock_Medium_1" },
        { "decor.rock2", Nature + "Rock_Medium_2" }, { "decor.rock3", Nature + "Rock_Medium_3" },
        { "decor.pebble1", Nature + "Pebble_Round_1" }, { "decor.pebble2", Nature + "Pebble_Round_3" },
        { "decor.grass1", Nature + "Grass_Wispy_Short" }, { "decor.grass2", Nature + "Grass_Wispy_Tall" },
        { "decor.crystal1", Kenney + "detail-crystal" }, { "decor.crystal2", Kenney + "detail-crystal-large" },
    };

    static ArtCatalog catalog;
    static readonly Dictionary<string, Material> ModelMaterials = new Dictionary<string, Material>();

    // ---------- import settings and catalog ----------

    /// <summary>Applies the import settings of the third-party files and loads (or creates) the catalog.</summary>
    public static void Prepare()
    {
        foreach (string dir in new[] { "Materials", "Meshes", "Textures", "Animation" })
            Directory.CreateDirectory(Root + "/" + dir);
        AssetDatabase.Refresh();
        ModelMaterials.Clear();
        if (AssetDatabase.IsValidFolder(Packs))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Packs }))
                ImportTexture(AssetDatabase.GUIDToAssetPath(guid));
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Packs }))
                ImportModel(AssetDatabase.GUIDToAssetPath(guid));
        }

        catalog = AssetDatabase.LoadAssetAtPath<ArtCatalog>(CatalogPath);
        if (catalog != null) return;
        catalog = ScriptableObject.CreateInstance<ArtCatalog>();
        for (int i = 0; i < Roles.GetLength(0); i++)
            catalog.entries.Add(new ArtCatalog.Entry
            {
                role = Roles[i, 0],
                model = AssetDatabase.LoadAssetAtPath<GameObject>(Roles[i, 1] + ".fbx"),
            });
        AssetDatabase.CreateAsset(catalog, CatalogPath);
    }

    static void ImportTexture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        var type = path.EndsWith("_Normal.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool leaves = path.Contains("Leaf") || path.Contains("Grass");
        if (importer.textureType == type && importer.maxTextureSize == 1024 && importer.alphaIsTransparency == leaves
            && importer.crunchedCompression)
            return;
        importer.crunchedCompression = true;   // about half the download of plain block compression
        importer.compressionQuality = 75;
        importer.textureType = type;
        importer.maxTextureSize = 1024;
        importer.alphaIsTransparency = leaves;
        importer.SaveAndReimport();
    }

    static void ImportModel(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        bool rigged = Path.GetFileName(path).StartsWith("Enemy_");
        var animation = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (importer.animationType == animation && !importer.importCameras && !importer.addCollider
            && importer.generateMeshLods && importer.meshCompression == ModelImporterMeshCompression.Medium
            && (!rigged || importer.clipAnimations.Length > 0))
            return;
        importer.meshCompression = ModelImporterMeshCompression.Medium;   // download size
        importer.generateMeshLods = true;   // reduced index ranges, used to stay inside the triangle budget
        importer.importCameras = false;
        importer.importLights = false;
        importer.addCollider = false;
        importer.animationType = animation;
        importer.importAnimation = rigged;
        if (rigged)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
                clip.loopTime = clip.name.EndsWith("Walk") || clip.name.EndsWith("Run") || clip.name.EndsWith("Idle");
            importer.clipAnimations = clips;
        }
        importer.SaveAndReimport();
    }

    /// <summary>A fresh instance of the model for a role with palette materials, or null to keep the primitive.</summary>
    public static GameObject Spawn(string role, Transform parent)
    {
        GameObject asset = catalog != null ? catalog.Get(role) : null;
        if (asset == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.transform.SetParent(parent, false);
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = ModelMaterial(mats[i] != null ? mats[i].name : "");
            r.sharedMaterials = mats;
            var skinned = r as SkinnedMeshRenderer;
            Mesh mesh = skinned != null ? skinned.sharedMesh
                : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            if (mesh != null && mesh.lodCount > 1)
                r.forceMeshLod = (short)Mathf.Min(Detail(role), mesh.lodCount - 1);
        }
        return go;
    }

    // How far each model is simplified (0 is the full mesh, each step roughly halves it). Small on screen goes further.
    static int Detail(string role)
    {
        if (role.EndsWith(".gun")) return 3;
        if (role.StartsWith("prop.") || role == "enemy.grunt" || role == "enemy.armored") return 2;
        if (role.StartsWith("enemy.")) return 1;
        if (role.StartsWith("decor.pebble")) return 2;
        if (role.StartsWith("decor.rock") || role.StartsWith("decor.grass")) return 1;
        return role.StartsWith("decor.pine") || role.StartsWith("decor.deadtree") ? 2 : 0;
    }

    /// <summary>The looping controller for an enemy model: its walk clip, or idle for the flying drone.</summary>
    public static RuntimeAnimatorController WalkController(string role)
    {
        AnimationClip clip = Clip(role, "Walk") ?? Clip(role, "Idle");
        if (clip == null) return null;
        string path = Root + "/Animation/" + catalog.Get(role).name + ".controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        return existing != null ? existing : AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
    }

    public static AnimationClip Clip(string role, string suffix)
    {
        GameObject asset = catalog != null ? catalog.Get(role) : null;
        if (asset == null) return null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)))
            if (o is AnimationClip c && c.name.EndsWith(suffix) && !c.name.StartsWith("__preview"))
                return c;
        return null;
    }

    // ---------- materials ----------

    static Texture2D Tex(string path) { return AssetDatabase.LoadAssetAtPath<Texture2D>(path); }

    // Palette for the imported material slots: pack textures, pushed darker and less saturated.
    static Material ModelMaterial(string slot)
    {
        if (ModelMaterials.TryGetValue(slot, out Material m)) return m;
        string s = SciFi + "Textures/", n = Nature + "Textures/";
        var gunmetal = new Color(0.72f, 0.76f, 0.84f);
        switch (slot)
        {
            case "MI_Enemies":
                m = Lit("Enemies", new Color(0.68f, 0.70f, 0.78f), Tex(s + "T_Enemies_BaseColor.png"), Tex(s + "T_Enemies_Normal.png"));
                Emit(m, new Color(4f, 0.9f, 0.3f), Tex(s + "T_Enemies_Emissive.png"));
                break;
            case "MI_Enemies_Large":
                m = Lit("EnemiesLarge", new Color(0.70f, 0.78f, 0.94f), Tex(s + "T_Enemies_Large_BaseColor.png"),
                    Tex(s + "T_Enemies_Large_Normal.png"));
                Emit(m, new Color(4f, 0.5f, 0.2f), Tex(s + "T_Enemies_Large_Emissive.png"));
                break;
            case "MI_Guns_Batch1":
                m = Lit("Guns1", gunmetal, Tex(s + "T_Guns_Batch1_BaseColor.png"));
                Emit(m, new Color(3f, 1.6f, 0.4f), Tex(s + "T_Guns_Batch1_Emissive.png"));
                break;
            case "MI_Guns_Batch2":
                m = Lit("Guns2", gunmetal, Tex(s + "T_Guns_Batch2_BaseColor.png"));
                Emit(m, new Color(0.4f, 2.6f, 3.2f), Tex(s + "T_Guns_Batch2_Emissive.png"));
                break;
            case "MI_Props_Crates":
                m = Lit("Crates", new Color(0.5f, 0.55f, 0.55f), Tex(s + "T_Props_Crates_BaseColor.png"));
                break;
            case "MI_Props_Batch1": m = Lit("Props1", gunmetal, Tex(s + "T_Props_Batch1_BaseColor.png")); break;
            case "MI_Props_Batch2": m = Lit("Props2", gunmetal, Tex(s + "T_Props_Batch2_BaseColor.png")); break;
            case "MI_Trim_01": m = Lit("Trim1", gunmetal, Tex(s + "T_Trim_01_BaseColor.png")); break;
            case "MI_Trim_02": m = Lit("Trim2", gunmetal, Tex(s + "T_Trim_02_BaseColor.png")); break;
            case "MI_Trim_03_Dark": m = Lit("Trim3", gunmetal, Tex(s + "T_Trim_03_Dark.png")); break;
            case "Bark_DeadTree":
                m = Lit("BarkDead", new Color(0.55f, 0.52f, 0.55f), Tex(n + "Bark_DeadTree.png"));
                break;
            case "Bark_NormalTree":
                m = Lit("BarkPine", new Color(0.45f, 0.42f, 0.45f), Tex(n + "Bark_NormalTree.png"));
                break;
            case "Leaves_Pine":
                m = Cutout(Lit("PineLeaves", new Color(0.30f, 0.46f, 0.50f), Tex(n + "Leaf_Pine_C.png")));
                break;
            case "Grass":
                m = Cutout(Lit("GrassBlades", new Color(0.34f, 0.46f, 0.46f), Tex(n + "Grass.png")));
                break;
            case "Rocks": m = Lit("Rocks", new Color(0.42f, 0.44f, 0.52f), Tex(n + "Rocks_Diffuse.png")); break;
            case "PathRocks":
                m = Lit("PathRocks", new Color(0.45f, 0.43f, 0.45f), Tex(n + "PathRocks_Diffuse.png"));
                break;
            default:   // the crystal kit has one colour-map material: replaced by a glowing mineral
                m = Lit("Crystal", new Color(0.10f, 0.28f, 0.34f));
                Emit(m, new Color(0.05f, 0.75f, 1.0f));
                break;
        }
        ModelMaterials[slot] = m;
        return m;
    }

    /// <summary>Swaps the materials of a model for darker tinted copies, sharing the pack textures. The glow replaces
    /// the pack's bright emissive colour.</summary>
    public static void Tint(GameObject go, string name, Color tint, Color glow)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var copy = new Material(mats[i]) { name = name + "_" + mats[i].name };
                copy.SetColor("_BaseColor", mats[i].GetColor("_BaseColor") * tint);
                if (copy.IsKeywordEnabled("_EMISSION")) copy.SetColor("_EmissionColor", glow);
                mats[i] = Store(copy.name, copy);
            }
            r.sharedMaterials = mats;
        }
    }

    static Material Store(string name, Material fresh)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(fresh, path);
            return fresh;
        }
        existing.shader = fresh.shader;
        existing.CopyPropertiesFromMaterial(fresh);
        Object.DestroyImmediate(fresh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    public static Material Lit(string name, Color color, Texture2D map = null, Texture2D normal = null)
    {
        var m = new Material(Shader.Find(ArtAssembler.OpaqueShader)) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetColor("_SpecColor", new Color(0.18f, 0.20f, 0.24f));
        m.SetFloat("_Smoothness", 0.45f);
        m.enableInstancing = true;
        if (map != null) m.SetTexture("_BaseMap", map);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        return Store(name, m);
    }

    public static Material Emit(Material m, Color hdr, Texture2D map = null)
    {
        m.SetColor("_EmissionColor", hdr);
        if (map != null) m.SetTexture("_EmissionMap", map);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Cutout(Material m)
    {
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.4f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.renderQueue = 2450;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Turns a URP particle material into an additive transparent one (sparks, beams, light pools).</summary>
    public static void Additive(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
    }

    /// <summary>Gives a particle material round soft-edged dots instead of hard squares.</summary>
    public static void Soft(Material m)
    {
        m.SetTexture("_BaseMap", RadialTexture());
        Additive(m);
    }

    /// <summary>A soft round pool of light, used where a real point light would cost too much.</summary>
    public static Material Glow(string name, Color hdr)
    {
        var m = new Material(Shader.Find(ArtAssembler.EffectShader)) { name = name };
        m.SetColor("_BaseColor", hdr);
        m.SetTexture("_BaseMap", RadialTexture());
        Additive(m);
        return Store(name, m);
    }

    // ---------- generated textures and meshes ----------

    static Texture2D SaveTexture(string name, int size, System.Func<float, float, Color> pixel, bool clamp)
    {
        string path = Root + "/Textures/" + name + ".png";
        if (File.Exists(path)) return Tex(path);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.alphaIsTransparency = clamp;
        importer.SaveAndReimport();
        return Tex(path);
    }

    static Texture2D RadialTexture()
    {
        return SaveTexture("radial", 128, (u, v) =>
        {
            float d = Mathf.Clamp01(1f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f);
            return new Color(1f, 1f, 1f, d * d);
        }, true);
    }

    // Perlin noise blended across the edges so the texture tiles without seams.
    static float Tiled(float u, float v, float freq, float seed)
    {
        float P(float x, float y) { return Mathf.PerlinNoise(seed + x * freq, seed + y * freq); }
        float a = Mathf.Lerp(P(u, v), P(u - 1f, v), u);
        float b = Mathf.Lerp(P(u, v - 1f), P(u - 1f, v - 1f), u);
        return Mathf.Lerp(a, b, v);
    }

    /// <summary>A grey mottled map: broad patches plus fine grain, to be tinted by the material colour.</summary>
    public static Texture2D Mottle(string name, float patches, float grain, float contrast)
    {
        return SaveTexture(name, 512, (u, v) =>
        {
            float t = 0.55f * Tiled(u, v, patches, 3.1f) + 0.3f * Tiled(u, v, patches * 4f, 17.7f)
                + 0.15f * Tiled(u, v, grain, 41.3f);
            float g = Mathf.Clamp01(0.78f + (t - 0.5f) * contrast);
            return new Color(g, g, g, 1f);
        }, false);
    }

    static Mesh SaveMesh(string name, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {
        string path = Root + "/Meshes/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.SetUVs(0, uvs);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>Flat-shaded prism from y=0 to y=1 with bottom radius 0.5 and top radius 0.5 * taper.</summary>
    public static Mesh Prism(int sides, float taper)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        var uv = new List<Vector2>();
        Vector3 At(int i, float y)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / sides;
            float r = y > 0.5f ? 0.5f * taper : 0.5f;
            return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            foreach (Vector3 p in new[] { a, b, c })
            {
                t.Add(v.Count);
                v.Add(p);
                uv.Add(new Vector2(p.x + 0.5f, p.z + 0.5f));
            }
        }
        for (int i = 0; i < sides; i++)
        {
            Tri(At(i, 0f), At(i + 1, 0f), At(i + 1, 1f));
            Tri(At(i, 0f), At(i + 1, 1f), At(i, 1f));
            Tri(new Vector3(0f, 1f, 0f), At(i, 1f), At(i + 1, 1f));
        }
        return SaveMesh("prism" + sides + "_" + Mathf.RoundToInt(taper * 100f), v, t, uv);
    }

    /// <summary>A flat polygon outline of outer radius 0.5, facing up.</summary>
    public static Mesh Ring(int sides, float inner)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        var uv = new List<Vector2>();
        for (int i = 0; i < sides; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / sides;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            v.Add(dir * 0.5f);
            v.Add(dir * (0.5f * inner));
            // the middle of the soft dot texture, so the outline is solid
            uv.Add(new Vector2(0.5f, 0.6f));
            uv.Add(new Vector2(0.5f, 0.5f));
            int o = i * 2, n = (i + 1) % sides * 2;
            t.AddRange(new[] { o, n, n + 1, o, n + 1, o + 1 });
        }
        return SaveMesh("ring" + sides + "_" + Mathf.RoundToInt(inner * 100f), v, t, uv);
    }

    /// <summary>A unit square lying on the ground, facing up.</summary>
    public static Mesh Flat()
    {
        return SaveMesh("flat",
            new List<Vector3> { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) },
            new List<int> { 0, 1, 2, 0, 2, 3 },
            new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
    }

    public static Mesh Cube() { return Resources.GetBuiltinResource<Mesh>("Cube.fbx"); }

    /// <summary>A visual-only piece: mesh and renderer, never a collider.</summary>
    public static Renderer Part(Transform parent, string name, Mesh mesh, Material m, Vector3 pos, Vector3 scale,
        Vector3 euler = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        return r;
    }

    public static Renderer Pool(Transform parent, Material glow, Vector3 pos, float size)
    {
        Renderer r = Part(parent, "Glow", Flat(), glow, pos, new Vector3(size, 1f, size));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    /// <summary>World bounds of the posed geometry (skinned meshes are baked, their stored bounds are not reliable).</summary>
    public static Bounds Measure(GameObject go)
    {
        var bounds = new Bounds();
        bool any = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh;
            var skinned = r as SkinnedMeshRenderer;
            if (skinned != null)
            {
                mesh = new Mesh();
                skinned.BakeMesh(mesh, true);
            }
            else
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null) continue;
                mesh = filter.sharedMesh;
            }
            foreach (Vector3 v in mesh.vertices)
            {
                Vector3 w = r.transform.TransformPoint(v);
                if (!any) bounds = new Bounds(w, Vector3.zero);
                bounds.Encapsulate(w);
                any = true;
            }
            if (skinned != null) Object.DestroyImmediate(mesh);
        }
        return bounds;
    }

    /// <summary>Scales a model so its longest side is <paramref name="size"/> and centres it on a point; anchorY picks
    /// which height of the bounds lands there (0 bottom, 0.5 middle). The parent must not be rotated or scaled.</summary>
    public static void Fit(GameObject go, float size, Vector3 at, float anchorY)
    {
        Bounds b = Measure(go);
        float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (longest < 0.0001f) return;
        go.transform.localScale *= size / longest;
        b = Measure(go);
        var anchor = new Vector3(b.center.x, b.min.y + b.size.y * anchorY, b.center.z);
        go.transform.position += at - anchor;
    }
}
