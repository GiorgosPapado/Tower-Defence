using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Presentation side of the generated project: render pipeline, lighting, post-processing and the models that dress
/// turrets and enemies. Called by SceneBuilder. Only adds visual children and disables primitive renderers: colliders,
/// root scales, the turret pivot and the fire point stay exactly as SceneBuilder made them.
/// </summary>
public static class ArtAssembler
{
    const string Dir = "Assets/Art/Rendering";
    const string PipelinePath = Dir + "/URP.asset";
    const string RendererPath = Dir + "/URP_Renderer.asset";
    const string VolumePath = Dir + "/GameVolume.asset";

    public const string OpaqueShader = "Universal Render Pipeline/Simple Lit";
    public const string EffectShader = "Universal Render Pipeline/Particles/Unlit";

    /// <summary>Makes URP and Linear colour space the project settings. Safe to run repeatedly.</summary>
    public static void EnsurePipeline()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            renderer.renderingMode = RenderingMode.Forward;
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        Configure(pipeline);

        GraphicsSettings.defaultRenderPipeline = pipeline;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // Keeps post-processing shader variants we never use out of the WebGL build.
        if (GraphicsSettings.TryGetRenderPipelineSettings(out URPShaderStrippingSetting stripping))
            stripping.stripUnusedPostProcessingVariants = true;
    }

    // Several of these have no public setter, so they are written through the serialized fields.
    static void Configure(UniversalRenderPipelineAsset pipeline)
    {
        var so = new SerializedObject(pipeline);
        so.FindProperty("m_SupportsHDR").boolValue = true;
        so.FindProperty("m_MSAA").intValue = 1;
        so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
        so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
        so.FindProperty("m_ShadowDistance").floatValue = 68f;
        so.FindProperty("m_ShadowCascadeCount").intValue = 1;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.Disabled;
        so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pipeline);
    }

    /// <summary>Night outpost: warm key light, cool ambient shadows, distance fog, and the camera grading.</summary>
    public static void Light(Camera camera, Light sun)
    {
        sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
        sun.color = new Color(1f, 0.82f, 0.64f);
        sun.intensity = 2.9f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.72f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.46f, 0.68f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.24f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.07f, 0.11f, 0.18f);
        RenderSettings.fogStartDistance = 48f;
        RenderSettings.fogEndDistance = 100f;

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.fieldOfView = 45f;
        // framed so the lowest and highest rows of pads stay clear of the HUD (see UiBuilder)
        camera.transform.position = new Vector3(18f, 35f, -9.5f);
        camera.transform.rotation = Quaternion.Euler(61f, 0f, 0f);
        AddPostProcessing(camera);
    }

    static void AddPostProcessing(Camera camera)
    {
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var volume = new GameObject("Post Processing").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = Profile();
    }

    static VolumeProfile Profile()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);
        }
        foreach (VolumeComponent old in profile.components)
            if (old != null) Object.DestroyImmediate(old, true);
        profile.components.Clear();

        Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
        var bloom = Add<Bloom>(profile);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.62f);
        var grade = Add<ColorAdjustments>(profile);
        grade.postExposure.Override(0.7f);
        grade.contrast.Override(8f);
        grade.saturation.Override(-4f);
        var vignette = Add<Vignette>(profile);
        vignette.intensity.Override(0.27f);
        vignette.smoothness.Override(0.5f);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static T Add<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T component = profile.Add<T>();
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    // ---------- turrets ----------

    // Head pivot height and muzzle reach are fixed by SceneBuilder (Head at y 0.7, FirePoint at head z 1.2).
    static Material Metal() { return ArtLibrary.Lit("Gunmetal", new Color(0.27f, 0.31f, 0.38f)); }
    static Material Plate() { return ArtLibrary.Lit("Plating", new Color(0.30f, 0.35f, 0.44f)); }
    const float TurretSize = 1.2f;   // visual only: the pivot and fire point do not move

    static Material Accent(string name, Color hdr)
    {
        return ArtLibrary.Emit(ArtLibrary.Lit("Accent" + name, new Color(0.05f, 0.05f, 0.06f)), hdr);
    }

    static Color TurretGlow(string kind)
    {
        switch (kind)
        {
            case "Laser": return new Color(0.1f, 1.8f, 2.6f);
            case "Missile": return new Color(2.6f, 0.25f, 0.12f);
            case "Railgun": return new Color(1.3f, 0.6f, 2.6f);
            case "Repair": return new Color(0.3f, 2.2f, 0.6f);
            case "Frost": return new Color(1.1f, 1.7f, 2.4f);
            default: return new Color(2.4f, 1.2f, 0.15f);
        }
    }

    /// <summary>Builds the model of a turret. False (nothing added) when the catalog has no art for it.</summary>
    public static bool DressTurret(Transform root, Transform head, string name)
    {
        if (ArtLibrary.Spawn("turret.std.gun", null) is GameObject probe) Object.DestroyImmediate(probe);
        else return false;

        string kind = name.Replace("Turret", "");
        bool laser = kind == "Laser", missile = kind == "Missile";
        Color hdr = TurretGlow(kind);
        Material accent = Accent(kind, hdr);
        var foundation = new GameObject("Base").transform;
        foundation.SetParent(root, false);
        DressBase(foundation, accent, hdr, name);
        var visual = root.gameObject.AddComponent<TurretVisual>();

        Mesh cube = ArtLibrary.Cube(), drum = ArtLibrary.Prism(12, 0.85f);
        ArtLibrary.Part(head, "Swivel", drum, Plate(), new Vector3(0f, -0.3f, 0f), new Vector3(0.8f, 0.16f, 0.8f));
        // Everything above the swivel sits in one child, so Phase 3 can recoil it without touching the pivot.
        var rig = new GameObject("Weapon").transform;
        rig.SetParent(head, false);
        rig.localScale = Vector3.one * TurretSize;
        head = rig;
        visual.weapon = rig;
        visual.parts = new[] { foundation, rig };
        if (laser) ArtEffects.DressLaser(root, visual);
        if (missile)
        {
            DressLauncher(head, accent);
            return true;
        }

        if (kind == "Repair") { RepairFittings(head, accent, hdr); return true; }
        if (kind == "Frost") { FrostFittings(head, hdr); return true; }

        ArtLibrary.Part(head, "Mount", cube, Metal(), new Vector3(0f, -0.08f, -0.12f), new Vector3(0.46f, 0.34f, 0.7f));
        if (laser)
        {
            Gun(head, "turret.las.gun", 2.0f, new Vector3(0f, 0.04f, 0.25f));
            for (int i = 0; i < 3; i++)
                ArtLibrary.Part(head, "Coil", drum, accent, new Vector3(0f, 0.04f, 0.55f + i * 0.2f),
                    new Vector3(0.3f - i * 0.04f, 0.06f, 0.3f - i * 0.04f), new Vector3(90f, 0f, 0f));
            foreach (float x in new[] { -0.33f, 0.33f })
                ArtLibrary.Part(head, "Cell", cube, accent, new Vector3(x, -0.04f, -0.28f), new Vector3(0.08f, 0.16f, 0.44f));
        }
        else if (kind == "Railgun")
        {
            Gun(head, "turret.las.gun", 2.9f, new Vector3(0f, 0.06f, 0.45f));
            foreach (float x in new[] { -0.13f, 0.13f })
                ArtLibrary.Part(head, "Rail", cube, accent, new Vector3(x, 0.08f, 0.85f), new Vector3(0.05f, 0.09f, 1.5f));
        }
        else
        {
            foreach (float x in new[] { -0.27f, 0.27f })
            {
                Gun(head, "turret.std.gun", 1.7f, new Vector3(x, 0.02f, 0.32f));
                ArtLibrary.Part(head, "Cheek", cube, Plate(), new Vector3(x * 1.75f, -0.04f, -0.15f), new Vector3(0.1f, 0.4f, 0.6f));
            }
            ArtLibrary.Part(head, "Sight", cube, accent, new Vector3(0f, 0.16f, -0.2f), new Vector3(0.16f, 0.07f, 0.16f));
        }
        return true;
    }

    // a supply crate with a lit cross towards the camera and a dish on top
    static void RepairFittings(Transform head, Material accent, Color glow)
    {
        var paint = new Color(0.62f, 0.86f, 0.66f);
        ArtLibrary.Tint(Fitting(head, "prop.crate", 0.95f, new Vector3(0f, 0.1f, 0f), Vector3.zero, Vector3.one), "RepairCrate", paint, glow * 0.4f);
        ArtLibrary.Tint(Fitting(head, "prop.dish", 1.0f, new Vector3(0f, 0.85f, 0.1f), new Vector3(0f, 180f, 0f), Vector3.one),
            "RepairDish", paint * 1.2f, glow * 0.4f);
        ArtLibrary.Part(head, "Cross", ArtLibrary.Cube(), accent, new Vector3(0f, 0.12f, -0.52f), new Vector3(0.44f, 0.13f, 0.05f));
        ArtLibrary.Part(head, "Cross", ArtLibrary.Cube(), accent, new Vector3(0f, 0.12f, -0.52f), new Vector3(0.13f, 0.44f, 0.05f));
    }

    // one tall ice crystal in a ring of small ones that lean out
    static void FrostFittings(Transform head, Color glow)
    {
        Material ice = ArtLibrary.Emit(ArtLibrary.Lit("FrostShard", new Color(0.35f, 0.62f, 0.85f)), glow * 0.18f);
        for (int i = 0; i < 6; i++)
        {
            bool tall = i == 5;
            Quaternion turn = Quaternion.Euler(0f, 72f * i, 0f);
            GameObject crystal = Fitting(head, "decor.crystal1", tall ? 1.0f : 0.6f, turn * new Vector3(0f, tall ? 0.45f : 0.05f, tall ? 0f : 0.42f),
                new Vector3(tall ? 0f : 28f, 72f * i, 0f), new Vector3(0.8f, 1.8f, 0.8f));
            foreach (Renderer r in crystal.GetComponentsInChildren<Renderer>()) r.sharedMaterial = ice;
        }
    }

    static void DressBase(Transform root, Material accent, Color hdr, string name)
    {
        Mesh cube = ArtLibrary.Cube(), foot = ArtLibrary.Prism(8, 0.82f), drum = ArtLibrary.Prism(8, 0.7f);
        ArtLibrary.Part(root, "Plinth", foot, Metal(), Vector3.zero, new Vector3(2.1f, 0.2f, 2.1f));
        ArtLibrary.Part(root, "Ring", ArtLibrary.Prism(8, 1f), accent, new Vector3(0f, 0.2f, 0f), new Vector3(1.38f, 0.035f, 1.38f));
        ArtLibrary.Part(root, "Column", drum, Plate(), new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 0.24f, 1.3f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 45f + i * 90f, 0f);
            ArtLibrary.Part(root, "Brace", cube, Plate(), turn * new Vector3(0f, 0.13f, 0.9f), new Vector3(0.26f, 0.22f, 0.5f),
                new Vector3(0f, turn.eulerAngles.y, 0f));
        }
        Color pool = hdr * 0.09f;
        pool.a = 0.7f;
        ArtLibrary.Pool(root, ArtLibrary.Glow("Pool" + name, pool), new Vector3(0f, 0.02f, 0f), 3.4f);
    }

    static void DressLauncher(Transform head, Material accent)
    {
        Mesh cube = ArtLibrary.Cube(), tube = ArtLibrary.Prism(10, 1f);
        ArtLibrary.Part(head, "Mount", cube, Metal(), new Vector3(0f, -0.14f, -0.05f), new Vector3(0.5f, 0.22f, 0.6f));
        foreach (float x in new[] { -0.46f, 0.46f })
        {
            ArtLibrary.Part(head, "Pod", cube, Plate(), new Vector3(x, 0.06f, 0.05f), new Vector3(0.5f, 0.6f, 1.15f));
            ArtLibrary.Part(head, "Stripe", cube, accent, new Vector3(x, 0.385f, -0.2f), new Vector3(0.34f, 0.025f, 0.1f));
            ArtLibrary.Part(head, "Hatch", cube, Metal(), new Vector3(x, 0.37f, 0.18f), new Vector3(0.38f, 0.03f, 0.5f));
            ArtLibrary.Part(head, "Collar", cube, Metal(), new Vector3(x, 0.06f, 0.56f), new Vector3(0.55f, 0.65f, 0.09f));
            foreach (float y in new[] { -0.08f, 0.2f })
            {
                ArtLibrary.Part(head, "Tube", tube, Metal(), new Vector3(x, y, 0.6f), new Vector3(0.24f, 0.14f, 0.24f),
                    new Vector3(90f, 0f, 0f));
                ArtLibrary.Part(head, "Warhead", ArtLibrary.Prism(8, 0.2f), accent, new Vector3(x, y, 0.72f),
                    new Vector3(0.14f, 0.14f, 0.14f), new Vector3(90f, 0f, 0f));
            }
        }
    }

    // The gun models lie along x or z; they are turned so the long side points forward.
    static void Gun(Transform parent, string role, float length, Vector3 localPos)
    {
        var holder = new GameObject("Gun");
        GameObject gun = ArtLibrary.Spawn(role, holder.transform);
        if (gun != null)
        {
            holder.transform.localScale = Vector3.one;
            Bounds b = ArtLibrary.Measure(gun);
            if (b.size.x > b.size.z) gun.transform.rotation = Quaternion.Euler(0f, -90f, 0f) * gun.transform.rotation;
            ArtLibrary.Fit(gun, length, Vector3.zero, 0.5f);
        }
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = localPos;
    }

    // ---------- enemies ----------

    const float RoadTop = 0.1f, LaneHeight = 0.6f;   // enemies walk at the waypoint height

    static void EnemyLook(string name, out float size, out Color glow)
    {
        switch (name)
        {
            case "Fast": size = 2.5f; glow = new Color(1.0f, 0.42f, 0.04f); break;
            case "Tank": size = 2.0f; glow = new Color(0.85f, 0.55f, 0.06f); break;
            case "Armored": size = 2.4f; glow = new Color(0.12f, 0.38f, 1.0f); break;
            case "Boss": size = 2.2f; glow = new Color(1.0f, 0.03f, 0.22f); break;
            default: size = 2.9f; glow = new Color(0.85f, 0.08f, 0.04f); break;
        }
    }

    /// <summary>Hangs the animated robot under the capsule and hides the capsule. False keeps the primitive.</summary>
    public static bool DressEnemy(GameObject root, string name, float scale)
    {
        string role = "enemy." + name.ToLowerInvariant();
        var visual = new GameObject("Visual").transform;
        GameObject model = ArtLibrary.Spawn(role, visual);
        if (model == null)
        {
            Object.DestroyImmediate(visual.gameObject);
            return false;
        }
        EnemyLook(name, out float size, out Color glow);
        float floor = (RoadTop - LaneHeight) / scale;
        bool flies = name == "Fast";
        AnimationClip pose = ArtLibrary.Clip(role, "Walk") ?? ArtLibrary.Clip(role, "Idle");
        if (pose != null) pose.SampleAnimation(model, 0f);
        ArtLibrary.Fit(model, size, new Vector3(0f, flies ? 0.25f : floor, 0f), flies ? 0.5f : 0f);

        if (!model.TryGetComponent(out Animator animator)) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = ArtLibrary.WalkController(role);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullCompletely;

        // the grunt stays white; the other ground robots share its rigs, so each gets its own dark paint and fittings
        float top = ArtLibrary.Measure(model).max.y;
        if (name == "Armored") Armour(model, visual, top, glow);
        if (name == "Tank") TankFittings(model, visual, floor, top, glow);
        if (name == "Boss") BossFittings(model, visual, floor, top, glow);
        visual.SetParent(root.transform, false);
        ArtLibrary.Pool(root.transform, ArtLibrary.Glow("Under" + name, new Color(glow.r, glow.g, glow.b, 0.8f)),
            new Vector3(0f, floor + 0.02f / scale, 0f), 2.3f);

        root.GetComponent<Renderer>().enabled = false;
        var driver = root.AddComponent<EnemyVisual>();
        driver.visual = visual;
        driver.animator = animator;
        driver.deathClip = ArtLibrary.Clip(role, "TurnOff");
        return true;
    }

    /// <summary>
    /// Campaign robots with a special power, on top of the model DressEnemy gave them: a green drone with a dish (Medic),
    /// an orange robot carrying mines (Splitter), a rust-red walker with launcher tubes (Siege walker).
    /// </summary>
    public static void DressSpecial(GameObject root, string enemy)
    {
        Transform visual = root.transform.Find("Visual");
        if (visual == null) return;
        GameObject body = visual.GetChild(0).gameObject;
        Bounds size = ArtLibrary.Measure(body);
        float top = size.max.y;
        if (enemy == RobotSpec.MedicName)
        {
            var paint = new Color(0.55f, 1f, 0.70f);
            var glow = new Color(0.1f, 1.6f, 0.5f);
            ArtLibrary.Tint(body, "Medic", paint, glow);
            ArtLibrary.Tint(Fitting(visual, "prop.dish", 1.1f, new Vector3(0f, top + 0.3f, -0.1f), new Vector3(0f, 180f, 0f), Vector3.one),
                "MedicDish", paint, glow);
        }
        else if (enemy == RobotSpec.SplitterName)
        {
            var paint = new Color(1f, 0.62f, 0.25f);
            var glow = new Color(1.8f, 0.6f, 0.05f);
            ArtLibrary.Tint(body, "Splitter", paint, glow);
            for (int i = 0; i < SplitRules.ChildCount; i++)
                ArtLibrary.Tint(Fitting(visual, "prop.mine", 0.75f, Quaternion.Euler(0f, 60f + 120f * i, 0f) * new Vector3(0f, top + 0.05f, 0.45f),
                    Vector3.zero, Vector3.one), "SplitterMine", paint, glow);
        }
        else
        {
            var paint = new Color(1f, 0.42f, 0.36f);
            var glow = new Color(1.6f, 0.15f, 0.05f);
            ArtLibrary.Tint(visual.gameObject, "Siege", paint, glow);
            Material tube = ArtLibrary.Lit("SiegeTube", new Color(0.20f, 0.10f, 0.10f));
            Material tip = ArtLibrary.Emit(ArtLibrary.Lit("SiegeTip", new Color(0.05f, 0.05f, 0.06f)), glow);
            foreach (float x in new[] { -0.6f, 0.6f })
                foreach (float y in new[] { 0.15f, 0.5f })
                {
                    ArtLibrary.Part(visual, "Tube", ArtLibrary.Prism(10, 1f), tube, new Vector3(x, top + y, -0.6f), new Vector3(0.34f, 1.3f, 0.34f),
                        new Vector3(78f, 0f, 0f));
                    ArtLibrary.Part(visual, "Tip", ArtLibrary.Prism(8, 0.2f), tip, new Vector3(x, top + y + 0.27f, 0.67f), new Vector3(0.24f, 0.24f, 0.24f),
                        new Vector3(78f, 0f, 0f));
                }
        }
    }

    /// <summary>A thin ring on the road that shows how far a Medic heals; radius in the robot's own scale.</summary>
    public static Renderer HealRing(Transform root, float radius, float scale)
    {
        Renderer ring = ArtLibrary.Part(root, "Heal ring", ArtLibrary.Ring(32, 0.96f), ArtLibrary.Glow("HealRing", new Color(0.1f, 1.1f, 0.4f, 0.8f)),
            new Vector3(0f, (RoadTop - LaneHeight + 0.35f) / scale, 0f), new Vector3(radius * 2f, 1f, radius * 2f));
        ring.shadowCastingMode = ShadowCastingMode.Off;
        ring.receiveShadows = false;
        return ring;
    }

    // ---------- enemy fittings: pack parts in muted paint, visual only ----------

    // A pack model hung on an enemy. It is fitted before it is parented, then turned and stretched as one piece.
    static GameObject Fitting(Transform visual, string role, float size, Vector3 pos, Vector3 euler, Vector3 stretch)
    {
        var holder = new GameObject("Fitting");
        GameObject model = ArtLibrary.Spawn(role, holder.transform);
        if (model != null) ArtLibrary.Fit(model, size, Vector3.zero, 0.5f);
        holder.transform.SetParent(visual, false);
        holder.transform.localPosition = pos;
        holder.transform.localEulerAngles = euler;
        holder.transform.localScale = stretch;
        return holder;
    }

    // Steel blue: crate plates over the shoulders and a sensor hub on the shell.
    static void Armour(GameObject body, Transform visual, float top, Color glow)
    {
        var paint = new Color(0.44f, 0.58f, 0.86f);
        ArtLibrary.Tint(body, "Armored", paint, glow * 1.6f);
        foreach (float x in new[] { -0.5f, 0.5f })
            ArtLibrary.Tint(Fitting(visual, "prop.crate", 0.72f, new Vector3(x * 1.1f, top - 0.18f, -0.05f),
                new Vector3(0f, 0f, -x * 70f), new Vector3(0.7f, 0.24f, 1.1f)), "ArmorPlate", paint * 1.3f, glow);
        ArtLibrary.Tint(Fitting(visual, "prop.mine", 0.8f, new Vector3(0f, top - 0.08f, -0.05f), Vector3.zero, new Vector3(1f, 0.55f, 1f)),
            "ArmorHub", paint * 1.3f, glow * 2.5f);
    }

    // Olive drab: one long gun on a round mount, fuel drums across the back and stowage boxes on the flanks.
    static void TankFittings(GameObject body, Transform visual, float floor, float top, Color glow)
    {
        var paint = new Color(0.66f, 0.66f, 0.38f);
        ArtLibrary.Tint(body, "Tank", paint, glow * 0.8f);
        ArtLibrary.Tint(Fitting(visual, "prop.mine", 1.15f, new Vector3(0f, top + 0.05f, -0.15f), Vector3.zero,
            new Vector3(1f, 0.6f, 1f)), "TankMount", paint * 1.3f, glow);
        var gun = new GameObject("Cannon").transform;
        gun.SetParent(visual, false);
        Gun(gun, "turret.las.gun", 2.3f, new Vector3(0f, top + 0.3f, 0.4f));
        gun.localScale = Vector3.one;
        ArtLibrary.Tint(gun.gameObject, "TankGun", paint * 1.2f, glow);
        foreach (float x in new[] { -0.4f, 0.4f })
            ArtLibrary.Tint(Fitting(visual, "prop.barrel", 0.72f, new Vector3(x, top - 0.02f, -0.9f),
                new Vector3(0f, 0f, 90f), Vector3.one), "TankDrum", paint * 1.2f, glow);
        foreach (float x in new[] { -0.9f, 0.9f })
            ArtLibrary.Tint(Fitting(visual, "prop.cratelarge", 1.25f, new Vector3(x, floor + 0.5f, -0.1f),
                new Vector3(0f, 90f, 0f), new Vector3(1f, 0.8f, 0.8f)), "TankStowage", paint, glow);
    }

    // Dark crimson: side guns, a dish at the back and a crown of red crystal around a mine core.
    static void BossFittings(GameObject body, Transform visual, float floor, float top, Color glow)
    {
        var paint = new Color(0.78f, 0.36f, 0.38f);
        ArtLibrary.Tint(body, "Boss", paint, glow * 1.5f);
        ArtLibrary.Tint(Fitting(visual, "prop.mine", 1.3f, new Vector3(0f, top + 0.08f, 0f), Vector3.zero,
            new Vector3(1f, 0.7f, 1f)), "BossCore", paint * 1.4f, glow * 3f);
        Material shard = ArtLibrary.Emit(ArtLibrary.Lit("BossShard", new Color(0.30f, 0.05f, 0.07f)), glow * 0.04f);
        for (int i = 0; i < 6; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 30f + i * 60f, 0f);
            GameObject crystal = Fitting(visual, "decor.crystal1", 0.55f, turn * new Vector3(0f, top, 0.86f),
                new Vector3(68f, 30f + i * 60f, 0f), new Vector3(0.7f, 2.2f, 0.7f));
            foreach (Renderer r in crystal.GetComponentsInChildren<Renderer>()) r.sharedMaterial = shard;
        }
        ArtLibrary.Tint(Fitting(visual, "prop.dish", 0.9f, new Vector3(0f, top + 0.35f, -0.75f), new Vector3(0f, 180f, 0f),
            Vector3.one), "BossDish", paint * 1.6f, glow);
        foreach (float x in new[] { -0.82f, 0.82f })
        {
            var gun = new GameObject("Cannon").transform;
            gun.SetParent(visual, false);
            Gun(gun, "turret.std.gun", 1.5f, new Vector3(x, floor + 1.45f, 0.3f));
            ArtLibrary.Tint(gun.gameObject, "BossGun", paint * 1.6f, glow);
        }
    }
}
