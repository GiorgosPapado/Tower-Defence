using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

/// <summary>
/// Pins the wave die of the campaign: seeded results, the six faces, the schedule and the reroll (pure C#, no scenes).
/// Run: Unity -runTests -testPlatform EditMode -testFilter WaveDiceTests
/// </summary>
public class WaveDiceTests
{
    private const int Waves = 10;

    private static WaveDice Seeded(int seed) { return new WaveDice(new RunRandom(seed), Waves); }

    // plays waves 1..10 and returns the faces rolled, rerolling those whose roll number is listed
    private static List<DiceFace> Play(WaveDice dice, params int[] rerollNumbers)
    {
        var faces = new List<DiceFace>();
        for (int wave = 1; wave <= Waves; wave++)
        {
            DiceRoll roll = dice.StartWave(wave);
            if (roll == null) continue;
            DiceRoll again;
            if (rerollNumbers.Contains(roll.Number) && dice.TryReroll(1000, out again)) roll = again;
            faces.Add(roll.Face);
        }
        return faces;
    }

    [Test]
    public void A_Die_Depends_Only_On_Seed_Roll_And_Reroll()
    {
        var a = new RunRandom(7);
        var b = new RunRandom(7);
        int late = a.Die(3, 1);
        a.Die(1);
        a.Die(2);
        Assert.AreEqual(late, a.Die(3, 1));
        Assert.AreEqual(late, b.Die(3, 1));
    }

    [Test]
    public void The_Same_Seed_Gives_The_Same_Rolls_Whatever_The_Player_Rerolls()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            List<DiceFace> plain = Play(Seeded(seed));
            List<DiceFace> rerolledFirst = Play(Seeded(seed), 1);
            Assert.AreEqual(3, plain.Count);
            CollectionAssert.AreEqual(plain, Play(Seeded(seed)));
            CollectionAssert.AreEqual(plain.Skip(1), rerolledFirst.Skip(1));
            CollectionAssert.AreEqual(Play(Seeded(seed), 2), Play(Seeded(seed), 2));
        }
    }

    [Test]
    public void Different_Seeds_Give_Different_Rolls_And_All_Faces_Are_About_Equally_Likely()
    {
        var sequences = new HashSet<string>();
        for (int seed = 0; seed < 50; seed++) sequences.Add(string.Join(",", Play(Seeded(seed))));
        Assert.Greater(sequences.Count, 35);

        foreach (int reroll in new[] { 0, 1 })
        {
            var count = new int[RunRandom.Faces];
            for (int seed = -3000; seed < 3000; seed++) count[new RunRandom(seed).Die(1, reroll) - 1]++;
            foreach (int c in count) Assert.That(c, Is.InRange(880, 1120));
        }
    }

    [Test]
    public void The_Generator_Never_Changes_Under_A_Seed()
    {
        var random = new RunRandom(1);
        CollectionAssert.AreEqual(new[] { 5, 1, 2, 5, 3, 5 },
            new[] { random.Die(1), random.Die(2), random.Die(3), random.Die(1, 1), random.Die(2, 1), random.Die(3, 1) });
    }

    [Test]
    public void A_Die_Rejects_Roll_Zero_And_Negative_Rerolls()
    {
        var random = new RunRandom(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => random.Die(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => random.Die(1, -1));
    }

    // face, speed, armour of a 40 armour robot, health of 100, regen, reward of 20, powers off, money, repair
    [TestCase(DiceFace.Overdrive, 12.5f, 40f, 100f, 0f, 25, false, 0, false)]
    [TestCase(DiceFace.Hardened, 10f, 50f, 100f, 0f, 25, false, 0, false)]
    [TestCase(DiceFace.Regeneration, 10f, 40f, 100f, 0.03f, 25, false, 0, false)]
    [TestCase(DiceFace.ShortCircuit, 9f, 40f, 100f, 0f, 20, true, 0, false)]
    [TestCase(DiceFace.Rust, 10f, 0f, 90f, 0f, 20, false, 0, false)]
    [TestCase(DiceFace.SupplyDrop, 10f, 40f, 100f, 0f, 20, false, 60, true)]
    public void Each_Face_Changes_Exactly_What_It_Says(DiceFace face, float speed, float armor, float health,
        float regen, int reward, bool powersOff, int money, bool repair)
    {
        WaveModifier m = WaveModifier.For(face);
        Assert.AreEqual(speed, m.Speed(10f), 1e-4f);
        Assert.AreEqual(armor, m.Armor(40f));
        Assert.AreEqual(health, m.Health(100f), 1e-4f);
        Assert.AreEqual(regen, m.RegenPerSecond);
        Assert.AreEqual(reward, m.Reward(20));
        Assert.AreEqual(powersOff, m.PowersOff);
        Assert.AreEqual(money, m.SupplyMoney);
        Assert.AreEqual(repair, m.RepairsTurrets);
        Assert.AreEqual((int)face <= 3, WaveModifier.IsBad(face));
    }

    [Test]
    public void A_Normal_Wave_Changes_Nothing()
    {
        WaveModifier m = WaveModifier.None;
        Assert.AreEqual(10f, m.Speed(10f));
        Assert.AreEqual(40f, m.Armor(40f));
        Assert.AreEqual(100f, m.Health(100f));
        Assert.AreEqual(17, m.Reward(17));
        Assert.AreEqual(50f, m.Regenerate(50f, 100f, 1f));
        Assert.IsFalse(m.PowersOff);
        Assert.IsFalse(m.RepairsTurrets);
        Assert.AreEqual(0, m.SupplyMoney);
    }

    [Test]
    public void Hardened_Adds_Armor_To_Unarmored_Robots_And_Rewards_Round_Down()
    {
        Assert.AreEqual(10f, WaveModifier.For(DiceFace.Hardened).Armor(0f));
        Assert.AreEqual(22, WaveModifier.For(DiceFace.Overdrive).Reward(18));
        Assert.AreEqual(12, WaveModifier.For(DiceFace.Overdrive).Reward(10));
    }

    [Test]
    public void Regeneration_Restores_Three_Percent_A_Second_Up_To_The_Maximum()
    {
        WaveModifier m = WaveModifier.For(DiceFace.Regeneration);
        Assert.AreEqual(56f, m.Regenerate(50f, 200f, 1f), 1e-4f);
        Assert.AreEqual(200f, m.Regenerate(199f, 200f, 1f));
        Assert.AreEqual(0f, m.Regenerate(0f, 200f, 1f));
        Assert.AreEqual(50f, m.Regenerate(50f, 200f, 0f));
    }

    [Test]
    public void An_Unknown_Face_Is_Rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WaveModifier.For((DiceFace)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => WaveDice.Forced((DiceFace)7, Waves));
    }

    [Test]
    public void The_Die_Rolls_At_Waves_2_5_8_And_Changes_Only_3_6_9()
    {
        WaveDice dice = WaveDice.Forced(DiceFace.Overdrive, Waves);
        var rolledAt = new List<int>();
        for (int wave = 1; wave <= Waves; wave++)
        {
            DiceRoll roll = dice.StartWave(wave);
            if (roll == null) continue;
            rolledAt.Add(wave);
            Assert.AreEqual(wave + 1, roll.AffectedWave);
            Assert.AreEqual(rolledAt.Count, roll.Number);
            Assert.AreSame(roll, dice.RollFor(wave + 1));
        }
        CollectionAssert.AreEqual(new[] { 2, 5, 8 }, rolledAt);
        for (int wave = 1; wave <= Waves; wave++)
        {
            bool changed = wave == 3 || wave == 6 || wave == 9;
            Assert.AreEqual(changed, dice.ModifierFor(wave) != WaveModifier.None, "wave " + wave);
        }
    }

    [Test]
    public void The_Boss_Wave_Is_Never_Changed()
    {
        WaveDice dice = WaveDice.Forced(DiceFace.Hardened, Waves, new[] { 3, 9 });
        for (int wave = 1; wave <= Waves; wave++)
        {
            DiceRoll roll = dice.StartWave(wave);
            Assert.AreEqual(wave == 3, roll != null, "wave " + wave);
        }
        Assert.AreSame(WaveModifier.None, dice.ModifierFor(Waves));
    }

    [Test]
    public void A_Map_Can_Move_Its_Dice_Waves_Or_Have_None()
    {
        WaveDice moved = WaveDice.Forced(DiceFace.Rust, Waves, new[] { 3, 6 });
        Assert.IsNull(moved.StartWave(2));
        Assert.AreEqual(4, moved.StartWave(3).AffectedWave);
        Assert.IsEmpty(Play(new WaveDice(new RunRandom(1), Waves, new int[0])));
        Assert.Throws<ArgumentException>(() => WaveDice.Forced(DiceFace.Rust, Waves, new[] { 5, 2 }));
    }

    [Test]
    public void Starting_A_Wave_Twice_Does_Not_Roll_Again()
    {
        WaveDice dice = Seeded(3);
        dice.StartWave(1);
        Assert.IsNotNull(dice.StartWave(2));
        Assert.IsNull(dice.StartWave(2));
        Assert.IsNull(dice.StartWave(1));
    }

    [Test]
    public void The_Reroll_Works_Once_Per_Roll_And_Needs_40()
    {
        Assert.AreEqual(40, WaveDice.RerollCost);
        var random = new RunRandom(1);
        WaveDice dice = WaveDice.Forced(DiceFace.Overdrive, Waves);
        DiceRoll result;
        Assert.IsFalse(dice.TryReroll(1000, out result), "nothing rolled yet");

        dice.StartWave(2);
        Assert.IsFalse(dice.TryReroll(39, out result));
        Assert.IsTrue(dice.TryReroll(40, out result));
        Assert.IsTrue(result.Rerolled);
        Assert.AreEqual(3, result.AffectedWave);
        Assert.AreSame(result, dice.Pending);
        Assert.AreSame(result, dice.RollFor(3));
        Assert.IsFalse(dice.TryReroll(1000, out result), "once only");

        dice.StartWave(5);
        Assert.IsTrue(dice.CanReroll(40), "the next roll has its own reroll");
    }

    [Test]
    public void A_Reroll_Shows_The_Second_Throw_Of_That_Roll()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var random = new RunRandom(seed);
            WaveDice dice = Seeded(seed);
            DiceRoll roll = dice.StartWave(2);
            Assert.AreEqual((DiceFace)random.Die(1), roll.Face);
            DiceRoll result;
            if (dice.TryReroll(40, out result)) Assert.AreEqual((DiceFace)random.Die(1, 1), result.Face);
            else Assert.AreEqual(DiceFace.SupplyDrop, roll.Face);
        }
    }

    [Test]
    public void The_Reroll_Closes_When_The_Changed_Wave_Starts()
    {
        WaveDice dice = WaveDice.Forced(DiceFace.Hardened, Waves);
        dice.StartWave(2);
        dice.StartWave(3);
        Assert.IsNull(dice.Pending);
        Assert.IsFalse(dice.CanReroll(1000));
        Assert.AreSame(WaveModifier.For(DiceFace.Hardened), dice.ModifierFor(3));
    }

    [Test]
    public void A_Supply_Drop_Is_Used_At_Once_And_Cannot_Be_Rerolled()
    {
        WaveDice dice = WaveDice.Forced(DiceFace.SupplyDrop, Waves);
        dice.StartWave(2);
        Assert.IsFalse(dice.CanReroll(1000));
    }
}
