using System;
using NUnit.Framework;

/// <summary>
/// Pins the construction, upgrade, damage, repair and refund rules of campaign turrets (pure C#, no scenes needed).
/// Run: Unity -runTests -testPlatform EditMode -testFilter TurretRulesTests
/// </summary>
public class TurretRulesTests
{
    private static TurretCondition NewTurret(CampaignTurret kind = CampaignTurret.Standard, int cost = 100)
    {
        return new TurretCondition(TurretSpec.For(kind), cost);
    }

    private static TurretCondition Finished(CampaignTurret kind = CampaignTurret.Standard, int cost = 100)
    {
        TurretCondition t = NewTurret(kind, cost);
        t.Tick(t.StepSeconds);
        return t;
    }

    [TestCase(CampaignTurret.Standard, 100f, 2f, 3f, 5f)]
    [TestCase(CampaignTurret.Missile, 120f, 4f, 4f, 6f)]
    [TestCase(CampaignTurret.Laser, 140f, 4f, 4f, 6f)]
    [TestCase(CampaignTurret.RepairStation, 100f, 4f, 4f, 6f)]
    [TestCase(CampaignTurret.Railgun, 80f, 5f, 5f, 7f)]
    [TestCase(CampaignTurret.Frost, 120f, 4f, 4f, 6f)]
    public void Spec_Table(CampaignTurret kind, float health, float build, float toTwo, float toThree)
    {
        TurretSpec spec = TurretSpec.For(kind);
        Assert.AreEqual(kind, spec.Kind);
        Assert.AreEqual(build, spec.SecondsFor(1));
        Assert.AreEqual(toTwo, spec.SecondsFor(2));
        Assert.AreEqual(toThree, spec.SecondsFor(3));
        Assert.AreEqual(health, spec.MaxHealth(1));
        Assert.AreEqual(health * 1.5f, spec.MaxHealth(2));
        Assert.AreEqual(health * 2f, spec.MaxHealth(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => spec.SecondsFor(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => spec.MaxHealth(0));
    }

    [Test]
    public void A_New_Turret_Cannot_Act_Until_Its_Build_Time_Has_Passed()
    {
        TurretCondition t = NewTurret();
        Assert.AreEqual(TurretState.Building, t.State);
        Assert.IsFalse(t.CanAct);
        Assert.AreEqual(50f, t.MaxHealth);
        Assert.AreEqual(50f, t.Health);
        Assert.IsFalse(t.IsDamaged);

        Assert.AreEqual(TurretTick.None, t.Tick(1.5f));
        Assert.AreEqual(0.5f, t.SecondsLeft, 1e-4f);
        Assert.AreEqual(0.75f, t.Progress, 1e-4f);
        Assert.IsFalse(t.CanAct);

        Assert.AreEqual(TurretTick.Built, t.Tick(0.5f));
        Assert.IsTrue(t.CanAct);
        Assert.AreEqual(100f, t.Health);
        Assert.AreEqual(0f, t.SecondsLeft);
        Assert.AreEqual(1f, t.Progress);
    }

    [Test]
    public void Small_Time_Steps_Add_Up_And_A_Paused_Game_Does_Not_Advance()
    {
        TurretCondition t = NewTurret();
        t.Tick(0f);
        Assert.AreEqual(2f, t.SecondsLeft);
        for (int i = 0; i < 100; i++) t.Tick(0.02f);
        Assert.AreEqual(TurretState.Ready, t.State);
    }

    [Test]
    public void Damage_Taken_While_Building_Keeps_Its_Share_When_Finished()
    {
        TurretCondition t = NewTurret();
        t.Damage(10f);
        t.Tick(2f);
        Assert.AreEqual(80f, t.Health, 1e-3f);
    }

    [Test]
    public void An_Unfinished_Turret_Can_Be_Destroyed_By_One_Hit()
    {
        TurretCondition t = NewTurret();
        TurretHit hit = t.Damage(50f);
        Assert.IsTrue(hit.Destroyed);
        Assert.AreEqual(30, hit.Salvage);
        Assert.AreEqual(TurretState.Destroyed, t.State);
    }

    [Test]
    public void Upgrading_Stops_The_Turret_Until_Done_And_Keeps_Its_Health_Share()
    {
        TurretCondition t = Finished();
        t.Damage(50f);
        Assert.IsTrue(t.TryStartUpgrade(60));
        Assert.IsFalse(t.CanAct);
        Assert.IsTrue(t.IsFinished);
        Assert.AreEqual(1, t.Level);
        Assert.AreEqual(160, t.Spent);
        Assert.AreEqual(100f, t.MaxHealth);
        Assert.AreEqual(50f, t.Health);
        Assert.IsFalse(t.TryStartUpgrade(90), "one upgrade at a time");

        Assert.AreEqual(TurretTick.None, t.Tick(2.9f));
        Assert.AreEqual(TurretTick.Upgraded, t.Tick(0.1f));
        Assert.IsTrue(t.CanAct);
        Assert.AreEqual(2, t.Level);
        Assert.AreEqual(75f, t.Health, 1e-3f);

        Assert.IsTrue(t.TryStartUpgrade(90));
        Assert.AreEqual(5f, t.StepSeconds);
        t.Tick(5f);
        Assert.AreEqual(3, t.Level);
        Assert.AreEqual(100f, t.Health, 1e-3f);
        Assert.IsFalse(t.TryStartUpgrade(90), "top level");
        Assert.AreEqual(250, t.Spent);
    }

    [Test]
    public void No_Upgrade_While_Building()
    {
        Assert.IsFalse(NewTurret().TryStartUpgrade(60));
    }

    [Test]
    public void Cancelling_A_Build_Refunds_The_Price_Scaled_By_Health()
    {
        TurretCondition unhurt = NewTurret();
        unhurt.Tick(1f);
        Assert.IsTrue(unhurt.TryCancel(out int full));
        Assert.AreEqual(100, full);
        Assert.AreEqual(TurretState.Removed, unhurt.State);
        Assert.IsFalse(unhurt.TryCancel(out int again));
        Assert.AreEqual(0, again);

        TurretCondition hurt = NewTurret();
        hurt.Damage(25f);
        hurt.TryCancel(out int half);
        Assert.AreEqual(50, half);
    }

    [Test]
    public void Cancelling_An_Upgrade_Refunds_That_Step_And_Leaves_The_Old_Level_Working()
    {
        TurretCondition t = Finished();
        t.TryStartUpgrade(60);
        t.Damage(25f);
        Assert.AreEqual(45, t.CancelValue);
        Assert.IsTrue(t.TryCancel(out int refund));
        Assert.AreEqual(45, refund);
        Assert.IsTrue(t.CanAct);
        Assert.AreEqual(1, t.Level);
        Assert.AreEqual(100, t.Spent);
        Assert.AreEqual(75f, t.Health);
        Assert.IsFalse(t.TryCancel(out _), "nothing left to cancel");
    }

    [TestCase(100, 0f, 70)]
    [TestCase(475, 0f, 332)]
    [TestCase(100, 50f, 35)]
    [TestCase(100, 99f, 0)]
    public void Sell_Value_Is_70_Percent_Scaled_By_Health(int cost, float damage, int expected)
    {
        TurretCondition t = Finished(CampaignTurret.Standard, cost);
        if (damage > 0f) t.Damage(damage);
        Assert.AreEqual(expected, t.SellValue);
        Assert.AreEqual(expected, t.Sell());
        Assert.AreEqual(0, t.Sell(), "paid once");
        Assert.IsFalse(t.OnPad);
    }

    [Test]
    public void A_Destroyed_Turret_Pays_30_Percent_Of_All_Money_Spent_Once()
    {
        TurretCondition t = Finished();
        t.TryStartUpgrade(60);
        Assert.AreEqual(0, t.Damage(60f).Salvage);
        TurretHit hit = t.Damage(60f);
        Assert.IsTrue(hit.Destroyed);
        Assert.AreEqual(40f, hit.Lost);
        Assert.AreEqual(48, hit.Salvage);
        Assert.AreEqual(0, t.Damage(60f).Salvage);
        Assert.AreEqual(0, t.SellValue);
        Assert.AreEqual(0, t.RepairCost);
        Assert.AreEqual(TurretTick.None, t.Tick(10f));
    }

    [Test]
    public void No_Single_Hit_Destroys_A_Full_Health_Finished_Turret()
    {
        foreach (CampaignTurret kind in Enum.GetValues(typeof(CampaignTurret)))
        {
            TurretCondition t = Finished(kind);
            Assert.IsFalse(t.Damage(100000f).Destroyed, kind.ToString());
            Assert.AreEqual(1f, t.Health);
            Assert.IsTrue(t.Damage(1f).Destroyed, "the second hit counts in full");

            TurretCondition upgrading = Finished(kind);
            upgrading.TryStartUpgrade(60);
            Assert.IsFalse(upgrading.Damage(100000f).Destroyed, kind.ToString());
        }
    }

    [TestCase(100, 40f, 16)]
    [TestCase(100, 1f, 1)]   // rounds up
    [TestCase(250, 70f, 70)]
    public void Repair_Costs_40_Percent_Scaled_By_Damage(int cost, float damage, int expected)
    {
        TurretCondition t = Finished(CampaignTurret.Standard, cost);
        t.Damage(damage);
        Assert.AreEqual(expected, t.RepairCost);
    }

    [Test]
    public void Repair_Takes_3_Seconds_While_The_Turret_Keeps_Acting()
    {
        TurretCondition t = Finished();
        Assert.IsFalse(t.TryStartRepair(), "unhurt");
        t.Damage(40f);
        Assert.IsTrue(t.TryStartRepair());
        Assert.IsFalse(t.TryStartRepair(), "one at a time");
        Assert.AreEqual(0, t.RepairCost);
        Assert.IsTrue(t.CanAct);

        Assert.AreEqual(TurretTick.None, t.Tick(2f));
        Assert.AreEqual(1f, t.RepairSecondsLeft, 1e-4f);
        t.Damage(10f);
        Assert.AreEqual(TurretTick.Repaired, t.Tick(1f));
        Assert.AreEqual(90f, t.Health, 1e-3f, "hits taken during the repair stay");
        Assert.IsFalse(t.IsRepairing);
    }

    [Test]
    public void A_Building_Turret_Cannot_Be_Repaired_Or_Healed()
    {
        TurretCondition t = NewTurret();
        t.Damage(10f);
        Assert.AreEqual(0, t.RepairCost);
        Assert.IsFalse(t.TryStartRepair());
        Assert.AreEqual(0f, t.Heal(5f));
    }

    [Test]
    public void Healing_Stops_At_Full_Health_And_Full_Repair_Is_Free()
    {
        TurretCondition t = Finished();
        t.Damage(30f);
        Assert.AreEqual(5f, t.Heal(5f));
        Assert.AreEqual(25f, t.Heal(100f));
        Assert.IsFalse(t.IsDamaged);

        t.Damage(30f);
        t.TryStartRepair();
        t.RepairFull();
        Assert.IsFalse(t.IsDamaged);
        Assert.IsFalse(t.IsRepairing);
    }
}
