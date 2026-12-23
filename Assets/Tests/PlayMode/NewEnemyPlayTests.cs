using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The Medic, Splitter and Siege walker prefabs in a running Map2: healing, splitting on the parent's route with the
/// parent's dice effect, the shot at a turret, and Short circuit switching all three off.
/// Run: Unity -runTests -testPlatform PlayMode -testFilter NewEnemyPlayTests
/// </summary>
public class NewEnemyPlayTests
{
    private WaveSpawner spawner;

    [TearDown]
    public void Restore() { CampaignHarness.Restore(); }

    private IEnumerator Load(DiceFace? face = null)
    {
        DicePanel.Off = face == null;
        DicePanel.ForcedFace = face;
        SimClock.Begin(SimClock.DefaultCaptureDeltaTime, 0f);
        yield return SceneManager.LoadSceneAsync("Map2");
        yield return null;
        yield return null;
        spawner = Object.FindFirstObjectByType<WaveSpawner>();
        spawner.enabled = false;
    }

    private void StartWave(int wave)
    {
        typeof(WaveSpawner).GetField("waveIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(spawner, wave);
        GameEvents.RaiseWaveStarted(wave);
    }

    private static IEnumerator GameSeconds(float seconds)
    {
        Time.timeScale = SimClock.DefaultTimeScale;
        for (float t = 0f; t < seconds - 1e-3f; t += Time.deltaTime) yield return null;
        Time.timeScale = 0f;
    }

    private static Transform Prefab(string enemy)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            MapDefinition.Map2.assetFolder + "/Prefabs/" + enemy + ".prefab").transform;
    }

    private static Enemies Spawn(string enemy) { return Object.Instantiate(Prefab(enemy)).GetComponent<Enemies>(); }

    /// <summary>Lets the robots start (the die acts there), then stops them at a place.</summary>
    private static IEnumerator Stand(Vector3 at, params Enemies[] robots)
    {
        yield return null;
        foreach (Enemies robot in robots)
        {
            robot.GetComponent<RouteMovement>().enabled = false;
            robot.transform.position = at;
        }
    }

    private static Enemies[] Alive() { return EnemyRegistry.All.Where(e => !e.IsDead).ToArray(); }

    // --- Medic ---

    [UnityTest]
    public IEnumerator A_Medic_Heals_Robots_In_Range_And_Two_Do_Not_Stack()
    {
        yield return Load();
        Vector3 at = new Vector3(10f, 0.6f, 10f);
        Enemies medic = Spawn("Medic"), near = Spawn("Tank"), far = Spawn("Tank");
        yield return Stand(at, medic);
        yield return Stand(at + Vector3.right * 3.5f, near);
        yield return Stand(at + Vector3.left * 4.5f, far);
        foreach (Enemies e in new[] { medic, near, far }) e.TakeDamage(100f);
        yield return GameSeconds(2f);
        Assert.AreEqual(near.MaxHealth - 84f, near.health, 0.5f);
        Assert.AreEqual(near.health / near.MaxHealth, near.HealthBar.fillAmount, 1e-4f, "the bar follows");
        Assert.AreEqual(far.MaxHealth - 100f, far.health, "out of range");
        Assert.AreEqual(medic.MaxHealth - 100f, medic.health, "not itself");
        Assert.IsTrue(medic.GetComponent<HealAura>().ring.activeSelf);

        Enemies second = Spawn("Medic");
        yield return Stand(at, second);
        yield return GameSeconds(2f);
        Assert.AreEqual(near.MaxHealth - 68f, near.health, 0.7f, "two Medics heal as one");
        medic.TakeDamage(1000f);
        yield return GameSeconds(1f);
        Assert.AreEqual(near.MaxHealth - 60f, near.health, 0.9f, "the other one takes over");
        second.TakeDamage(1000f);
        float left = near.health;
        yield return GameSeconds(1f);
        Assert.AreEqual(left, near.health, "no Medic, no healing");
    }

    [UnityTest]
    public IEnumerator Healing_Stops_At_The_Health_A_Rust_Wave_Gave()
    {
        yield return Load(DiceFace.Rust);
        StartWave(2);
        StartWave(3);
        Vector3 at = new Vector3(10f, 0.6f, 10f);
        Enemies medic = Spawn("Medic"), tank = Spawn("Tank");
        yield return Stand(at, medic, tank);
        Assert.AreEqual(tank.MaxHealth * 0.9f, tank.health, 0.01f);
        tank.TakeDamage(5f);
        yield return GameSeconds(2f);
        Assert.AreEqual(tank.MaxHealth * 0.9f, tank.health, 0.01f);
    }

    // --- Splitter ---

    [UnityTest]
    public IEnumerator Split_Off_Robots_Keep_Route_Position_And_Dice_Effect_And_Leave_The_Wave_Alone()
    {
        yield return Load(DiceFace.Overdrive);
        StartWave(2);
        StartWave(3);   // 5 Grunt south, then 2 Runner north
        Transform splitter = Prefab("Splitter");
        for (int i = 0; i < 5; i++) Spawn("Grunt").GetComponent<RouteMovement>().enabled = false;
        Enemies parent = Object.Instantiate(splitter).GetComponent<Enemies>();
        yield return GameSeconds(4.5f);   // past the first corner cell, still on the north arm
        var walk = parent.GetComponent<RouteMovement>();
        Assert.AreEqual("north", walk.RouteName);
        StartWave(4);   // 2 Plated north, 1 Raider south: a normal wave has begun meanwhile
        Enemies[] before = Alive();
        Vector3 at = parent.transform.position;
        float togo = parent.distanceToGoal;
        SpawnState<WaveModifier> state = walk.State();
        Assert.AreEqual(1.25f, state.Modifier.SpeedFactor);

        parent.TakeDamage(10000f);
        Enemies[] children = Alive().Except(before).ToArray();
        Assert.AreEqual(3, children.Length, "in the same frame");
        foreach (Enemies child in children)
        {
            Assert.AreEqual("Swarm(Clone)", child.name);
            Assert.AreEqual(at, child.transform.position);
            Assert.AreEqual(togo, child.distanceToGoal, 0.001f);
            Assert.AreEqual(state, child.GetComponent<RouteMovement>().State());
        }
        yield return GameSeconds(0.5f);
        foreach (Enemies child in children)
        {
            Assert.AreEqual(6.5f * 1.25f, child.startSpeed, 0.001f, "the parent's wave, once");
            Assert.AreEqual(12, child.value);
            Assert.AreEqual(1, child.GetComponents<WaveEffect>().Length);
            Assert.Less(child.distanceToGoal, togo, "they walk on");
        }
        string[] wave = { "north", "north", "south" };
        foreach (string route in wave) Assert.AreEqual(route, Spawn("Grunt").GetComponent<RouteMovement>().RouteName);
        children[0].TakeDamage(10000f);
        Assert.AreEqual(2, children.Count(c => !c.IsDead));
        Assert.AreEqual(before.Length - 1 + 2 + wave.Length, Alive().Length, "children do not split again");
    }

    [UnityTest]
    public IEnumerator A_Leaked_Splitter_Leaves_Nothing_And_The_Map_Is_Not_Won_While_Children_Live()
    {
        yield return Load();
        FirstWaveGate.Current.Release();
        spawner.enabled = false;   // the gate switched it on
        StartWave(spawner.TotalWaves);
        Spawn("Splitter").Leak();
        Assert.AreEqual(0, Alive().Length);
        yield return null;

        Enemies parent = Spawn("Splitter");
        yield return null;
        spawner.enabled = true;
        yield return null;
        parent.TakeDamage(10000f);
        yield return GameSeconds(0.5f);
        Enemies[] children = Alive();
        Assert.AreEqual(3, children.Length);
        Assert.IsFalse(GameManager.gameEnded, "three are alive");
        children[0].TakeDamage(1000f);
        children[1].TakeDamage(1000f);
        yield return GameSeconds(0.2f);
        Assert.IsFalse(GameManager.gameEnded, "one is still alive");
        children[2].TakeDamage(1000f);
        Time.timeScale = SimClock.DefaultTimeScale;   // winning stops the clock, so count frames
        for (int i = 0; i < 10 && !GameManager.gameEnded; i++) yield return null;
        Assert.IsTrue(GameManager.gameEnded);
        Assert.Greater(PlayerStats.Lives, 0);
    }

    // --- Siege walker and Short circuit ---

    private static Node Tower()
    {
        Node pad = Object.FindObjectsByType<Node>(FindObjectsSortMode.None).First(n => n.name == "Pad0");
        PlayerStats.Money = 1000;
        BuildManager.instance.SelectTurretToBuild(Object.FindFirstObjectByType<Shop>().LaserLauncher);
        BuildManager.instance.BuildTurretOn(pad);
        BuildManager.instance.SelectTurretToBuild(null);
        TurretUpgrades.Current.Advance(pad, 100f);
        return pad;
    }

    [UnityTest]
    public IEnumerator A_Siege_Walker_Outranges_A_Laser_And_Hits_For_70()
    {
        yield return Load();
        Node pad = Tower();
        Enemies siege = Spawn("Siege walker");
        yield return Stand(pad.GetBuildPosition() + new Vector3(9.5f, 0f, 0f), siege);
        float health = siege.health;
        yield return GameSeconds(2.5f);
        Assert.IsTrue(siege.GetComponent<TurretAttacker>().Cycle.IsCharging);
        yield return GameSeconds(1f);
        Assert.AreEqual(70f, TurretUpgrades.Current.Get(pad).condition.Health, 0.001f);
        Assert.AreEqual(health, siege.health, "the Laser cannot reach it");
    }

    [UnityTest]
    public IEnumerator Short_Circuit_Switches_Off_All_Three_Powers_In_Its_Wave_Only([Values(3, 4)] int wave)
    {
        yield return Load(DiceFace.ShortCircuit);
        for (int w = 2; w <= wave; w++) StartWave(w);
        bool works = wave == 4;
        Node pad = Tower();
        pad.turret.GetComponent<Turret>().enabled = false;
        Vector3 at = pad.GetBuildPosition() + new Vector3(3f, 0f, 0f);
        Enemies medic = Spawn("Medic"), siege = Spawn("Siege walker"), splitter = Spawn("Splitter");
        yield return Stand(at, medic, siege, splitter);
        siege.TakeDamage(100f);
        yield return GameSeconds(3.5f);
        Assert.AreEqual(works ? siege.MaxHealth - 72f : siege.MaxHealth - 100f, siege.health, 1.5f, "heal");
        Assert.AreEqual(works, medic.GetComponent<HealAura>().ring.activeSelf, "heal ring");
        Assert.AreEqual(works ? 70f : 140f, TurretUpgrades.Current.Get(pad).condition.Health, 0.001f, "attack");
        int before = Alive().Length;
        splitter.TakeDamage(10000f);
        Assert.AreEqual(works ? before + 2 : before - 1, Alive().Length, "split");
    }
}
