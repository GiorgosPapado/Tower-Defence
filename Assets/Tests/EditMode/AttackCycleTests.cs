using NUnit.Framework;

/// <summary>
/// Pins the turret attack of campaign enemies: numbers, target choice, charge, cooldown, cancel and preview marks
/// (pure C#, no scenes needed). Run: Unity -runTests -testPlatform EditMode -testFilter AttackCycleTests
/// </summary>
public class AttackCycleTests
{
    private static TurretCondition Finished(CampaignTurret kind = CampaignTurret.Standard)
    {
        var turret = new TurretCondition(TurretSpec.For(kind), 100);
        turret.Tick(turret.StepSeconds);
        return turret;
    }

    private static AttackCandidate[] At(float distance, TurretCondition turret)
    {
        return new[] { new AttackCandidate(turret, distance) };
    }

    // starts a charge on the turret without advancing it
    private static AttackCycle Charging(AttackSpec spec, TurretCondition turret)
    {
        var cycle = new AttackCycle(spec);
        cycle.Tick(0.5f, At(1f, turret));
        return cycle;
    }

    [Test]
    public void Spec_Numbers()
    {
        Assert.AreEqual(7f, AttackSpec.Raider.Range);
        Assert.AreEqual(2f, AttackSpec.Raider.ChargeSeconds);
        Assert.AreEqual(40f, AttackSpec.Raider.Damage);
        Assert.AreEqual(4f, AttackSpec.Raider.IntervalSeconds);
        Assert.AreEqual(10f, AttackSpec.Siege.Range);
        Assert.AreEqual(3f, AttackSpec.Siege.ChargeSeconds);
        Assert.AreEqual(70f, AttackSpec.Siege.Damage);
        Assert.AreEqual(4f, AttackSpec.Siege.IntervalSeconds);
    }

    [Test]
    public void No_Single_Hit_Destroys_A_Full_Health_Finished_Turret()
    {
        foreach (CampaignTurret kind in System.Enum.GetValues(typeof(CampaignTurret)))
        {
            TurretCondition turret = Finished(kind);
            Assert.IsFalse(turret.Damage(AttackSpec.Siege.Damage).Destroyed, kind.ToString());
        }
    }

    [Test]
    public void Shot_Lands_After_The_Charge_With_Exact_Damage()
    {
        TurretCondition turret = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        Assert.AreSame(turret, cycle.Target);
        Assert.AreEqual(2f, cycle.ChargeSecondsLeft);

        Assert.IsFalse(cycle.Tick(1.5f, At(1f, turret)).Fired);
        Assert.AreEqual(0.75f, cycle.ChargeProgress, 1e-4f);
        Assert.AreEqual(100f, turret.Health);

        AttackShot shot = cycle.Tick(0.5f, At(1f, turret));
        Assert.IsTrue(shot.Fired);
        Assert.AreSame(turret, shot.Target);
        Assert.AreEqual(40f, shot.Hit.Lost);
        Assert.AreEqual(60f, turret.Health);
        Assert.IsFalse(cycle.IsCharging);
        Assert.AreEqual(0f, cycle.ChargeProgress);
    }

    [TestCase(7f, true)]
    [TestCase(7.01f, false)]
    [TestCase(float.NaN, false)]
    public void Raider_Charges_Only_Within_Range(float distance, bool charges)
    {
        var cycle = new AttackCycle(AttackSpec.Raider);
        cycle.Tick(0.1f, At(distance, Finished()));
        Assert.AreEqual(charges, cycle.IsCharging);
    }

    [Test]
    public void Walking_Out_Of_Range_Does_Not_Cancel()
    {
        TurretCondition turret = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        Assert.IsTrue(cycle.Tick(2f, At(50f, turret)).Fired);
    }

    [Test]
    public void Shots_Are_One_Interval_Apart()
    {
        TurretCondition turret = Finished(CampaignTurret.Laser);
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        int shots = 0;
        // 0.25 is exact in binary: shots at ticks 8, 24 and 40 after the lock
        for (int i = 1; i <= 40; i++)
        {
            turret.RepairFull();
            if (!cycle.Tick(0.25f, At(1f, turret)).Fired) continue;
            Assert.AreEqual(8 + 16 * shots, i);
            shots++;
        }
        Assert.AreEqual(3, shots);
    }

    [Test]
    public void A_Paused_Game_Does_Not_Charge()
    {
        TurretCondition turret = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        cycle.Tick(0f, At(1f, turret));
        Assert.AreEqual(2f, cycle.ChargeSecondsLeft);
    }

    [Test]
    public void Killing_The_Attacker_Cancels_The_Shot_For_Good()
    {
        TurretCondition turret = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        cycle.AttackerGone();
        Assert.IsFalse(cycle.IsCharging);
        Assert.IsFalse(cycle.Tick(10f, At(1f, turret)).Fired);
        Assert.IsFalse(cycle.IsCharging);
        Assert.AreEqual(100f, turret.Health);
    }

    [Test]
    public void Selling_The_Target_Cancels_Even_While_Paused()
    {
        TurretCondition turret = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        turret.Sell();
        Assert.IsFalse(cycle.Tick(0f, At(1f, turret)).Fired);
        Assert.IsFalse(cycle.IsCharging);
    }

    [Test]
    public void A_Lost_Target_Costs_No_Cooldown_And_The_Next_Charge_Starts_From_Zero()
    {
        TurretCondition first = Finished();
        TurretCondition second = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, first);
        cycle.Tick(1.5f, At(1f, first));
        first.Sell();
        Assert.IsFalse(cycle.Tick(1f, At(1f, second)).Fired);
        Assert.AreSame(second, cycle.Target);
        Assert.AreEqual(2f, cycle.ChargeSecondsLeft);
    }

    [Test]
    public void The_Lock_Holds_When_A_Nearer_Turret_Appears()
    {
        TurretCondition first = Finished();
        TurretCondition nearer = Finished();
        AttackCycle cycle = Charging(AttackSpec.Raider, first);
        AttackShot shot = cycle.Tick(2f, new[] { new AttackCandidate(first, 1f), new AttackCandidate(nearer, 0.5f) });
        Assert.AreSame(first, shot.Target);
        Assert.AreEqual(100f, nearer.Health);
    }

    [Test]
    public void The_Killing_Shot_Reports_Salvage_And_The_Turret_Is_Not_Chosen_Again()
    {
        TurretCondition turret = Finished();
        turret.Damage(70f);
        AttackCycle cycle = Charging(AttackSpec.Raider, turret);
        AttackShot shot = cycle.Tick(2f, At(1f, turret));
        Assert.IsTrue(shot.Hit.Destroyed);
        Assert.AreEqual(30, shot.Hit.Salvage);
        cycle.Tick(5f, At(1f, turret));
        Assert.IsFalse(cycle.IsCharging);
    }

    [Test]
    public void Target_Is_The_Nearest_Then_The_Weakest_Then_The_First()
    {
        TurretCondition healthy = Finished();
        TurretCondition hurt = Finished();
        hurt.Damage(10f);
        TurretCondition sold = Finished();
        sold.Sell();
        TurretCondition alsoHealthy = Finished();
        var building = new TurretCondition(TurretSpec.For(CampaignTurret.Standard), 100);

        Assert.AreSame(healthy, AttackCycle.ChooseTarget(new[]
            { new AttackCandidate(sold, 1f), new AttackCandidate(hurt, 3f), new AttackCandidate(healthy, 2f) }, 7f));
        Assert.AreSame(hurt, AttackCycle.ChooseTarget(new[]
            { new AttackCandidate(healthy, 2f), new AttackCandidate(hurt, 2f) }, 7f));
        Assert.AreSame(healthy, AttackCycle.ChooseTarget(new[]
            { new AttackCandidate(healthy, 2f), new AttackCandidate(alsoHealthy, 2f) }, 7f));
        Assert.AreSame(building, AttackCycle.ChooseTarget(At(2f, building), 7f));
        Assert.IsNull(AttackCycle.ChooseTarget(At(8f, healthy), 7f));
        Assert.IsNull(AttackCycle.ChooseTarget(null, 7f));
    }

    [Test]
    public void Preview_Marks_Only_Attackers()
    {
        string[] wave = { "Grunt", "Raider", "Siege walker", "Raider", "Boss" };
        CollectionAssert.AreEqual(new[] { "Raider", "Siege walker" }, AttackPreview.Attackers(wave));
        CollectionAssert.AreEqual(new[] { "Raider", "Siege walker", "Boss" }, AttackPreview.Attackers(wave, true));
        Assert.AreEqual("Raider, Siege walker: hits turrets", AttackPreview.Describe(wave));
        Assert.AreEqual("", AttackPreview.Describe(new[] { "Grunt", "Boss" }));
        Assert.AreSame(AttackSpec.Siege, AttackSpec.For("Boss", true));
        Assert.IsNull(AttackSpec.For("Boss"));
    }
}
