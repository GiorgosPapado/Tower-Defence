using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the portal WebGL player: the Portal page (no click gate, no links) around the current game, with size
/// settings the website build does not use. The player settings it changes are restored afterwards, so a later
/// WebGLBuilder run is unaffected.
/// Run: Unity -batchmode -quit -buildTarget WebGL -executeMethod PortalBuilder.Build       (ships; build/Portal)
///      Unity -batchmode -quit -buildTarget WebGL -executeMethod PortalBuilder.BuildPerf   (measurement only; build/PortalPerf)
/// The perf build adds the scripting define PORTAL_PERF (PerfProbe logs "PERF" lines); it is never to be shipped.
/// TD_BUILD_DIR overrides the output folder.
/// </summary>
public static class PortalBuilder
{
    const string Template = "PROJECT:Portal";
    const string Report = "docs/evaluation/portal-build-size.md";
    const long Budget = 15000000;

    public static void Build() { Run("build/Portal", false); }

    public static void BuildPerf() { Run("build/PortalPerf", true); }

    static void Run(string defaultDir, bool perf)
    {
        string dir = Environment.GetEnvironmentVariable("TD_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = defaultDir;
        string refusal = WebGLBuilder.RefuseDelete(dir);
        if (refusal != null) { Fail(refusal); return; }

        SceneBuilder.Build();
        WebGLBuilder.Identity();

        var named = NamedBuildTarget.WebGL;
        // settings changed below, restored in finally
        var template = PlayerSettings.WebGL.template;
        var compression = PlayerSettings.WebGL.compressionFormat;
        var fallback = PlayerSettings.WebGL.decompressionFallback;
        var caching = PlayerSettings.WebGL.dataCaching;
        var stripping = PlayerSettings.GetManagedStrippingLevel(named);
        var exceptions = PlayerSettings.WebGL.exceptionSupport;
        var codegen = PlayerSettings.GetIl2CppCodeGeneration(named);
        var splash = PlayerSettings.SplashScreen.show;
        var optimisation = UnityEditor.WebGL.UserBuildSettings.codeOptimization;
        BuildReport report;
        try
        {
            PlayerSettings.WebGL.template = Template;
            // Gzip with the JavaScript decompressor works on any static host and on the portals' servers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.SetManagedStrippingLevel(named, ManagedStrippingLevel.High);
            // explicitly thrown exceptions still work (GameEvents catches listener errors); only implicit checks go
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetIl2CppCodeGeneration(named, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SplashScreen.show = false;
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;

            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = dir,
                target = BuildTarget.WebGL,
                extraScriptingDefines = perf ? new[] { "PORTAL_PERF" } : new string[0],
            });
        }
        finally
        {
            PlayerSettings.WebGL.template = template;
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.dataCaching = caching;
            PlayerSettings.SetManagedStrippingLevel(named, stripping);
            PlayerSettings.WebGL.exceptionSupport = exceptions;
            PlayerSettings.SetIl2CppCodeGeneration(named, codegen);
            PlayerSettings.SplashScreen.show = splash;
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = optimisation;
        }

        if (report.summary.result != BuildResult.Succeeded) { Fail(report.summary.result.ToString()); return; }
        if (!perf) WriteSizes(dir);
        else Debug.Log("PORTAL PERF BUILD OK (measurement only, never ship): " + dir);
    }

    static void Fail(string reason)
    {
        Debug.LogError("PORTAL BUILD FAILED: " + reason);
        EditorApplication.Exit(1);
    }

    // The .unityweb files are already gzip streams, so the file sizes are the bytes transferred.
    static void WriteSizes(string dir)
    {
        var files = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories)
            .OrderByDescending(f => f.Length).ToArray();
        long total = files.Sum(f => f.Length);
        string root = Path.GetFullPath(dir);
        var md = new StringBuilder("# Portal build size\n\nGzip build; bytes on disk equal bytes transferred. ");
        md.Append("Written by `PortalBuilder.Build`, Unity " + Application.unityVersion + ".\n\n| File | Bytes |\n|---|---|\n");
        foreach (FileInfo f in files)
            md.Append("| `" + f.FullName.Substring(root.Length + 1).Replace('\\', '/') + "` | " + f.Length + " |\n");
        md.Append("| **Total** | **" + total + "** |\n");
        md.Append("\nBudget " + Budget.ToString("N0") + " bytes: " + (total <= Budget ? "within" : "OVER") + ".\n");
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, md.ToString());
        Debug.Log("PORTAL BUILD OK: total bytes=" + total + " budget=" + Budget);
    }
}
