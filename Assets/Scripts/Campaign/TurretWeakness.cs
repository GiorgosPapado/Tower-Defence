using System;

/// <summary>Campaign only: the one line the turret panel shows about each turret's weakness.</summary>
public static class TurretWeakness
{
    // in CampaignTurret order
    private static readonly string[] Lines =
    {
        "Weak against armour.",
        "Slow reload: fast robots slip past.",
        "Short range, one target at a time.",
        "No damage, and it takes up a pad.",
        "Slow to reload and fragile.",
        "No damage on its own.",
    };

    public static string For(CampaignTurret kind)
    {
        if ((int)kind < 0 || (int)kind >= Lines.Length) throw new ArgumentOutOfRangeException(nameof(kind));
        return Lines[(int)kind];
    }
}
