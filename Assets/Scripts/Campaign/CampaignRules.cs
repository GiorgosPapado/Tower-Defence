using UnityEngine;

/// <summary>
/// Marks a scene as a campaign map and records which definition built it. Campaign scenes have no BuilderController,
/// no WayPoints and no classic waves; everything map specific (routes, pads, prices, waves) comes from the definition.
/// Later phases hang the campaign-only rules (early-call bonus, first-wave wait, stars) on this object.
/// </summary>
public class CampaignRules : MonoBehaviour
{
    public string mapId;

    public static CampaignRules Current { get; private set; }

    private void Awake() { Current = this; }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public MapDefinition Definition { get { return MapDefinition.ById(mapId); } }
}
