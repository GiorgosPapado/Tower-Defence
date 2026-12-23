using System.Collections.Generic;

/// <summary>
/// Campaign only: which enemies of a wave the next-wave preview marks as attackers. Plain C#: pass the enemy names of
/// the upcoming wave's groups.
/// </summary>
public static class AttackPreview
{
    public const string Mark = "hits turrets";

    public static bool HitsTurrets(string enemy, bool bossAttacks = false)
    {
        return AttackSpec.For(enemy, bossAttacks) != null;
    }

    /// <summary>The attacking enemy types of a wave, each once, in the order they first appear.</summary>
    public static List<string> Attackers(IEnumerable<string> waveEnemies, bool bossAttacks = false)
    {
        var found = new List<string>();
        foreach (string enemy in waveEnemies)
            if (HitsTurrets(enemy, bossAttacks) && !found.Contains(enemy)) found.Add(enemy);
        return found;
    }

    /// <summary>"Raider, Siege walker: hits turrets"; empty when the wave has no attacker.</summary>
    public static string Describe(IEnumerable<string> waveEnemies, bool bossAttacks = false)
    {
        List<string> attackers = Attackers(waveEnemies, bossAttacks);
        return attackers.Count == 0 ? "" : string.Join(", ", attackers) + ": " + Mark;
    }
}
