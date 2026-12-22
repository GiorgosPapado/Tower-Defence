using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Frame-rate probe of the browser build, created only when the page address contains perf=1. It measures a
/// 60 second window that starts when wave 8 starts (or on F9) and shows the mean and the 1% low on screen.
/// In the portal measurement build (scripting define PORTAL_PERF, built by PortalBuilder.BuildPerf only) it is
/// always installed, logs "PERF" lines to the console (scene ready, one line per second, the summary) and, with
/// fast=1 in the page address, runs the game at 4x until wave 8 starts so the AI reaches it quickly.
/// </summary>
public class PerfProbe : MonoBehaviour
{
    private const float Window = 60f;
    private const int StartWave = 8;

    private readonly List<float> frames = new List<float>(8192);
    private float elapsed;
    private bool measuring;
    private string result = "waiting for wave 8 (F9 starts now)";
#if PORTAL_PERF
    private bool fastForward;
    private float second;
    private int secondFrames;
    private float secondWorst;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
#if PORTAL_PERF
        Debug.Log("PERF scene-ready unity-seconds=" + Time.realtimeSinceStartup.ToString("F2"));
#else
        if (!Wanted(Application.absoluteURL)) return;
#endif
        DontDestroyOnLoad(new GameObject("PerfProbe", typeof(PerfProbe)));
    }

    public static bool Wanted(string url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        int query = url.IndexOf('?');
        return query >= 0 && Array.IndexOf(url.Substring(query + 1).Split('&', '#'), "perf=1") >= 0;
    }

    /// <summary>Mean frame rate and the frame rate of the slowest 1% of frames, from frame times in seconds.</summary>
    public static void Summarise(IList<float> seconds, out float mean, out float low)
    {
        mean = low = 0f;
        if (seconds.Count == 0) return;
        var sorted = new List<float>(seconds);
        sorted.Sort();
        float total = 0f, slow = 0f;
        foreach (float s in sorted) total += s;
        int worst = Mathf.Max(1, sorted.Count / 100);
        for (int i = sorted.Count - worst; i < sorted.Count; i++) slow += sorted[i];
        mean = sorted.Count / total;
        low = worst / slow;
    }

    private void OnEnable() { GameEvents.WaveStarted += OnWave; }

    private void OnDisable() { GameEvents.WaveStarted -= OnWave; }

    private void OnWave(int wave)
    {
        if (wave == StartWave) Begin();
#if PORTAL_PERF
        Debug.Log("PERF wave " + wave + " started");
        if (wave >= StartWave) fastForward = false;
        if (wave == StartWave) Time.timeScale = SpeedControl.Speed;
#endif
    }

#if PORTAL_PERF
    private void Awake()
    {
        fastForward = Application.absoluteURL != null && Application.absoluteURL.Contains("fast=1");
    }
#endif

    private void Begin()
    {
        frames.Clear();
        elapsed = 0f;
        measuring = true;
#if PORTAL_PERF
        second = 0f; secondFrames = 0; secondWorst = 0f;
        Debug.Log("PERF window-start " + Screen.width + "x" + Screen.height);
#endif
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9)) Begin();
#if PORTAL_PERF
        if (fastForward && Time.timeScale > 0f && !GameManager.gameEnded) Time.timeScale = 4f;
#endif
        if (!measuring) return;
        float frame = Time.unscaledDeltaTime;
        frames.Add(frame);
        elapsed += frame;
#if PORTAL_PERF
        second += frame; secondFrames++; secondWorst = Mathf.Max(secondWorst, frame);
        if (second >= 1f)
        {
            Debug.Log("PERF fps=" + (secondFrames / second).ToString("F1") + " worst-frame-ms=" + (secondWorst * 1000f).ToString("F1")
                + " t=" + Mathf.FloorToInt(elapsed));
            second = 0f; secondFrames = 0; secondWorst = 0f;
        }
        if (GameManager.gameEnded && elapsed < Window) elapsed = Window;   // the run ended early: report what was measured
#endif
        result = "measuring " + Mathf.FloorToInt(elapsed) + " / " + Window + " s";
        if (elapsed < Window) return;
        measuring = false;
        Summarise(frames, out float mean, out float low);
        result = "mean " + mean.ToString("F1") + " fps, 1% low " + low.ToString("F1") + " fps, "
            + Screen.width + "x" + Screen.height;
        Debug.Log("PERF " + result);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(8f, Screen.height - 34f, 420f, 26f), "PerfProbe: " + result);
    }
}
