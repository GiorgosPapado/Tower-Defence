using System;

/// <summary>
/// Where a robot is and what its wave did to it: all that a split-off robot takes over from its parent.
/// <typeparamref name="TModifier"/> is the dice effect of the parent's wave.
/// </summary>
public struct SpawnState<TModifier>
{
    /// <summary>Route name in the RouteSet.</summary>
    public string Route;

    /// <summary>Index of the route point the robot is heading for.</summary>
    public int NextPoint;

    public float X, Y, Z;

    public TModifier Modifier;

    public SpawnState(string route, int nextPoint, float x, float y, float z, TModifier modifier)
    {
        Route = route;
        NextPoint = nextPoint;
        X = x;
        Y = y;
        Z = z;
        Modifier = modifier;
    }
}

/// <summary>
/// Campaign only: what a killed Splitter leaves behind. Plain C#. The children start from the parent's state, so they
/// must not take a route from the wave's queue (RouteSet.Claim). Their base numbers are the map's Swarm.
/// </summary>
public static class SplitRules
{
    public const string ChildName = "Swarm";

    public const int ChildCount = 3;

    /// <summary>
    /// One state per child of a killed robot; empty if it does not split or its powers are off. Call on a kill only,
    /// not when the robot reaches the exit.
    /// </summary>
    public static SpawnState<TModifier>[] Children<TModifier>(string enemy, bool powersOff, SpawnState<TModifier> parent)
    {
        if (RobotPowers.Of(enemy, powersOff) != RobotPower.Split) return Array.Empty<SpawnState<TModifier>>();
        var children = new SpawnState<TModifier>[ChildCount];
        for (int i = 0; i < children.Length; i++) children[i] = parent;
        return children;
    }
}
