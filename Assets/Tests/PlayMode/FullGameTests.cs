using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FullGameTests
{
    [TearDown]
    public void ResetTime()
    {
        SimClock.ForceRestore();
        Difficulty.Reset();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Without_Turrets_The_Game_Is_Lost()
    {
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;

        SimClock.Begin();   // fixed 1/30 s frames x4: deterministic and fast
        float elapsed = 0f;
        while (!GameManager.gameEnded && elapsed < 600f)
        {
            elapsed += Time.deltaTime;   // simulated seconds
            yield return null;
        }
        SimClock.End();

        Assert.IsTrue(GameManager.gameEnded, "Game never ended with no defence");
        Assert.LessOrEqual(PlayerStats.Lives, 0, "With no turrets the player must lose");
    }

    // After the armor rebalance the game is hard: a sensible laser-based policy must still be able to win it
    // (at least one of several seeds), so the default game stays winnable. Uses the deterministic episode runner.
    [UnityTest]
    public IEnumerator Laser_Heuristic_Can_Win_The_Default_Game()
    {
        int wins = 0;
        for (int seed = 1; seed <= 6; seed++)
        {
            EpisodeResult r = null;
            yield return EpisodeRunner.Run(HeuristicPolicy.Variant("std+laser"), seed,
                new EpisodeConfig { HealthMultiplier = 1f, RelativeJitter = 0.05f }, x => r = x);
            Assert.IsNotNull(r, "Episode did not complete");
            Assert.IsFalse(r.hitCap, "Episode hit the simulation cap");
            Assert.Greater(r.turretsByType[0] + r.turretsByType[1] + r.turretsByType[2], 0, "No turret was built");
            Debug.Log("RESULT seed=" + seed + " win=" + r.win + " lives=" + r.livesLeft + " waves=" + r.wavesReached);
            if (r.win) wins++;
        }
        Assert.GreaterOrEqual(wins, 1, "A competent policy should win the default game on some seed; it is mis-balanced or broken");
    }
}
