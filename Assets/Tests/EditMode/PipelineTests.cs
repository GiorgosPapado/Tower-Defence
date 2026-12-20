using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pins the render setup of the generated project: URP, Linear colour space, URP shaders on every generated
/// material, one post-processing volume, and WebGL data caching off. Says nothing about how the game looks.
/// </summary>
public class PipelineTests
{
    private const string Materials = "Assets/Generated/Materials";

    [Test]
    public void Project_uses_urp_in_linear_colour_space()
    {
        Assert.That(GraphicsSettings.defaultRenderPipeline, Is.Not.Null);
        Assert.That(GraphicsSettings.defaultRenderPipeline.GetType().Name, Is.EqualTo("UniversalRenderPipelineAsset"));
        Assert.That(PlayerSettings.colorSpace, Is.EqualTo(ColorSpace.Linear));
    }

    [Test]
    public void Generated_materials_all_use_urp_shaders()
    {
        Material[] materials = AssetDatabase.FindAssets("t:Material", new[] { Materials })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<Material>)
            .ToArray();

        Assert.That(materials, Is.Not.Empty);
        foreach (Material m in materials)
            Assert.That(m.shader.name, Does.StartWith("Universal Render Pipeline/"), m.name);
    }

    [Test]
    public void Main_scene_has_exactly_one_volume()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");

        int volumes = Object.FindObjectsByType<MonoBehaviour>().Count(b => b.GetType().Name == "Volume");

        Assert.That(volumes, Is.EqualTo(1));
    }

    [Test]
    public void Webgl_data_caching_is_off()
    {
        Assert.That(PlayerSettings.WebGL.dataCaching, Is.False);
    }
}
