using NUnit.Framework;

/// <summary>
/// Pins the Medic, Splitter and Siege walker rules: numbers, healing, splitting and powers switched off (pure C#, no
/// scenes). Run: Unity -runTests -testPlatform EditMode -testFilter EnemyRulesTests
/// </summary>
public class EnemyRulesTests
{
    private static HealSource[] Medic(float distance, bool isSelf = false, bool powersOff = false)
    {
        return new[] { new HealSource(distance, isSelf, powersOff) };
    }

    private static SpawnState<string> Parent()
    {
        return new SpawnState<string>("north", 2, 4.5f, 0.5f, 22.5f, "Hardened");
    }

    [TestCase("Medic", "map2", 140f, 5.5f, 0f, 20)]
    [TestCase("Splitter", "map3", 220f, 5f, 0f, 30)]
    [TestCase("Siege walker", "map4", 450f, 3.5f, 20f, 80)]
    public void Spec_Numbers(string name, string firstMap, float health, float speed, float armor, int reward)
    {
        RobotSpec spec = RobotSpec.For(name);
        Assert.AreEqual(name, spec.Name);
        Assert.AreEqual(firstMap, spec.FirstMap);
        Assert.AreEqual(health, spec.Health);
        Assert.AreEqual(speed, spec.Speed);
        Assert.AreEqual(armor, spec.Armor);
        Assert.AreEqual(reward, spec.Reward);
    }

    [Test]
    public void Other_Enemies_Have_No_Spec_Here()
    {
        Assert.IsNull(RobotSpec.For("Grunt"));
        Assert.IsNull(RobotSpec.For(null));
    }

    [Test]
    public void Heal_Rate_And_Radius()
    {
        Assert.AreEqual(4f, HealRules.Range);
        Assert.AreEqual(12f, HealRules.PerSecond);
        Assert.AreEqual(56f, HealRules.Heal(50f, 100f, 0.5f, Medic(4f)), 1e-4f);
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 0.5f, Medic(4.01f)));
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 0.5f, Medic(float.NaN)));
    }

    [Test]
    public void Heal_Is_Capped_And_Never_Revives_Or_Lowers()
    {
        Assert.AreEqual(100f, HealRules.Heal(99f, 100f, 1f, Medic(1f)));
        Assert.AreEqual(0f, HealRules.Heal(0f, 100f, 1f, Medic(1f)));
        Assert.AreEqual(-5f, HealRules.Heal(-5f, 100f, 1f, Medic(1f)));
        Assert.AreEqual(110f, HealRules.Heal(110f, 100f, 1f, Medic(1f)));
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 0f, Medic(1f)));
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, -1f, Medic(1f)));
    }

    [Test]
    public void Medics_Do_Not_Stack_And_Do_Not_Heal_Themselves()
    {
        var two = new[] { new HealSource(1f), new HealSource(2f) };
        Assert.AreEqual(62f, HealRules.Heal(50f, 100f, 1f, two), 1e-4f);
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 1f, Medic(0f, isSelf: true)));
        var selfAndOther = new[] { new HealSource(0f, true), new HealSource(3f) };
        Assert.AreEqual(62f, HealRules.Heal(50f, 100f, 1f, selfAndOther), 1e-4f);
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 1f, null));
    }

    [Test]
    public void A_Splitter_Leaves_Three_Swarm_Where_It_Died()
    {
        SpawnState<string>[] children = SplitRules.Children("Splitter", false, Parent());
        Assert.AreEqual("Swarm", SplitRules.ChildName);
        Assert.AreEqual(3, children.Length);
        foreach (SpawnState<string> child in children) Assert.AreEqual(Parent(), child);
    }

    [Test]
    public void Only_A_Splitter_Splits_And_Its_Children_Do_Not()
    {
        Assert.IsEmpty(SplitRules.Children("Grunt", false, Parent()));
        Assert.IsEmpty(SplitRules.Children(SplitRules.ChildName, false, Parent()));
    }

    [TestCase("Raider", RobotPower.Attack)]
    [TestCase("Siege walker", RobotPower.Attack)]
    [TestCase("Medic", RobotPower.Heal)]
    [TestCase("Splitter", RobotPower.Split)]
    [TestCase("Grunt", RobotPower.None)]
    [TestCase("Boss", RobotPower.None)]
    public void Powers_Off_Switches_Every_Power_Off(string enemy, RobotPower power)
    {
        Assert.AreEqual(power, RobotPowers.Of(enemy));
        Assert.AreEqual(RobotPower.None, RobotPowers.Of(enemy, powersOff: true));
        Assert.IsNull(RobotPowers.Attack(enemy, powersOff: true));
    }

    [Test]
    public void Powers_Off_Covers_Attack_Heal_And_Split()
    {
        Assert.AreSame(AttackSpec.Siege, RobotPowers.Attack("Siege walker"));
        Assert.AreSame(AttackSpec.Siege, RobotPowers.Attack("Boss", bossAttacks: true));
        Assert.AreEqual(RobotPower.Attack, RobotPowers.Of("Boss", bossAttacks: true));
        Assert.IsNull(RobotPowers.Attack("Boss", powersOff: true, bossAttacks: true));
        Assert.AreEqual(50f, HealRules.Heal(50f, 100f, 1f, Medic(1f, powersOff: true)));
        Assert.IsEmpty(SplitRules.Children("Splitter", true, Parent()));
    }
}
