using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the Title scene from the Main scene that has just been saved: the dressed map stays as the backdrop, the
/// gameplay objects and scripts go, a few turrets are placed for show, and the menu is added.
/// </summary>
public static class TitleBuilder
{
    public const string ScenePath = "Assets/Scenes/Title.unity";
    const string AssetRegister = "docs/third-party-assets.md";
    static readonly string[] Turrets = { "StandardTurret", "MissileTurret", "LaserTurret" };
    static readonly string[] Keep = { "Map", "Nodes", "Main Camera", "Directional Light", "Post Processing" };
    static readonly string[] Drop = { "GameMaster", "WayPoints", "SpawnPoint", "Canvas", "EventSystem", "BoardInspector",
        "Presentation", "Audio" };

    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (Drop.Contains(root.name)) Object.DestroyImmediate(root);
            else if (!Keep.Contains(root.name)) Debug.Log("TITLE: kept '" + root.name + "'");
        }
        Object.DestroyImmediate(Camera.main.GetComponent<CameraController>());
        Dress();
        AudioForge.Place();
        UiBuilder.Title(Credits());
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    // Pads lose their Node script (no building here); some get a turret that is only a model.
    static void Dress()
    {
        Node[] nodes = Object.FindObjectsByType<Node>()
            .OrderBy(n => n.transform.position.x).ThenBy(n => n.transform.position.z).ToArray();
        for (int i = 2; i < nodes.Length; i += 4)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/" + Turrets[i / 4 % 3] + ".prefab");
            GameObject turret = Object.Instantiate(asset, nodes[i].GetBuildPosition(), Quaternion.identity);
            turret.GetComponent<Turret>().partToRotate.rotation = Quaternion.Euler(0f, 130f + i * 23f, 0f);
            foreach (MonoBehaviour script in turret.GetComponentsInChildren<MonoBehaviour>())
                Object.DestroyImmediate(script);
        }
        foreach (Node node in nodes)
        {
            foreach (NodeHighlight highlight in node.GetComponents<NodeHighlight>()) Object.DestroyImmediate(highlight);
            Object.DestroyImmediate(node);
        }
    }

    /// <summary>One line per third-party pack: the "## " headings of the asset register.</summary>
    public static List<string> Packs()
    {
        return File.ReadAllLines(AssetRegister).Where(l => l.StartsWith("## ")).Select(l => l.Substring(3).Trim()).ToList();
    }

    static string Credits()
    {
        return "3D models (CC0 1.0)\n" + string.Join("\n", Packs()) + "\n\n"
            + "Text\nLiberation Sans (SIL Open Font License), with Unity TextMesh Pro\n\n"
            + "Sound\nEffects and ambient loop synthesised for this game\n\n"
            + "Made with Unity";
    }
}
