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
        public bool boss, hud;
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

    public static void Capture()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogError("CAPTURE FAILED: no graphics device (run without -nographics)");
            EditorApplication.Exit(1);
            return;
        }
        string dir = Environment.GetEnvironmentVariable("TD_SHOT_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "docs/media/mock";
        Directory.CreateDirectory(dir);
        foreach (Shot shot in Shots) Render(shot, dir + "/" + shot.name + ".png");
    }

    static void Render(Shot shot, string path)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        UnityEngine.Random.InitState(shot.seed);
        Camera cam = Camera.main;
        if (shot.camera != Vector3.zero)
        {
            cam.transform.rotation = Quaternion.Euler(shot.pitch, 0f, 0f);
            cam.fieldOfView = shot.fov;
        }
        Vector3 front = Dress(shot, cam);
        if (shot.camera != Vector3.zero) cam.transform.position = front + shot.camera;

        // Overlay canvases are not part of a camera render.
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>())
        {
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.enabled = shot.hud;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
        }

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        // The first frame can draw with shaders that are still compiling, so warm up before reading back.
        ShaderUtil.allowAsyncCompilation = false;
        var request = new RenderPipeline.StandardRequest { destination = rt };
        for (int frame = 0; frame < 3; frame++)
        {
            if (RenderPipeline.SupportsRenderRequest(cam, request))
                RenderPipeline.SubmitRenderRequest(cam, request);
            else
                cam.Render();
        }

        RenderTexture.active = rt;
        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;

        int magenta = tex.GetPixels32().Count(p => p.r > 240 && p.g < 15 && p.b > 240);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("CAPTURE OK: " + path + " magenta pixels=" + magenta + " colorSpace=" + QualitySettings.activeColorSpace
            + " pipeline=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "Built-in")
            + " " + Triangles(cam));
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
