using System;
using System.Collections.Generic;

/// <summary>A turret an attacker could shoot, and how far from that attacker it stands.</summary>
public struct AttackCandidate
{
    public TurretCondition Turret;
    public float Distance;

    public AttackCandidate(TurretCondition turret, float distance)
    {
        Turret = turret;
        Distance = distance;
    }
}

/// <summary>What one tick fired. <see cref="Hit"/> carries the salvage to pay when the shot destroyed the turret.</summary>
public struct AttackShot
{
    public bool Fired;
    public TurretCondition Target;
    public TurretHit Hit;
}

/// <summary>
/// Campaign only: one attacker's charge, shot and cooldown. Plain C#: the caller measures distances and calls
/// <see cref="Tick"/> with game time. Range decides only where a charge starts: once locked, the shot lands even if the
/// attacker walks on, unless the attacker or the target goes first. A cancelled charge costs no cooldown.
/// </summary>
public sealed class AttackCycle
{
    private const float Tolerance = 1e-3f;

    private double charged;
    private double wait;

    public AttackSpec Spec { get; private set; }

    /// <summary>The turret being charged at (where the aiming line points); null when not charging.</summary>
    public TurretCondition Target { get; private set; }

    public bool AttackerAlive { get; private set; }

    public bool IsCharging { get { return Target != null; } }

    public float ChargeSecondsLeft
    {
        get { return IsCharging ? (float)Math.Max(0.0, Spec.ChargeSeconds - charged) : 0f; }
    }

    /// <summary>0 to 1 while charging, 0 otherwise.</summary>
    public float ChargeProgress { get { return IsCharging ? 1f - ChargeSecondsLeft / Spec.ChargeSeconds : 0f; } }

    public AttackCycle(AttackSpec spec)
    {
        if (spec == null) throw new ArgumentNullException(nameof(spec));
        Spec = spec;
        AttackerAlive = true;
    }

    /// <summary>The attacker was killed or reached the exit: cancels the charge for good.</summary>
    public void AttackerGone()
    {
        AttackerAlive = false;
        Target = null;
    }

    /// <summary>
    /// The nearest turret still on its pad within range, finished or not; a tie goes to the one with less health, then
    /// to the earlier one in the list. Null if there is none.
    /// </summary>
    public static TurretCondition ChooseTarget(IReadOnlyList<AttackCandidate> candidates, float range)
    {
        TurretCondition best = null;
        float bestDistance = 0f;
        for (int i = 0; candidates != null && i < candidates.Count; i++)
        {
            TurretCondition turret = candidates[i].Turret;
            float distance = candidates[i].Distance;
            if (turret == null || !turret.OnPad || !(distance <= range)) continue;
            bool closer = best == null || distance < bestDistance
                || (distance == bestDistance && turret.Health < best.Health);
            if (!closer) continue;
            best = turret;
            bestDistance = distance;
        }
        return best;
    }

    /// <summary>
    /// Advances by game time. The tick that starts a charge adds no time to it. At most one shot per tick; the damage
    /// is already applied to the returned target.
    /// </summary>
    public AttackShot Tick(float deltaTime, IReadOnlyList<AttackCandidate> candidates)
    {
        var shot = new AttackShot();
        if (!AttackerAlive) return shot;
        // before the pause check, so selling a targeted turret while paused drops the aim at once
        if (Target != null && !Target.OnPad) Target = null;
        if (!(deltaTime > 0f)) return shot;

        wait -= deltaTime;
        if (Target == null)
        {
            if (wait > Tolerance) return shot;
            Target = ChooseTarget(candidates, Spec.Range);
            charged = 0;
            return shot;
        }

        charged += deltaTime;
        if (charged < Spec.ChargeSeconds - Tolerance) return shot;

        shot.Fired = true;
        shot.Target = Target;
        shot.Hit = Target.Damage(Spec.Damage);
        wait = Math.Max(0f, Spec.IntervalSeconds - Spec.ChargeSeconds);
        Target = null;
        return shot;
    }
}
