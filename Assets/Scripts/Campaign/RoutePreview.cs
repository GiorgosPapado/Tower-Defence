using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// Maps with more than one spawn: the next-wave line says which spawn each group enters by, and the labels over those
/// spawns light up. Text comes from the map definition, the same data RouteSet uses to send the enemies.
/// </summary>
public class RoutePreview : MonoBehaviour
{
    public WaveSpawner spawner;
    public WavePanel panel;
    /// <summary>One label per route, in the definition's order.</summary>
    public TMP_Text[] markers;

    private int shown = -1;
    private bool shownOff;
    private string line = "";

    private static string Spawn(MapDefinition.GroupSpec g)
    {
        return string.IsNullOrEmpty(g.route) || g.route == "alternate" ? "BOTH" : g.route.ToUpperInvariant();
    }

    /// <summary>The route names (upper case) a wave enters by; "BOTH" for a split group. waveIndex counts from zero.</summary>
    public static List<string> Spawns(MapDefinition def, int waveIndex)
    {
        return def.waves[waveIndex].Select(Spawn).Distinct().ToList();
    }

    /// <summary>"NORTH: 10 Swarm + 1 Boss    SOUTH: 3 Plated".</summary>
    public static string Describe(MapDefinition def, int waveIndex)
    {
        return string.Join("    ", Spawns(def, waveIndex).Select(spawn => spawn + ": "
            + string.Join(" + ", def.waves[waveIndex].Where(g => Spawn(g) == spawn).Select(g => g.count + " " + g.enemy))));
    }

    /// <summary>The whole next-wave line: the spawns, then which robots of that wave hit turrets.</summary>
    public static string Line(MapDefinition def, int waveIndex, bool powersOff = false)
    {
        string attackers = powersOff ? "" : AttackPreview.Describe(def.waves[waveIndex].Select(g => g.enemy));
        return "Next  " + Describe(def, waveIndex) + (attackers.Length == 0 ? ""
            : "  |  <color=#" + ColorUtility.ToHtmlStringRGB(Theme.Danger) + ">" + attackers + "</color>");
    }

    // after WavePanel.Update, which writes the plain preview when the wave changes
    private void LateUpdate()
    {
        CampaignRules rules = CampaignRules.Current;
        if (rules == null || spawner == null || panel == null) return;
        MapDefinition def = rules.Definition;
        int next = spawner.WaveNumber;
        // a Short circuit result (or its reroll) takes the attack warning away
        DicePanel dice = DicePanel.Current;
        bool powersOff = dice != null && dice.Dice != null && dice.Dice.ModifierFor(next + 1).PowersOff;
        if (next != shown || powersOff != shownOff)
        {
            shown = next;
            shownOff = powersOff;
            bool more = next < def.waves.Length;
            line = more ? Line(def, next, powersOff) : null;
            List<string> spawns = more ? Spawns(def, next) : new List<string>();
            for (int i = 0; markers != null && i < markers.Length; i++)
            {
                bool lit = spawns.Contains("BOTH") || spawns.Contains(def.routes[i].name.ToUpperInvariant());
                markers[i].color = lit ? Theme.Gold : Theme.Muted;
            }
        }
        if (line != null) panel.preview.text = line;
    }
}
