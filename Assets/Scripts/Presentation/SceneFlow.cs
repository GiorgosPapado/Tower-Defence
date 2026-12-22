using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>What the title screen asked the game scene to do.</summary>
public static class LaunchOptions
{
    public static bool WatchAi;
}

/// <summary>
/// Moves between the title screen and the game. In the game scene it also switches the builder AI on when the
/// player chose to watch it, through the same property as the HUD button.
/// </summary>
public class SceneFlow : MonoBehaviour
{
    public const string TitleScene = "Title";
    public const string GameScene = "Main";

    /// <summary>Set in the game scene only.</summary>
    public BuilderController ai;

    private void Start()
    {
        if (ai != null && LaunchOptions.WatchAi) ai.Enabled = true;
    }

    public void Play() { Load(GameScene, false); }

    public void WatchAi() { Load(GameScene, true); }

    /// <summary>A campaign map by scene name ("Map1").</summary>
    public void PlayMap(string scene) { Load(scene, false); }

    /// <summary>Desktop players only; a browser tab cannot be closed by the page, so the button is hidden there.</summary>
    public void Quit() { Application.Quit(); }

    public void ToMenu() { Load(TitleScene, false); }

    private static void Load(string scene, bool watch)
    {
        LaunchOptions.WatchAi = watch;
        Time.timeScale = 1f;   // the pause and end cards freeze time
        SceneManager.LoadScene(scene);
    }
}
