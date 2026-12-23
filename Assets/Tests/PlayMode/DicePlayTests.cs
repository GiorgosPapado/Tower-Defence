using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static CampaignHarness;

/// <summary>The wave die in a running campaign scene: what each face does and when, the reroll, the card and the seed.</summary>
public class DicePlayTests
{
    private WaveSpawner spawner;
    private DicePanel dice;

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private IEnumerator Load(string scene, DiceFace? face = null, int seed = 1)
    {
        DicePanel.ForcedFace = face;
        DicePanel.FixedSeed = seed;
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        yield return null;
        spawner = Object.FindFirstObjectByType<WaveSpawner>();
        dice = DicePanel.Current;
    }

    // the spawner is stopped and told which wave has started
    private void StartWave(int wave)
    {
        spawner.enabled = false;
        typeof(WaveSpawner).GetField("waveIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(spawner, wave);
        GameEvents.RaiseWaveStarted(wave);
    }

    private static IEnumerator GameSeconds(float seconds)
    {
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; t < seconds - 1e-3f; t += Time.deltaTime) yield return null;
    }

    private Transform Prefab(string enemy)
    {
        return spawner.waves.SelectMany(w => w.groups).First(g => g.enemyPrefab.name == enemy).enemyPrefab;
    }

    [UnityTest]
    public IEnumerator Each_Face_Changes_Only_The_Robots_Of_Its_Wave([Values] DiceFace face)
    {
        yield return Load("Map1", face);
        Transform prefab = Prefab("Plated");
        var robots = new List<Enemies>();
        for (int wave = 2; wave <= 4; wave++)
        {
            StartWave(wave);
            Enemies robot = Object.Instantiate(prefab).GetComponent<Enemies>();
            yield return null;
            robots.Add(robot);
            robot.GetComponent<RouteMovement>().enabled = false;
        }

        float speed = 4.5f, armor = 40f, health = 185f;
        int value = 70;
        foreach (Enemies normal in new[] { robots[0], robots[2] })
        {
            Assert.AreEqual(speed, normal.startSpeed, 0.001f);
            Assert.AreEqual(armor, normal.armor);
            Assert.AreEqual(health, normal.health, 0.001f);
            Assert.AreEqual(value, normal.value);
        }
        bool bad = face <= DiceFace.Regeneration;
        Enemies changed = robots[1];
        Assert.AreEqual(face == DiceFace.Overdrive ? speed * 1.25f : face == DiceFace.ShortCircuit ? speed * 0.9f : speed,
            changed.startSpeed, 0.001f);
        Assert.AreEqual(face == DiceFace.Hardened ? armor + 5f : face == DiceFace.Rust ? 0f : armor, changed.armor);
        Assert.AreEqual(face == DiceFace.Rust ? health * 0.9f : health, changed.health, 0.001f);
        Assert.AreEqual(bad ? 87 : value, changed.value);

        changed.TakeDamage(50f);
        float hurt = changed.health;
        yield return GameSeconds(2f);
        Assert.AreEqual(face == DiceFace.Regeneration ? hurt + health * 0.06f : hurt, changed.health, 0.5f);
        yield return GameSeconds(10f);
        Assert.LessOrEqual(changed.health, health, "recovery stops at the spawn health");
    }

    [UnityTest]
    public IEnumerator The_Result_Shows_A_Wave_Ahead_And_Rerolls_Once_For_40()
    {
        int seed = Enumerable.Range(1, 100).First(s => new RunRandom(s).Die(1) != (int)DiceFace.SupplyDrop
            && new RunRandom(s).Die(1, 1) != (int)DiceFace.SupplyDrop);
        yield return Load("Map1", seed: seed);
        StartWave(1);
        yield return null;
        Assert.IsFalse(dice.root.activeSelf, "no die before wave 2");
        PlayerStats.Money = 100;
        StartWave(2);
        yield return null;
        Assert.IsTrue(dice.root.activeSelf);
        StringAssert.Contains("Wave 3", dice.title.text);
        StringAssert.Contains(DicePanel.Name((DiceFace)new RunRandom(seed).Die(1)), dice.title.text);
        Assert.IsTrue(dice.rerollButton.gameObject.activeSelf);

        dice.rerollButton.onClick.Invoke();
        Assert.AreEqual(60, PlayerStats.Money);
        Assert.AreEqual((DiceFace)new RunRandom(seed).Die(1, 1), dice.Dice.RollFor(3).Face);
        Assert.IsFalse(dice.rerollButton.gameObject.activeSelf);
        dice.Reroll();
        Assert.AreEqual(60, PlayerStats.Money, "one reroll per roll");

        StartWave(3);
        yield return null;
        StringAssert.Contains("This wave", dice.title.text);
        StartWave(4);
        yield return null;
        Assert.IsFalse(dice.root.activeSelf, "a normal wave");
        StartWave(5);
        yield return null;
        StringAssert.Contains("Wave 6", dice.title.text);
        dice.keepButton.onClick.Invoke();
        Assert.IsFalse(dice.rerollButton.gameObject.activeSelf, "kept");
        Assert.IsTrue(dice.root.activeSelf, "the result stays on screen");
    }

    [UnityTest]
    public IEnumerator A_Supply_Drop_Pays_Repairs_And_Cannot_Be_Rerolled()
    {
        yield return Load("Map1", DiceFace.SupplyDrop);
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad2");
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().standardTurret);
        BuildManager.instance.BuildTurretOn(pad);
        BuildManager.instance.SelectTurretToBuild(null);
        TurretUpgrades.Current.Advance(pad, 100f);
        TurretUpgrades.Current.Hit(pad, 30f);
        int money = PlayerStats.Money;
        StartWave(2);
        yield return null;
        Assert.AreEqual(money + 60, PlayerStats.Money);
        Assert.AreEqual(100f, TurretUpgrades.Current.Get(pad).condition.Health);
        Assert.IsFalse(dice.rerollButton.gameObject.activeSelf);
        dice.Reroll();
        Assert.AreEqual(money + 60, PlayerStats.Money);
    }

    [UnityTest]
    public IEnumerator Short_Circuit_Stops_The_Raider_Attack_In_Its_Wave_Only()
    {
        yield return Load("Map2", DiceFace.ShortCircuit);
        StartWave(2);
        TurretAttacker Spawn()
        {
            Transform robot = Object.Instantiate(Prefab("Raider"));
            return robot.GetComponent<TurretAttacker>();
        }
        TurretAttacker normal = Spawn();
        yield return null;
        Assert.IsTrue(normal.enabled);
        StartWave(3);
        TurretAttacker shut = Spawn();
        yield return null;
        yield return null;
        Assert.IsFalse(shut.enabled);
        StringAssert.DoesNotContain(AttackPreview.Mark, RoutePreview.Line(MapDefinition.Map2, 2, true));
    }

    [UnityTest]
    public IEnumerator The_End_Card_Shows_The_Run_Seed([Values("GameOverPanel", "WinPanel")] string panel)
    {
        yield return Load("Map1", seed: 4242);
        GameManager manager = GameManager.Instance;
        GameObject card = panel == "WinPanel" ? manager.winUI : manager.gameOverUI;
        card.SetActive(true);
        var label = card.GetComponent<RunSeedLabel>().label;
        Assert.AreEqual("Run 4242", label.text);
    }

    [UnityTest]
    public IEnumerator A_Normal_Run_Gets_Its_Own_Seed_And_Classic_Has_No_Die()
    {
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        var seeds = new HashSet<int>();
        for (int i = 0; i < 3; i++)
        {
            yield return SceneManager.LoadSceneAsync("Map1");
            yield return null;
            seeds.Add(DicePanel.Current.Seed);
        }
        Assert.Greater(seeds.Count, 1);
        yield return SceneManager.LoadSceneAsync("Main");
        yield return null;
        Assert.IsNull(Object.FindFirstObjectByType<DicePanel>(FindObjectsInactive.Include));
        Assert.IsNull(Object.FindFirstObjectByType<RunSeedLabel>(FindObjectsInactive.Include));
    }

    [UnityTest]
    public IEnumerator The_Same_Seed_Gives_The_Same_Rolls_Whatever_The_Player_Builds()
    {
        var rolls = new List<string>();
        foreach (Order[] build in new[] { CampaignBalanceTests.MixedBuild(), CampaignBalanceTests.StandardSpam() })
        {
            Outcome o = null;
            yield return Play("Map1", 1, build, new Options { diceSeed = 77 }, r => o = r);
            Debug.Log("DICE seed77 " + o);
            rolls.Add(o.dice);
        }
        Assert.IsNotEmpty(rolls[0]);
        Assert.IsNotEmpty(rolls[1]);
        // a lost run sees fewer rolls, never different ones
        Assert.IsTrue(rolls[0].StartsWith(rolls[1]) || rolls[1].StartsWith(rolls[0]), rolls[0] + " / " + rolls[1]);
    }
}
