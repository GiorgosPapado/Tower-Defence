using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Campaign only: which turrets each map offers, by MapDefinition id. There is no save system, so the map alone
/// decides. Lists are in shop order (keys 1 to 6).
/// </summary>
public static class MapUnlocks
{
    private static readonly CampaignTurret[] Classic =
        { CampaignTurret.Standard, CampaignTurret.Missile, CampaignTurret.Laser };

    private static readonly CampaignTurret[] FromMap2 =
        Classic.Concat(new[] { CampaignTurret.RepairStation, CampaignTurret.Railgun }).ToArray();

    private static readonly CampaignTurret[] FromMap3 =
        FromMap2.Concat(new[] { CampaignTurret.Frost }).ToArray();

    // map3 to map5 are listed ahead of their map definitions
    private static readonly string[] Order = { "map1", "map2", "map3", "map4", "map5" };
    private static readonly CampaignTurret[][] ByOrder = { Classic, FromMap2, FromMap3, FromMap3, FromMap3 };

    /// <summary>The turrets of a map. Throws for an unknown id.</summary>
    public static IReadOnlyList<CampaignTurret> For(string mapId)
    {
        if (mapId == "classic") return Array.AsReadOnly(Classic);
        return Array.AsReadOnly(ByOrder[IndexOf(mapId)]);
    }

    public static bool Offers(string mapId, CampaignTurret kind) { return For(mapId).Contains(kind); }

    /// <summary>Turrets seen first on this map, for the "new" card. Empty on Map1: it has only the classic three.</summary>
    public static IReadOnlyList<CampaignTurret> NewOn(string mapId)
    {
        if (mapId == "classic") return new CampaignTurret[0];
        int i = IndexOf(mapId);
        return ByOrder[i].Except(i == 0 ? Classic : ByOrder[i - 1]).ToArray();
    }

    private static int IndexOf(string mapId)
    {
        int i = Array.IndexOf(Order, mapId);
        if (i < 0) throw new ArgumentException("unknown map id: " + mapId, nameof(mapId));
        return i;
    }
}
