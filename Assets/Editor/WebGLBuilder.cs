using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the WebGL player and records the size of every output file.
/// Run: Unity -batchmode -quit -buildTarget WebGL -executeMethod WebGLBuilder.Build
/// TD_BUILD_DIR overrides the output folder (default build/WebGL).
/// </summary>
public static class WebGLBuilder
{
    const string Report = "docs/media/build-size.md";

    public static void Build()
    {
        SceneBuilder.Build();

        // Gzip with the JavaScript decompressor works on GitHub Pages and on any static host.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = false;

        string dir = Environment.GetEnvironmentVariable("TD_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "build/WebGL";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = dir,
            target = BuildTarget.WebGL,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("WEBGL BUILD FAILED: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }
        WriteSizes(dir);
    }

    // The .unityweb files are already gzip streams, so the file sizes are the bytes transferred.
    static void WriteSizes(string dir)
    {
        var files = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories)
            .OrderByDescending(f => f.Length).ToArray();
        long total = files.Sum(f => f.Length);
        string root = Path.GetFullPath(dir);

        var md = new StringBuilder("# WebGL build size\n\nGzip build; bytes on disk equal bytes transferred. ");
        md.Append("Written by `WebGLBuilder.Build`, Unity " + Application.unityVersion + ".\n\n| File | Bytes |\n|---|---|\n");
        foreach (FileInfo f in files)
            md.Append("| `" + f.FullName.Substring(root.Length + 1).Replace('\\', '/') + "` | " + f.Length + " |\n");
        md.Append("| **Total** | **" + total + "** |\n");

        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, md.ToString());
        Debug.Log("WEBGL BUILD OK: total bytes=" + total);
    }
}
