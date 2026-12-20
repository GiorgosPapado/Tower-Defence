using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Runs a real wave with the presentation flag forced on, so the effects code is exercised in batch mode (any logged
/// exception fails the test), and checks that with the flag off it stays switched off.
/// </summary>
public class PresentationTests
{
    [TearDown]
    public void Restore()
    {
        Presentation.ForceOn = false;
        SimClock.ForceRestore();
        Difficulty.Reset();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Effects_Are_Off_In_Batch_Mode()
    {
        if (!Application.isBatchMode) Assert.Ignore("Only meaningful in batch mode");
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        Assert.IsFalse(Presentation.Active);
        Assert.IsNull(VfxDirector.Instance);
    }

    [UnityTest]
    public IEnumerator Effects_Follow_A_Wave_Without_Moving_The_Fire_Point()
    {
        Presentation.ForceOn = true;
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        yield return null;
        VfxDirector vfx = VfxDirector.Instance;
        Assert.IsNotNull(vfx, "No VfxDirector in the scene");

        BuildAroundStart();
        Turret turret = Object.FindFirstObjectByType<Turret>();
        Vector3 offset = turret.firePoint.position - turret.transform.position;
        yield return null;
        Assert.That(Vector3.Distance(offset, turret.firePoint.position - turret.transform.position), Is.LessThan(0.001f),
            "The build scale-in moved the fire point");

        Object.FindFirstObjectByType<WaveSpawner>().SkipCountdown();
        SimClock.Begin();
        float elapsed = 0f;
        while ((vfx.Kills == 0 || vfx.Leaks == 0) && elapsed < 120f && !GameManager.gameEnded)
        {
            // once something has died, clear the guns so the rest reach the exit
            if (vfx.Kills > 0)
                foreach (Turret t in Object.FindObjectsByType<Turret>(FindObjectsSortMode.None)) Object.Destroy(t.gameObject);
            elapsed += Time.deltaTime;
            yield return null;
        }
        SimClock.End();

        Assert.Greater(vfx.Builds, 0, "TurretBuilt was not handled");
        Assert.Greater(vfx.Shots, 0, "ShotFired was not handled");
        Assert.Greater(vfx.Kills, 0, "EnemyKilled was not handled");
        Assert.Greater(vfx.Leaks, 0, "EnemyLeaked was not handled");
    }

    // One of each turret type on the pads nearest the first stretch of road.
    private static void BuildAroundStart()
    {
        Shop shop = Object.FindFirstObjectByType<Shop>();
        Vector3 start = WayPoints.points[0].position;
        Node[] nodes = Object.FindObjectsByType<Node>(FindObjectsSortMode.None);
        System.Array.Sort(nodes, (a, b) => (a.transform.position - start).sqrMagnitude
            .CompareTo((b.transform.position - start).sqrMagnitude));
        PlayerStats.Money = 2000;
        TurretBlueprint[] types = { shop.standardTurret, shop.missileLauncher, shop.LaserLauncher };
        for (int i = 0; i < types.Length; i++)
        {
            BuildManager.instance.SelectTurretToBuild(types[i]);
            BuildManager.instance.BuildTurretOn(nodes[i]);
        }
    }
}
