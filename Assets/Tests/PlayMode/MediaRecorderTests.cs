using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Not a test: records frames of a real game played by the shipped policy, for the trailer and the README GIF.
/// Explicit, needs a graphics device (batch mode without -nographics). Run with
/// -testFilter MediaRecorderTests.Record_Gameplay_Frames and TD_MEDIA_DIR=folder. Frames are 30 per game second.
/// </summary>
public class MediaRecorderTests
{
    private const int Width = 1280, Height = 720, Fps = 30;

    private Camera view, ui;
    private RenderTexture sceneTarget, uiTarget;
    private Texture2D readback;
    private string dir;
    private int frame;
    private Vector3 focus, homeFocus;
    private float distance, homeDistance, pitch, homePitch, yaw;

    [TearDown]
    public void Restore()
    {
        Presentation.ForceOn = false;
        SimClock.ForceRestore();
        Difficulty.Reset();
        Time.timeScale = 1f;
    }

    [UnityTest, Explicit("Writes video frames"), Category("Media"), Timeout(3600000)]
    public IEnumerator Record_Gameplay_Frames()
    {
        dir = Environment.GetEnvironmentVariable("TD_MEDIA_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "build/media/frames";
        Directory.CreateDirectory(dir);
        Assert.AreNotEqual(GraphicsDeviceType.Null, SystemInfo.graphicsDeviceType, "Run without -nographics");
        Presentation.ForceOn = true;
        sceneTarget = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        uiTarget = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);

        yield return Open("Title");
        yield return Record("title", 3f, true, 0.9f, homePitch, () => homeFocus);

        yield return Open("Main");
        BuilderController builder = UnityEngine.Object.FindFirstObjectByType<BuilderController>();
        WaveSpawner spawner = UnityEngine.Object.FindFirstObjectByType<WaveSpawner>();
        builder.Enabled = true;
        spawner.SkipCountdown();
        yield return Record("opening", 7f, true, 0.85f, homePitch, () => homeFocus);

        yield return FastForward(() => spawner.WaveNumber >= 3 && Enemies().Length >= 5);
        yield return Record("closeup", 9f, false, 0.36f, 46f, Crowd);

        yield return FastForward(() => spawner.WaveNumber >= 5 && Enemies().Length >= 4);
        yield return Record("battle", 8f, true, 0.6f, 52f, Crowd);

        yield return FastForward(() => Boss() != null);
        int walked = 0;
        yield return FastForward(() => walked++ >= 60);
        yield return Record("boss", 10f, false, 0.34f, 44f, () => Boss() != null ? Boss().position : Crowd());

        yield return FastForward(() => GameManager.gameEnded);
        yield return Record("end", 3f, true, 1f, homePitch, () => homeFocus);
        Debug.Log("MEDIA frames=" + frame + " lives=" + PlayerStats.Lives);
    }

    private IEnumerator Open(string scene)
    {
        SimClock.ForceRestore();
        SimClock.Begin(1f / Fps, 1f);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        yield return null;
        view = Camera.main;
        var controller = view.GetComponent<CameraController>();
        if (controller != null) controller.enabled = false;
        view.cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
        Vector3 forward = view.transform.forward;
        homeDistance = distance = -view.transform.position.y / forward.y;
        homeFocus = focus = view.transform.position + forward * homeDistance;
        homePitch = pitch = view.transform.eulerAngles.x;
        yaw = view.transform.eulerAngles.y;

        ui = new GameObject("MediaUiCamera").AddComponent<Camera>();
        ui.enabled = false;
        ui.transform.position = new Vector3(0f, 1000f, 0f);
        ui.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        ui.cullingMask = 1 << LayerMask.NameToLayer("UI");
        ui.clearFlags = CameraClearFlags.SolidColor;
        ui.targetTexture = uiTarget;
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = 1f;
        }
        yield return null;
    }

    private static Enemies[] Enemies()
    {
        return UnityEngine.Object.FindObjectsByType<Enemies>(FindObjectsSortMode.None);
    }

    private static Transform Boss()
    {
        Enemies boss = Enemies().FirstOrDefault(e => e.name.StartsWith("Boss"));
        return boss == null ? null : boss.transform;
    }

    // The enemy with the most others around it.
    private Vector3 Crowd()
    {
        Vector3[] all = Enemies().Select(e => e.transform.position).ToArray();
        if (all.Length == 0) return focus;
        return all.OrderByDescending(p => all.Count(q => (p - q).sqrMagnitude < 50f)).First();
    }

    private static IEnumerator FastForward(Func<bool> until)
    {
        SimClock.ForceRestore();
        SimClock.Begin(1f / Fps, 4f);
        int guard = 0;
        while (!until() && !GameManager.gameEnded && guard++ < 20000) yield return null;
        SimClock.ForceRestore();
        SimClock.Begin(1f / Fps, 1f);
    }

    // Cuts to the wanted pose, then drifts in a little while following the subject.
    private IEnumerator Record(string name, float seconds, bool hud, float zoom, float toPitch, Func<Vector3> subject)
    {
        int count = Mathf.RoundToInt(seconds * Fps);
        focus = subject();
        pitch = toPitch;
        Debug.Log("MEDIA segment " + name + " from frame " + frame + " count " + count + " enemies " + Enemies().Length
            + " boss " + (Boss() != null) + " ended " + GameManager.gameEnded);
        for (int i = 0; i < count; i++)
        {
            yield return null;
            focus = Vector3.Lerp(focus, subject(), 0.04f);
            distance = homeDistance * zoom * Mathf.Lerp(1.08f, 0.94f, i / (float)count);
            view.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            view.transform.position = focus - view.transform.forward * distance;
            if (!hud) HideHealthBars();
            Save(hud);
        }
    }

    // As in photo mode, a picture without the HUD has no health bars either.
    private static void HideHealthBars()
    {
        foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (canvas.renderMode == RenderMode.WorldSpace) canvas.gameObject.SetActive(false);
    }

    private Color32[] Render(Camera camera, RenderTexture target)
    {
        var request = new RenderPipeline.StandardRequest { destination = target };
        RenderPipeline.SubmitRenderRequest(camera, request);
        RenderTexture.active = target;
        readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = null;
        return readback.GetPixels32();
    }

    // The HUD is drawn on black and on white to recover its alpha, as MediaCapture does, so it is not tone mapped.
    private void Save(bool hud)
    {
        Canvas.ForceUpdateCanvases();
        Color32[] pixels = Render(view, sceneTarget);
        if (hud)
        {
            ui.backgroundColor = Color.black;
            Color32[] black = Render(ui, uiTarget);
            ui.backgroundColor = Color.white;
            Color32[] white = Render(ui, uiTarget);
            float[] linear = Enumerable.Range(0, 256).Select(v => Mathf.GammaToLinearSpace(v / 255f)).ToArray();
            for (int i = 0; i < pixels.Length; i++)
            {
                float through = Mathf.Clamp01(linear[white[i].g] - linear[black[i].g]);
                if (through > 0.999f) continue;
                pixels[i] = new Color32(Mix(linear[black[i].r] + linear[pixels[i].r] * through),
                    Mix(linear[black[i].g] + linear[pixels[i].g] * through),
                    Mix(linear[black[i].b] + linear[pixels[i].b] * through), 255);
            }
        }
        readback.SetPixels32(pixels);
        File.WriteAllBytes(Path.Combine(dir, "frame_" + frame.ToString("D5") + ".jpg"), readback.EncodeToJPG(95));
        frame++;
    }

    private static byte Mix(float linear)
    {
        return (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(linear)) * 255f);
    }
}
