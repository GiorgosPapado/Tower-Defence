using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The roads of a campaign map: named routes, each a spawn point, corner waypoints and the shared exit (the last point).
/// Lives in campaign scenes only. Enemies read it through <see cref="RouteMovement"/>; the classic game never sees it
/// (it has WayPoints instead), so the two cannot disturb each other.
/// </summary>
public class RouteSet : MonoBehaviour
{
    [Serializable]
    public class Route
    {
        public string name;
        /// <summary>Spawn point first, then every corner, the exit last.</summary>
        public Vector3[] points;

        public int LastIndex { get { return points.Length - 1; } }

        public float Length
        {
            get
            {
                float d = 0f;
                for (int i = 0; i + 1 < points.Length; i++) d += Vector3.Distance(points[i], points[i + 1]);
                return d;
            }
        }

        /// <summary>Distance still to walk from a position that is heading for points[next].</summary>
        public float Remaining(Vector3 position, int next)
        {
            float d = Vector3.Distance(position, points[next]);
            for (int i = next; i < points.Length - 1; i++) d += Vector3.Distance(points[i], points[i + 1]);
            return d;
        }
    }

    public Route[] routes;

    /// <summary>The set of the loaded campaign scene; null in classic scenes.</summary>
    public static RouteSet Current { get; private set; }

    private int claimed;
    // route name per enemy of the current wave, in the order the spawner creates them; null entries alternate
    private readonly Queue<string> authored = new Queue<string>();

    private void OnEnable() { GameEvents.WaveStarted += Plan; }
    private void OnDisable() { GameEvents.WaveStarted -= Plan; }

    /// <summary>The spawner raises WaveStarted before its first enemy: line up the authored route of every enemy.</summary>
    private void Plan(int wave)
    {
        authored.Clear();
        CampaignRules rules = CampaignRules.Current;
        if (rules == null) return;
        MapDefinition def = rules.Definition;
        if (wave < 1 || wave > def.waves.Length) return;
        foreach (MapDefinition.GroupSpec g in def.waves[wave - 1])
            for (int i = 0; i < g.count; i++) authored.Enqueue(g.route);
    }

    private void Awake()
    {
        Current = this;
        claimed = 0;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public Route Find(string routeName)
    {
        foreach (Route r in routes) if (r.name == routeName) return r;
        return null;
    }

    /// <summary>The route of the next enemy to spawn: the one its wave group names, else round robin.</summary>
    public Route Claim()
    {
        string name = authored.Count > 0 ? authored.Dequeue() : null;
        int turn = claimed++;
        Route named = name == null || name == "alternate" ? null : Find(name);
        return named ?? routes[turn % routes.Length];
    }
}
