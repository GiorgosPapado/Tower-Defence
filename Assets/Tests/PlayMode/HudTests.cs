using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Speed, pause, turret selection and the placement ghost of the generated HUD.</summary>
public class HudTests
{
    [TearDown]
    public void Restore()
    {
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Pause_Resumes_To_The_Chosen_Speed()
    {
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        var speed = Object.FindFirstObjectByType<SpeedControl>();
        var paused = Object.FindFirstObjectByType<Paused>();

        speed.Toggle();
        Assert.AreEqual(SpeedControl.Fast, Time.timeScale);
        paused.Toggle();
        Assert.AreEqual(0f, Time.timeScale);
        paused.Toggle();
        Assert.AreEqual(SpeedControl.Fast, Time.timeScale);

        paused.Toggle();
        speed.Toggle();
        Assert.AreEqual(0f, Time.timeScale, "Changing speed must not unpause");
        paused.Toggle();
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator A_Scene_Load_Returns_To_Normal_Speed()
    {
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        Object.FindFirstObjectByType<SpeedControl>().Toggle();
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        Assert.AreEqual(1f, SpeedControl.Speed);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Cards_Select_And_Cancel_A_Turret()
    {
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        var bar = Object.FindFirstObjectByType<BuildBar>();
        for (int i = 0; i < 3; i++)
        {
            bar.Select(i);
            Assert.AreSame(bar.Blueprint(i), BuildManager.instance.Selected);
        }
        bar.Cancel();
        Assert.IsFalse(BuildManager.instance.CanBuild);
    }

    [UnityTest]
    public IEnumerator The_Ghost_Is_Only_A_Picture()
    {
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        var inspector = Object.FindFirstObjectByType<BoardInspector>();
        inspector.bar.Select(0);
        inspector.Preview(Object.FindFirstObjectByType<Node>());
        Assert.IsNotNull(inspector.Ghost);
        Assert.IsEmpty(inspector.Ghost.GetComponentsInChildren<Collider>(true));
        Assert.IsEmpty(inspector.Ghost.GetComponentsInChildren<MonoBehaviour>(true));
        Assert.IsEmpty(Object.FindObjectsByType<Turret>(FindObjectsSortMode.None));
    }

    [Test]
    public void A_Throwing_Listener_Does_Not_Silence_The_Ones_After_It()
    {
        int heard = 0;
        System.Action<int> broken = _ => throw new System.InvalidOperationException("broken effect");
        System.Action<int> next = money => heard = money;
        GameEvents.MoneyChanged += broken;
        GameEvents.MoneyChanged += next;
        try
        {
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken effect");
            GameEvents.RaiseMoneyChanged(7);
            Assert.AreEqual(7, heard);
        }
        finally
        {
            GameEvents.MoneyChanged -= broken;
            GameEvents.MoneyChanged -= next;
        }
    }

    [Test]
    public void A_Throwing_Listener_Does_Not_Reach_Gameplay()
    {
        System.Action<int> broken = _ => throw new System.InvalidOperationException("broken effect");
        GameEvents.MoneyChanged += broken;
        try
        {
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken effect");
            Assert.DoesNotThrow(() => GameEvents.RaiseMoneyChanged(1));
        }
        finally { GameEvents.MoneyChanged -= broken; }
    }
}
