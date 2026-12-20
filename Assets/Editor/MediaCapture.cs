using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renders four seeded views of the saved Main scene, dressed with turrets, enemies and effects, to PNG files.
/// Nothing is saved back to the scene. Needs a graphics device (no -nographics).
/// Run: Unity -batchmode -quit -executeMethod MediaCapture.Capture, with TD_SHOT_DIR=folder
/// </summary>
public static class MediaCapture
{
    const int Width = 1920, Height = 1080;
    const string Prefabs = "Assets/Generated/Prefabs/";
    static readonly string[] Turrets = { "StandardTurret", "MissileTurret", "LaserTurret" };

    class Shot
    {
        public string name;
        public int seed, turrets, enemies;
        public float along;       // how far down the path the front of the group is, 0..1
        public bool boss, hud, build;
        public string panel;       // a modal to open
        public string lead;        // the enemy type at the front
        public bool title;         // the title scene, as saved
        public Vector3 camera;    // offset from the leading enemy; zero keeps the game camera
        public float pitch, fov;
    }

    static readonly Shot[] Shots =
    {
        new Shot { name = "01-overview", seed = 11, turrets = 9, enemies = 12, along = 0.42f, hud = true },
        new Shot { name = "02-battle", seed = 23, turrets = 14, enemies = 16, along = 0.62f, boss = true, hud = true },
        new Shot { name = "03-turrets", seed = 37, turrets = 14, enemies = 14, along = 0.3f,
            camera = new Vector3(-4f, 13f, -11f), pitch = 49f, fov = 42f },
        new Shot { name = "04-boss", seed = 41, turrets = 14, enemies = 10, along = 0.83f, boss = true,
            camera = new Vector3(3f, 11f, -10f), pitch = 45f, fov = 42f },
    };

    static int width = Width, height = Height;
    static readonly Vector2Int[] UiSizes = { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) };

    // Earlier captures under docs/media are kept, so new ones go to their own folder unless TD_SHOT_DIR says otherwise.
    static string OutputDir()
    {
        string dir = Environment.GetEnvironmentVariable("TD_SHOT_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "docs/media/phase6";
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>The HUD at three window sizes (16:9 twice and 21:9) plus the pause and end cards.</summary>
    public static void CaptureUi()
    {
        string dir = OutputDir();
        foreach (Vector2Int size in UiSizes)
        {
            width = size.x;
            height = size.y;
            Render(new Shot { name = "hud", seed = 23, turrets = 14, enemies = 16, along = 0.62f, boss = true, hud = true },
                dir + "/hud-" + width + "x" + height + ".png");
        }
        width = Width;
        height = Height;
        Render(new Shot { name = "build", seed = 11, turrets = 6, enemies = 8, along = 0.35f, hud = true, build = true },
            dir + "/build-preview.png");
        foreach (string panel in new[] { "PausePanel", "WinPanel", "AboutPanel" })
            Render(new Shot { name = panel, seed = 11, turrets = 9, enemies = 8, along = 0.4f, hud = true, panel = panel },
                dir + "/" + panel.ToLowerInvariant() + ".png");
    }

    /// <summary>The title screen and its credits.</summary>
    public static void CaptureTitle()
    {
        string dir = OutputDir();
        Render(new Shot { name = "title", title = true, hud = true }, dir + "/title.png");
        Render(new Shot { name = "credits", title = true, hud = true, panel = "CreditsPanel" }, dir + "/credits.png");
        Render(new Shot { name = "howto", title = true, hud = true, panel = "HowToPanel" }, dir + "/howto.png");
    }

    /// <summary>Close views without the HUD, at the nearest zoom a player can reach (CameraController), into
    /// docs/media/closeups or TD_SHOT_DIR.</summary>
    public static void CaptureCloseups()
    {
        string dir = Environment.GetEnvironmentVariable("TD_SHOT_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "docs/media/closeups";
        Directory.CreateDirectory(dir);
        var shots = new[]
        {
            Close("turrets", null, 37, 0.3f, 11f),
            Close("grunt", "Grunt", 12, 0.45f, 8f),
            Close("fast", "Fast", 17, 0.55f, 8f),
            Close("tank", "Tank", 29, 0.7f, 10f),
            Close("armored", "Armored", 31, 0.2f, 8f),
            Close("boss", "Boss", 41, 0.83f, 13f),
        };
        foreach (Shot shot in shots) Render(shot, dir + "/" + shot.name + ".png");
    }

    static Shot Close(string name, string lead, int seed, float along, float distance)
    {
        const float pitch = 48f;
        float rad = pitch * Mathf.Deg2Rad;
        return new Shot { name = name, lead = lead, seed = seed, turrets = 14, enemies = 10, along = along, pitch = pitch,
            fov = 45f, camera = new Vector3(0f, Mathf.Sin(rad), -Mathf.Cos(rad)) * distance };
    }

    // Shows the placement preview, an info panel and a toast, which normally need a pointer.
    static void ShowBuildState()
    {
        var inspector = UnityEngine.Object.FindFirstObjectByType<BoardInspector>();
        Node[] nodes = UnityEngine.Object.FindObjectsByType<Node>(FindObjectsSortMode.None)
            .OrderBy(n => (n.transform.position - new Vector3(12f, 0f, 8f)).sqrMagnitude).ToArray();
        Turret built = UnityEngine.Object.FindFirstObjectByType<Turret>();
        inspector.Inspect(built);
        Shop shop = UnityEngine.Object.FindFirstObjectByType<Shop>();
        TurretBlueprint bp = shop.LaserLauncher;
        var ghost = (GameObject)UnityEngine.Object.Instantiate(bp.prefab, nodes[0].GetBuildPosition(), Quaternion.identity);
        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
            if (r is MeshRenderer && r.name != "Glow") r.sharedMaterial = inspector.ghostAllowed;
        LineRenderer ring = inspector.ring;
        ring.enabled = true;
        ring.positionCount = 72;
        ring.startColor = ring.endColor = Theme.Teal;
        float range = bp.prefab.GetComponent<Turret>().range;
        for (int i = 0; i < 72; i++)
            ring.SetPosition(i, nodes[0].transform.position
                + new Vector3(Mathf.Cos(i * Mathf.PI / 36f) * range, 0.35f, Mathf.Sin(i * Mathf.PI / 36f) * range));
        var toasts = UnityEngine.Object.FindFirstObjectByType<Toasts>();
        toasts.Show("Not enough money: this turret costs $250.", Theme.Danger);
    }

    // The UI is drawn alone on black and on white to recover its alpha, then laid over the scene picture. Drawing it
    // through the game camera would tonemap and vignette it, which the overlay canvas in the game does not get.
    static void Overlay(Camera cam, Texture2D scene)
    {
        cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
        cam.cullingMask = 1 << LayerMask.NameToLayer("UI");
        cam.clearFlags = CameraClearFlags.SolidColor;
        RenderSettings.fog = false;
        cam.backgroundColor = Color.black;
        Color[] black = Read(cam).GetPixels();
        cam.backgroundColor = Color.white;
        Color[] white = Read(cam).GetPixels();
        Color[] pixels = scene.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color b = black[i].linear, w = white[i].linear, s = pixels[i].linear;
            float through = Mathf.Clamp01(w.g - b.g);
            pixels[i] = new Color(b.r + s.r * through, b.g + s.g * through, b.b + s.b * through).gamma;
        }
        scene.SetPixels(pixels);
        scene.Apply();
    }

    static Texture2D Read(Camera cam)
    {
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        var request = new RenderPipeline.StandardRequest { destination = rt };
        // The first frame can draw with shaders that are still compiling, so warm up before reading back.
        for (int frame = 0; frame < 3; frame++)
        {
            if (RenderPipeline.SupportsRenderRequest(cam, request))
                RenderPipeline.SubmitRenderRequest(cam, request);
            else
                cam.Render();
        }
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        return tex;
    }

    public static void Capture()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogError("CAPTURE FAILED: no graphics device (run without -nographics)");
            EditorApplication.Exit(1);
            return;
        }
        string dir = OutputDir();
        foreach (Shot shot in Shots) Render(shot, dir + "/" + shot.name + ".png");
    }

    static void Render(Shot shot, string path)
    {
        EditorSceneManager.OpenScene(shot.title ? TitleBuilder.ScenePath : "Assets/Scenes/Main.unity");
        UnityEngine.Random.InitState(shot.seed);
        Camera cam = Camera.main;
        if (shot.camera != Vector3.zero)
        {
            cam.transform.rotation = Quaternion.Euler(shot.pitch, 0f, 0f);
            cam.fieldOfView = shot.fov;
        }
        Vector3 front = shot.title ? Vector3.zero : Dress(shot, cam);
        if (!shot.title && !shot.hud)   // as in photo mode, a picture without the HUD has no health bars either
            foreach (Canvas bar in UnityEngine.Object.FindObjectsByType<Canvas>())
                if (bar.renderMode == RenderMode.WorldSpace) bar.enabled = false;
        if (shot.camera != Vector3.zero) cam.transform.position = front + shot.camera;

        if (shot.build) ShowBuildState();

        // Overlay canvases are not part of a camera render. The scaler does not run here, so its rule is applied by hand.
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>())
        {
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            var scaler = c.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.enabled = false;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
            c.scaleFactor = Mathf.Sqrt(width / scaler.referenceResolution.x * (height / scaler.referenceResolution.y));
            c.enabled = shot.hud;
            if (shot.panel != null) c.transform.Find(shot.panel).gameObject.SetActive(true);
            if (shot.panel == "WinPanel")
                c.transform.Find("WinPanel/Card/Values").GetComponent<TMPro.TMP_Text>().text = "8 / 8\n7\n14\n$640";
        }

        ShaderUtil.allowAsyncCompilation = false;
        int everything = cam.cullingMask;
        cam.cullingMask = everything & ~(1 << LayerMask.NameToLayer("UI"));
        Texture2D tex = Read(cam);
        string triangles = Triangles(cam);
        if (shot.hud) Overlay(cam, tex);
        cam.targetTexture = null;

        int magenta = tex.GetPixels32().Count(p => p.r > 240 && p.g < 15 && p.b > 240);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("CAPTURE OK: " + path + " magenta pixels=" + magenta + " colorSpace=" + QualitySettings.activeColorSpace
            + " pipeline=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "Built-in")
            + " " + triangles);
    }

    // Triangles of everything inside the camera frustum, with the heaviest meshes named (the budget is 150k).
    static string Triangles(Camera cam)
    {
        Plane[] view = GeometryUtility.CalculateFrustumPlanes(cam);
        var byMesh = new System.Collections.Generic.Dictionary<string, long>();
        long all = 0, visible = 0;
        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>())
        {
            var skinned = r as SkinnedMeshRenderer;
            var filter = r.GetComponent<MeshFilter>();
            Mesh mesh = skinned != null ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
            if (mesh == null || !r.enabled) continue;
            long n = 0;
            int lod = Mathf.Max(0, (int)r.forceMeshLod);
            for (int i = 0; i < mesh.subMeshCount; i++)
                n += (mesh.lodCount > 1 ? mesh.GetLod(i, Mathf.Min(lod, mesh.lodCount - 1)).indexCount : mesh.GetIndexCount(i)) / 3;
            all += n;
            if (!GeometryUtility.TestPlanesAABB(view, r.bounds)) continue;
            visible += n;
            byMesh.TryGetValue(mesh.name, out long sum);
            byMesh[mesh.name] = sum + n;
        }
        return "visible triangles=" + visible + " in scene=" + all + " heaviest="
            + string.Join(", ", byMesh.OrderByDescending(p => p.Value).Take(14).Select(p => p.Key + ":" + p.Value));
    }

    static Vector3 Dress(Shot shot, Camera cam)
    {
        Transform[] path = GameObject.Find("WayPoints").transform.Cast<Transform>().ToArray();
        float total = 0f;
        for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1].position, path[i].position);

        Transform front = null;
        string[] mix = { "Grunt", "Fast", "Grunt", "Armored", "Tank", "Grunt", "Fast" };
        for (int i = 0; i < shot.enemies; i++)
        {
            float d = shot.along * total - i * 2.7f;
            if (d < 0f) break;
            string name = shot.boss && i == 0 ? "Boss" : mix[(i + shot.seed) % mix.Length];
            if (shot.lead != null && i == 0) name = shot.lead;
            GameObject enemy = Place(path, d, name, cam, i);
            if (front == null) front = enemy.transform;
        }

        Node[] nodes = UnityEngine.Object.FindObjectsByType<Node>()
            .OrderBy(n => n.transform.position.x).ThenBy(n => n.transform.position.z)
            .OrderBy(n => Vector3.Distance(n.transform.position, front.position) + UnityEngine.Random.value * 14f).ToArray();
        for (int i = 0; i < Mathf.Min(shot.turrets, nodes.Length); i++)
            Aim(Spawn(Turrets[(i + shot.seed) % 3], nodes[i].GetBuildPosition()), i);
        return front.position;
    }

    static GameObject Place(Transform[] path, float distance, string name, Camera cam, int index)
    {
        int leg = 1;
        while (leg < path.Length - 1 && distance > Vector3.Distance(path[leg - 1].position, path[leg].position))
        {
            distance -= Vector3.Distance(path[leg - 1].position, path[leg].position);
            leg++;
        }
        Vector3 dir = (path[leg].position - path[leg - 1].position).normalized;
        GameObject go = Spawn(name, path[leg - 1].position + dir * distance);
        go.transform.Find("HealthBar").rotation = cam.transform.rotation;
        go.transform.Find("HealthBar/Fill").GetComponent<UnityEngine.UI.Image>().fillAmount = UnityEngine.Random.Range(0.35f, 1f);

        var visual = go.GetComponent<EnemyVisual>();
        if (visual == null) return go;
        visual.visual.rotation = Quaternion.LookRotation(dir);
        AnimationClip[] clips = visual.animator.runtimeAnimatorController.animationClips;
        if (clips.Length > 0) clips[0].SampleAnimation(visual.animator.gameObject, clips[0].length * (index * 0.23f % 1f));
        return go;
    }

    // Points the head at the nearest enemy and shows what that turret is firing.
    static void Aim(GameObject turretGo, int index)
    {
        var turret = turretGo.GetComponent<Turret>();
        Enemies[] enemies = UnityEngine.Object.FindObjectsByType<Enemies>();
        Vector3 from = turretGo.transform.position;
        Transform target = enemies.OrderBy(e => (e.transform.position - from).sqrMagnitude).First().transform;
        Vector3 flat = target.position - from;
        flat.y = 0f;
        turret.partToRotate.rotation = Quaternion.LookRotation(flat);
        if (flat.magnitude > turret.range) return;

        if (turret.useLaser)
        {
            turret.lineRenderer.enabled = true;
            turret.lineRenderer.SetPosition(0, turret.firePoint.position);
            turret.lineRenderer.SetPosition(1, target.position);
            return;
        }
        float t = UnityEngine.Random.Range(0.25f, 0.8f);
        GameObject shot = Spawn(turret.bulletPrefab.name, Vector3.Lerp(turret.firePoint.position, target.position, t));
        shot.transform.rotation = Quaternion.LookRotation(target.position - turret.firePoint.position);
        if (index % 3 != 0) return;
        var spark = Spawn("Impact", target.position).GetComponent<ParticleSystem>();
        spark.useAutoRandomSeed = false;
        spark.randomSeed = (uint)(index + 1);
        spark.Simulate(0.12f);
    }

    static GameObject Spawn(string prefab, Vector3 position)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
        return UnityEngine.Object.Instantiate(asset, position, Quaternion.identity);
    }
}
