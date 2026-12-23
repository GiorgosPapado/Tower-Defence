using System;
using UnityEngine;

/// <summary>
/// Campaign only: the turrets this map offers, in key order (MapUnlocks). The shared Shop stays fixed to the classic
/// three; the first three blueprints here are the same objects.
/// </summary>
public class CampaignShop : MonoBehaviour
{
    [Serializable]
    public class Item
    {
        public CampaignTurret kind;
        public TurretBlueprint blueprint;
    }

    public Item[] items;

    /// <summary>The blueprint of a turret, or null when this map does not offer it.</summary>
    public TurretBlueprint Blueprint(CampaignTurret kind)
    {
        Item item = Array.Find(items, i => i.kind == kind);
        return item != null ? item.blueprint : null;
    }
}
