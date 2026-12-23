/// <summary>The three special powers.</summary>
public enum RobotPower { None, Attack, Heal, Split }

/// <summary>
/// Campaign only: which special power a robot has when it spawns. Plain C#. <c>powersOff</c> is the dice effect of the
/// robot's own wave (Short circuit): it switches off all three powers for that robot's whole life.
/// </summary>
public static class RobotPowers
{
    public static RobotPower Of(string enemy, bool powersOff = false, bool bossAttacks = false)
    {
        if (powersOff) return RobotPower.None;
        if (enemy == RobotSpec.MedicName) return RobotPower.Heal;
        if (enemy == RobotSpec.SplitterName) return RobotPower.Split;
        return AttackSpec.For(enemy, bossAttacks) != null ? RobotPower.Attack : RobotPower.None;
    }

    /// <summary>The turret attack of a robot; null if it has none or its powers are off.</summary>
    public static AttackSpec Attack(string enemy, bool powersOff = false, bool bossAttacks = false)
    {
        return powersOff ? null : AttackSpec.For(enemy, bossAttacks);
    }
}
