using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renders the saved Main scene, dressed with a few turrets, enemies and effects, to a PNG.
/// Nothing is saved back to the scene. Needs a graphics device (no -nographics).
/// Run: Unity -batchmode -quit -executeMethod MediaCapture.Capture, with TD_SHOT=path.png
/// </summary>
public static class MediaCapture
{
    const int Width = 1920, Height = 1080;
    const string Prefabs = "Assets/Generated/Prefabs/";

    public static void Capture()
    {
        string path = Environment.GetEnvironmentVariable("TD_SHOT");
        if (string.IsNullOrEmpty(path)) path = "docs/media/screenshot.png";

        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        Camera cam = Camera.main;
        Dress(cam);

        // Overlay canvases are not part of a camera render.
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>())
        {
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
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

        int magenta = 0;
        foreach (Color32 p in tex.GetPixels32())
            if (p.r > 240 && p.g < 15 && p.b > 240) magenta++;

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("CAPTURE OK: " + path + " magenta pixels=" + magenta + " colorSpace=" + QualitySettings.activeColorSpace
            + " pipeline=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "Built-in"));
    }

    static void Dress(Camera cam)
    {
        Transform nodes = GameObject.Find("Nodes").transform;
        string[] turrets = { "StandardTurret", "MissileTurret", "LaserTurret" };
        for (int i = 0; i < 9; i++)
            Spawn(turrets[i % 3], nodes.GetChild(i * nodes.childCount / 9).GetComponent<Node>().GetBuildPosition());

        Transform path = GameObject.Find("WayPoints").transform;
        string[] enemies = { "Grunt", "Fast", "Tank", "Armored", "Boss" };
        GameObject last = null;
        for (int i = 0; i < enemies.Length; i++)
        {
            last = Spawn(enemies[i], Vector3.Lerp(path.GetChild(0).position, path.GetChild(1).position, 0.15f + i * 0.17f));
            last.transform.Find("HealthBar").rotation = cam.transform.rotation;
        }

        foreach (LineRenderer lr in UnityEngine.Object.FindObjectsByType<LineRenderer>())
        {
            lr.enabled = true;
            lr.SetPosition(0, lr.transform.parent.position + Vector3.up * 0.7f);
            lr.SetPosition(1, last.transform.position);
        }

        foreach (float x in new[] { 0.3f, 0.6f, 0.9f })
        {
            var spark = Spawn("Impact", Vector3.Lerp(path.GetChild(1).position, path.GetChild(2).position, x) + Vector3.up);
            spark.GetComponent<ParticleSystem>().Simulate(0.15f);
        }
        Spawn("Bullet", path.GetChild(2).position + Vector3.up * 1.5f);
        Spawn("Missile", path.GetChild(3).position + Vector3.up * 1.5f);
    }

    static GameObject Spawn(string prefab, Vector3 position)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
        return UnityEngine.Object.Instantiate(asset, position, Quaternion.identity);
    }
}
