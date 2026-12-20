using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Title screen to game and back, silent audio in batch mode, sound preferences and camera limits.</summary>
public class TitleFlowTests
{
    private bool muted;
    private float volume;

    [SetUp]
    public void Remember()
    {
        muted = SoundSettings.Muted;
        volume = SoundSettings.Volume;
    }

    [TearDown]
    public void Restore()
    {
        SoundSettings.Muted = muted;
        SoundSettings.Volume = volume;
        LaunchOptions.WatchAi = false;
        Presentation.ForceOn = false;
        Time.timeScale = 1f;
    }

    private static IEnumerator Load(string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
    }

    private static IEnumerator Arrive(string scene)
    {
        yield return null;
        yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator Watch_Turns_The_Ai_On_And_Play_Does_Not()
    {
        yield return Load(SceneFlow.TitleScene);
        Object.FindFirstObjectByType<SceneFlow>().WatchAi();
        yield return Arrive(SceneFlow.GameScene);
        Assert.IsTrue(Object.FindFirstObjectByType<BuilderController>().Enabled);

        Object.FindFirstObjectByType<SceneFlow>().ToMenu();
        yield return Arrive(SceneFlow.TitleScene);
        Object.FindFirstObjectByType<SceneFlow>().Play();
        yield return Arrive(SceneFlow.GameScene);
        Assert.IsFalse(Object.FindFirstObjectByType<BuilderController>().Enabled);
    }

    [UnityTest]
    public IEnumerator Menu_From_Pause_Restores_Time()
    {
        yield return Load(SceneFlow.GameScene);
        Object.FindFirstObjectByType<Paused>().Toggle();
        Object.FindFirstObjectByType<SceneFlow>().ToMenu();
        yield return Arrive(SceneFlow.TitleScene);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator The_Title_Scene_Holds_No_Gameplay()
    {
        yield return Load(SceneFlow.TitleScene);
        Assert.IsEmpty(Object.FindObjectsByType<Node>(FindObjectsSortMode.None));
        Assert.IsEmpty(Object.FindObjectsByType<Turret>(FindObjectsSortMode.None));
        Assert.IsNull(Object.FindFirstObjectByType<WaveSpawner>());
    }

    [UnityTest]
    public IEnumerator Audio_Is_Off_In_Batch_Mode()
    {
        if (!Application.isBatchMode) Assert.Ignore("Only meaningful in batch mode");
        yield return Load(SceneFlow.GameScene);
        Assert.IsNull(Object.FindFirstObjectByType<AudioManager>(), "The audio object must be inactive");
        Assert.IsEmpty(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None));
    }

    [UnityTest]
    public IEnumerator Audio_Rate_Limits_A_Repeated_Clip()
    {
        Presentation.ForceOn = true;
        yield return Load(SceneFlow.GameScene);
        var audio = Object.FindFirstObjectByType<AudioManager>();
        Assert.IsNotNull(audio);
        int before = audio.Played;
        audio.Play(audio.shot, 0.2f, 10f);
        audio.Play(audio.shot, 0.2f, 10f);
        Assert.AreEqual(before + 1, audio.Played);
    }

    [Test]
    public void Mute_And_Volume_Are_Kept_And_Applied()
    {
        SoundSettings.Volume = 0.5f;
        SoundSettings.Muted = true;
        Assert.AreEqual(0f, AudioListener.volume);
        SoundSettings.Muted = false;
        Assert.AreEqual(0.5f, AudioListener.volume);
    }

    [Test]
    public void The_Camera_Stays_Over_The_Map()
    {
        var limits = new Vector2(0f, 36f);
        Assert.AreEqual(20f, CameraController.ClampAxis(99f, 18f, limits, 0f), 0.001f);
        Assert.AreEqual(38f, CameraController.ClampAxis(99f, 18f, limits, 1f), 0.001f);
        Assert.AreEqual(-2f, CameraController.ClampAxis(-99f, 18f, limits, 1f), 0.001f);
        Assert.AreEqual(1f, CameraController.FitFactor(21f / 9f), 0.001f);
        Assert.AreEqual(4f / 3f, CameraController.FitFactor(4f / 3f), 0.001f);
    }
}
