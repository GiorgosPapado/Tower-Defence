using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Golden master of the headless simulation: fixed (policy, seed) episodes must equal Golden/sim_fingerprint.json.
/// Pins current behaviour under the installed Unity version and the shipped policy, not correctness.
/// Record on purpose only, by running the explicit test Record_Simulation_Fingerprint
/// (-testFilter SimulationFingerprintTests.Record_Simulation_Fingerprint), then review the diff.
/// </summary>
public class SimulationFingerprintTests
{
    private const float Cap = 600f;
    private const float Jitter = 0.05f;

    private sealed class Case
    {
        public string id;
        public Func<IBuilderPolicy> policy;
        public int seed;
        public float jitter;
        public TurretTypes allowed = TurretTypes.All;
    }

    [Serializable]
    private class Entry
    {
        public string id;
        public int seed;
        public int allowed;
        public float relativeJitter;
        public string policyName;
        public bool win;
        public int livesLeft;
        public int wavesReached;
        public int wavesCleared;
        public int[] turretsByType;
        public int moneySpent;
        public string simSeconds;      // floats as "G9" text: exact round trip
        public bool hitCap;
        public string hpMultiplier;
    }

    [Serializable]
    private class Golden
    {
        public List<Entry> cases = new List<Entry>();
    }

    private static readonly Case[] Cases =
    {
        new Case { id = "trained-seed4", policy = Trained, seed = 4, jitter = Jitter },
        new Case { id = "heuristic-seed1", policy = () => new HeuristicPolicy(), seed = 1 },
        new Case { id = "random5004-seed4", policy = () => new RandomPolicy(5004), seed = 4, jitter = Jitter },
        // Missiles only next to Standard, so Physics.OverlapSphere (blast hits) is certainly exercised.
        new Case
        {
            id = "random5004-missile-seed4", policy = () => new RandomPolicy(5004), seed = 4, jitter = Jitter,
            allowed = TurretTypes.Standard | TurretTypes.Missile
        },
    };

    private static string GoldenPath
    {
        get { return Path.Combine(Application.dataPath, "Tests/PlayMode/Golden/sim_fingerprint.json"); }
    }

    [TearDown]
    public void Restore()
    {
        Presentation.ForceOn = false;
        SimClock.ForceRestore();
        Difficulty.Reset();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Simulation_Matches_The_Golden_Fingerprint()
    {
        Assert.IsTrue(File.Exists(GoldenPath), "No golden at " + GoldenPath + ": run Record_Simulation_Fingerprint");
        Golden golden = JsonUtility.FromJson<Golden>(File.ReadAllText(GoldenPath));
        Assert.AreEqual(Cases.Length, golden.cases.Count, "Golden case count differs from the test's cases");

        var failures = new List<string>();
        foreach (Case c in Cases)
        {
            Entry want = golden.cases.Find(e => e.id == c.id);
            Assert.IsNotNull(want, "Case missing from golden: " + c.id);
            Assert.AreEqual(c.seed, want.seed, c.id + ": seed");
            Assert.AreEqual((int)c.allowed, want.allowed, c.id + ": allowed types");
            Assert.AreEqual(c.jitter, want.relativeJitter, c.id + ": jitter");

            EpisodeResult got = null;
            yield return Play(c, r => got = r);
            EpisodeResult expected = ToResult(want);
            if (!expected.Equals(got))
                failures.Add(c.id + "\n  golden: " + expected + "\n  now:    " + got);
        }
        Assert.IsEmpty(failures, "Simulation changed:\n" + string.Join("\n", failures));
    }

    [UnityTest]
    public IEnumerator Presentation_Forced_On_Matches_The_Same_Golden_Entry()
    {
        Golden golden = JsonUtility.FromJson<Golden>(File.ReadAllText(GoldenPath));
        Case trained = Cases[0];
        Entry want = golden.cases.Find(e => e.id == trained.id);
        Assert.IsNotNull(want, "Case missing from golden: " + trained.id);

        Presentation.ForceOn = true;
        EpisodeResult got = null;
        yield return Play(trained, r => got = r);
        Assert.AreEqual(ToResult(want), got, "The presentation layer changed the simulation");
    }

    [UnityTest, Explicit("Overwrites the golden"), Category("Record")]
    public IEnumerator Record_Simulation_Fingerprint()
    {
        var golden = new Golden();
        foreach (Case c in Cases)
        {
            EpisodeResult first = null, second = null;
            yield return Play(c, r => first = r);
            yield return Play(c, r => second = r);
            Assert.AreEqual(first, second, c.id + " is not deterministic, nothing recorded");
            if ((c.allowed & TurretTypes.Missile) != 0 && c.id.Contains("missile"))
                Assert.Greater(first.turretsByType[(int)TurretKind.Missile], 0, c.id + " built no missile turret");
            golden.cases.Add(ToEntry(c, first));
        }
        Directory.CreateDirectory(Path.GetDirectoryName(GoldenPath));
        File.WriteAllText(GoldenPath, JsonUtility.ToJson(golden, true) + "\n");
        Assert.Ignore("RECORDED " + GoldenPath);
    }

    private static IBuilderPolicy Trained()
    {
        PolicyMetadata meta;
        MlpPolicy p = PolicyIO.LoadResource("builder_policy", out meta);
        Assert.IsNotNull(p, "builder_policy resource missing or invalid");
        return p;
    }

    private static IEnumerator Play(Case c, Action<EpisodeResult> done)
    {
        var cfg = new EpisodeConfig { HealthMultiplier = 1f, RelativeJitter = c.jitter, SimCap = Cap, Allowed = c.allowed };
        return EpisodeRunner.Run(c.policy(), c.seed, cfg, done);
    }

    private static Entry ToEntry(Case c, EpisodeResult r)
    {
        return new Entry
        {
            id = c.id, seed = c.seed, allowed = (int)c.allowed, relativeJitter = c.jitter, policyName = r.policyName,
            win = r.win, livesLeft = r.livesLeft, wavesReached = r.wavesReached, wavesCleared = r.wavesCleared,
            turretsByType = r.turretsByType, moneySpent = r.moneySpent, hitCap = r.hitCap,
            simSeconds = r.simSeconds.ToString("G9", CultureInfo.InvariantCulture),
            hpMultiplier = r.hpMultiplier.ToString("G9", CultureInfo.InvariantCulture),
        };
    }

    private static EpisodeResult ToResult(Entry e)
    {
        return new EpisodeResult
        {
            seed = e.seed, policyName = e.policyName, win = e.win, livesLeft = e.livesLeft,
            wavesReached = e.wavesReached, wavesCleared = e.wavesCleared, turretsByType = e.turretsByType,
            moneySpent = e.moneySpent, hitCap = e.hitCap,
            simSeconds = float.Parse(e.simSeconds, CultureInfo.InvariantCulture),
            hpMultiplier = float.Parse(e.hpMultiplier, CultureInfo.InvariantCulture),
        };
    }
}
