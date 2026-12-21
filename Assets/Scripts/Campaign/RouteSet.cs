using System;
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

    /// <summary>
    /// The route of the next enemy to spawn. Phase 2a maps have one route; with several, enemies alternate by spawn index
    /// (round robin). Authored per group routes come with the two-spawn map.
    /// </summary>
    public Route Claim()
    {
        return routes[claimed++ % routes.Length];
    }
}
