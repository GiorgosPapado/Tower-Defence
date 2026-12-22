using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>The build list and the credits of the generated title scene.</summary>
public class TitleSceneTests
{
    [Test]
    public void Title_Comes_First_Then_Main_And_The_Campaign_Maps()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled)
            .Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();
        CollectionAssert.AreEqual(new[] { "Title", "Main", "Map1", "Map2" }, scenes);
    }

    [Test]
    public void Credits_List_Every_Pack_Of_The_Asset_Register()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        string shown = string.Join("\n", Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(t => t.text));
        string[] packs = File.ReadAllLines("docs/third-party-assets.md").Where(l => l.StartsWith("## "))
            .Select(l => l.Substring(3).Trim()).ToArray();
        Assert.IsNotEmpty(packs);
        foreach (string pack in packs) StringAssert.Contains(pack, shown);
    }
}
