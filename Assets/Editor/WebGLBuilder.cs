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
    const string Report = "docs/media/phase6/build-size.md";
    const string Template = "PROJECT:Showcase";

    // Poster and fallback pictures of the page template, taken from the committed captures and recompressed.
    static readonly string[,] Pictures =
    {
        { "docs/media/phase6/01-overview.png", "poster.jpg" },
        { "docs/media/phase6/02-battle.png", "shot-battle.jpg" },
        { "docs/media/phase6/03-turrets.png", "shot-turrets.jpg" },
        { "docs/media/phase6/04-boss.png", "shot-boss.jpg" },
    };

    public static void Build()
    {
        // before anything is deleted or built: a page without its pictures is not a finished build
        for (int i = 0; i < Pictures.GetLength(0); i++)
            if (!File.Exists(Pictures[i, 0]))
            {
                Debug.LogError("WEBGL BUILD FAILED: missing page picture " + Pictures[i, 0]);
                EditorApplication.Exit(1);
                return;
            }
        SceneBuilder.Build();

        // Gzip with the JavaScript decompressor works on GitHub Pages and on any static host.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.template = Template;
        PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL,
            UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SplashScreen.show = false;  // optional from Unity 6; its logo alone is megabytes of data
        // The visitor downloads the build, so size matters more than the last bit of speed.
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;

        string dir = Environment.GetEnvironmentVariable("TD_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = "build/WebGL";
        string refusal = RefuseDelete(dir);
        if (refusal != null)
        {
            Debug.LogError("WEBGL BUILD FAILED: " + refusal);
            EditorApplication.Exit(1);
            return;
        }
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
        if (!WritePictures(dir))
        {
            EditorApplication.Exit(1);
            return;
        }
        WriteSizes(dir);
    }

    static bool WritePictures(string dir)
    {
        bool complete = true;
        for (int i = 0; i < Pictures.GetLength(0); i++)
        {
            var picture = new Texture2D(2, 2);
            if (picture.LoadImage(File.ReadAllBytes(Pictures[i, 0])))
                File.WriteAllBytes(Path.Combine(dir, Pictures[i, 1]), picture.EncodeToJPG(78));
            else
            {
                Debug.LogError("WEBGL BUILD FAILED: unreadable page picture " + Pictures[i, 0]);
                complete = false;
            }
            UnityEngine.Object.DestroyImmediate(picture);
        }
        return complete;
    }

    // The output folder is deleted before building, so only an empty folder or an earlier WebGL build is accepted.
    static string RefuseDelete(string dir)
    {
        char sep = Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(dir).TrimEnd('/', '\\') + sep;
        string project = Path.GetFullPath(".").TrimEnd('/', '\\') + sep;
        if (project.StartsWith(target, StringComparison.OrdinalIgnoreCase))
            return "TD_BUILD_DIR contains the project: " + target;
        if (!Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return null;
        if (File.Exists(Path.Combine(dir, "index.html")) && Directory.Exists(Path.Combine(dir, "Build"))) return null;
        return "TD_BUILD_DIR is not empty and is not an earlier WebGL build (no index.html and Build/): " + target;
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
        // poster.jpg is shown before the click, so a player downloads it; the other pictures are the fallback only
        long played = files.Where(f => !f.Name.EndsWith(".jpg") || f.Name == "poster.jpg").Sum(f => f.Length);
        md.Append("\nDownloaded to play (everything except the fallback pictures): **" + played + "** bytes; budget 15,000,000.\n");

        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, md.ToString());
        Debug.Log("WEBGL BUILD OK: total bytes=" + total);
    }
}
