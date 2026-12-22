using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the 64-bit Windows release player (Mono backend, not a development build).
/// Run: Unity -batchmode -quit -buildTarget Win64 -executeMethod WindowsBuilder.Build
/// TD_BUILD_DIR overrides the output folder (default build/Windows). The folder is only deleted when it is empty
/// or an earlier build of this player (same safety check as WebGLBuilder).
/// </summary>
public static class WindowsBuilder
{
    const string IconSource = "docs/media/closeups-v2/turrets.png";
    const string IconAsset = "Assets/Generated/Icons/amazefront-icon.png";

    public static void Build()
    {
        string exe = WebGLBuilder.ProductName + ".exe";
        string dir = Environment.GetEnvironmentVariable("TD_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "build/Windows";
        string refusal = WebGLBuilder.RefuseDelete(dir, exe, WebGLBuilder.ProductName + "_Data");
        if (refusal != null)
        {
            Debug.LogError("WINDOWS BUILD FAILED: " + refusal);
            EditorApplication.Exit(1);
            return;
        }
        if (!File.Exists(IconSource))
        {
            Debug.LogError("WINDOWS BUILD FAILED: missing icon source " + IconSource);
            EditorApplication.Exit(1);
            return;
        }

        SceneBuilder.Build();
        WebGLBuilder.Identity();
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;   // Alt+Enter switches to fullscreen
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        EditorUserBuildSettings.development = false;
        SetIcon();

        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(dir, exe),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("WINDOWS BUILD FAILED: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("WINDOWS BUILD OK: bytes=" + report.summary.totalSize + " dir=" + dir);
    }

    // The icon is a square crop of an existing close-up, saved as a project asset so the player settings can use it.
    static void SetIcon()
    {
        var source = new Texture2D(2, 2);
        source.LoadImage(File.ReadAllBytes(IconSource));
        int side = Math.Min(source.width, source.height);
        int x = Math.Min(source.width - side, Math.Max(0, source.width / 2 - 20 - side / 2));
        // plain CPU resampling (4x4 samples per pixel): the batch build runs without a graphics device
        const int Size = 256, Samples = 4;
        var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        int top = (source.height - side) / 2;
        for (int py = 0; py < Size; py++)
            for (int px = 0; px < Size; px++)
            {
                Color sum = Color.black;
                for (int sy = 0; sy < Samples; sy++)
                    for (int sx = 0; sx < Samples; sx++)
                        sum += source.GetPixelBilinear(
                            (x + (px + (sx + 0.5f) / Samples) / Size * side) / source.width,
                            (top + (py + (sy + 0.5f) / Samples) / Size * side) / source.height);
                icon.SetPixel(px, py, sum / (Samples * Samples));
            }
        icon.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(IconAsset));
        File.WriteAllBytes(IconAsset, icon.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(source);
        UnityEngine.Object.DestroyImmediate(icon);

        AssetDatabase.ImportAsset(IconAsset);
        var importer = (TextureImporter)AssetImporter.GetAtPath(IconAsset);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAsset);
        int slots = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application).Length;
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(texture, Math.Max(1, slots)).ToArray(),
            IconKind.Application);
    }
}
