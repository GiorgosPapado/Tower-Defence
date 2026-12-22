using System;

/// <summary>Removed = cancelled or sold; Destroyed = shot down. Both mean the pad is free.</summary>
public enum TurretState { Building, Ready, Upgrading, Destroyed, Removed }

/// <summary>What finished during a <see cref="TurretCondition.Tick"/>; several can finish in the same one.</summary>
[Flags]
public enum TurretTick { None = 0, Built = 1, Upgraded = 2, Repaired = 4 }

/// <summary>What one hit did. <see cref="Salvage"/> is money to pay the player, non-zero only on the killing hit.</summary>
public struct TurretHit
{
    public float Lost;
    public bool Destroyed;
    public int Salvage;
}

/// <summary>
/// Campaign only: one built turret's construction state and health. Plain C#: it never touches money, objects or the
/// clock. The caller pays prices before starting a step, pays out the returned refunds, and calls
/// <see cref="Tick"/> with game time (Time.deltaTime), so timers stop on pause and follow game speed.
/// </summary>
public sealed class TurretCondition
{
    private const float Tolerance = 1e-3f;

    private double elapsed;
    private int stepCost;
    private double repairElapsed;
    private float repairFraction;

    public TurretSpec Spec { get; private set; }
    public TurretState State { get; private set; }

    /// <summary>The level that works: it stays at the old one until an upgrade finishes.</summary>
    public int Level { get; private set; }

    /// <summary>Money spent on this turret, repairs not included.</summary>
    public int Spent { get; private set; }

    public float Health { get; private set; }
    public bool IsRepairing { get; private set; }

    /// <summary>A new turret, paid for and under construction. It has half of level 1 health.</summary>
    public TurretCondition(TurretSpec spec, int cost)
    {
        if (spec == null) throw new ArgumentNullException(nameof(spec));
        if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
        Spec = spec;
        State = TurretState.Building;
        Level = 1;
        Spent = stepCost = cost;
        Health = MaxHealth;
    }

    public bool OnPad { get { return State != TurretState.Destroyed && State != TurretState.Removed; } }

    /// <summary>Built at least once and still standing (an upgrading turret counts).</summary>
    public bool IsFinished { get { return State == TurretState.Ready || State == TurretState.Upgrading; } }

    /// <summary>Whether it may fire, slow or heal others. False while building or upgrading; repair does not stop it.</summary>
    public bool CanAct { get { return State == TurretState.Ready; } }

    public float MaxHealth
    {
        get
        {
            float full = Spec.MaxHealth(Level);
            return State == TurretState.Building ? full * TurretSpec.UnfinishedHealthFactor : full;
        }
    }

    public float HealthFraction { get { return Health / MaxHealth; } }

    /// <summary>Whether to show the health bar.</summary>
    public bool IsDamaged { get { return OnPad && Health < MaxHealth; } }

    private bool InStep { get { return State == TurretState.Building || State == TurretState.Upgrading; } }

    /// <summary>Length of the running build or upgrade, 0 if none.</summary>
    public float StepSeconds
    {
        get { return InStep ? Spec.SecondsFor(State == TurretState.Building ? 1 : Level + 1) : 0f; }
    }

    public float SecondsLeft { get { return InStep ? (float)Math.Max(0.0, StepSeconds - elapsed) : 0f; } }

    /// <summary>0 to 1 for the progress ring; 1 when nothing is running.</summary>
    public float Progress { get { return InStep ? 1f - SecondsLeft / StepSeconds : 1f; } }

    public float RepairSecondsLeft
    {
        get { return IsRepairing ? (float)Math.Max(0.0, TurretRules.RepairSeconds - repairElapsed) : 0f; }
    }

    /// <summary>Starts the upgrade; the caller has checked and takes <paramref name="cost"/> only if this is true.</summary>
    public bool TryStartUpgrade(int cost)
    {
        if (State != TurretState.Ready || Level >= TurretSpec.MaxLevel || cost < 0) return false;
        State = TurretState.Upgrading;
        stepCost = cost;
        Spent += cost;
        elapsed = 0;
        return true;
    }

    /// <summary>What cancelling would pay back now; 0 when nothing is being built or upgraded.</summary>
    public int CancelValue { get { return InStep ? TurretRules.CancelRefund(stepCost, HealthFraction) : 0; } }

    /// <summary>
    /// Cancels the unfinished step. A new turret is removed; an upgrading one is Ready again at its old level with
    /// its health as it is.
    /// </summary>
    public bool TryCancel(out int refund)
    {
        refund = CancelValue;
        if (!InStep) return false;
        if (State == TurretState.Building) Leave(TurretState.Removed);
        else
        {
            Spent -= stepCost;
            State = TurretState.Ready;
        }
        return true;
    }

    public int SellValue { get { return OnPad ? TurretRules.SellValue(Spent, HealthFraction) : 0; } }

    /// <summary>Removes the turret and returns what to pay; 0 if it is gone already.</summary>
    public int Sell()
    {
        int value = SellValue;
        if (OnPad) Leave(TurretState.Removed);
        return value;
    }

    public TurretHit Damage(float amount)
    {
        var hit = new TurretHit();
        if (!OnPad || amount <= 0f) return hit;
        float before = Health;
        Health = TurretRules.HealthAfterHit(before, MaxHealth, amount, IsFinished);
        hit.Lost = before - Health;
        if (Health <= 0f)
        {
            hit.Destroyed = true;
            hit.Salvage = TurretRules.Salvage(Spent);
            Leave(TurretState.Destroyed);
        }
        return hit;
    }

    /// <summary>Price of a full repair now; 0 when unhurt or not repairable.</summary>
    public int RepairCost
    {
        get { return IsFinished && !IsRepairing ? TurretRules.RepairCost(Spent, HealthFraction) : 0; }
    }

    /// <summary>
    /// Starts a paid repair of the damage there is now; it arrives after <see cref="TurretRules.RepairSeconds"/>.
    /// False while building, when unhurt or while one is running. Read <see cref="RepairCost"/> before calling.
    /// </summary>
    public bool TryStartRepair()
    {
        if (!IsFinished || IsRepairing || !IsDamaged) return false;
        IsRepairing = true;
        repairFraction = 1f - HealthFraction;
        repairElapsed = 0;
        return true;
    }

    /// <summary>Instant healing (Repair station). Unfinished turrets get none. Returns the health gained.</summary>
    public float Heal(float amount)
    {
        if (!IsFinished || amount <= 0f) return 0f;
        float before = Health;
        Health = Math.Min(MaxHealth, Health + amount);
        if (MaxHealth - Health < Tolerance) Health = MaxHealth;
        return Health - before;
    }

    /// <summary>Free full repair (Supply drop), also for a turret under construction.</summary>
    public void RepairFull()
    {
        if (!OnPad) return;
        Health = MaxHealth;
        IsRepairing = false;
    }

    public TurretTick Tick(float deltaTime)
    {
        TurretTick done = TurretTick.None;
        if (!OnPad || deltaTime <= 0f) return done;

        if (InStep)
        {
            elapsed += deltaTime;
            if (elapsed >= StepSeconds - Tolerance) done |= FinishStep();
        }

        if (IsRepairing)
        {
            repairElapsed += deltaTime;
            if (repairElapsed >= TurretRules.RepairSeconds - Tolerance)
            {
                IsRepairing = false;
                Heal(repairFraction * MaxHealth);
                done |= TurretTick.Repaired;
            }
        }
        return done;
    }

    // the health fraction carries over to the new maximum
    private TurretTick FinishStep()
    {
        bool built = State == TurretState.Building;
        bool full = Health >= MaxHealth;
        float fraction = HealthFraction;
        if (!built) Level++;
        State = TurretState.Ready;
        Health = full ? MaxHealth : fraction * MaxHealth;
        elapsed = 0;
        return built ? TurretTick.Built : TurretTick.Upgraded;
    }

    private void Leave(TurretState state)
    {
        State = state;
        IsRepairing = false;
        if (state == TurretState.Destroyed) Health = 0f;
    }
}
