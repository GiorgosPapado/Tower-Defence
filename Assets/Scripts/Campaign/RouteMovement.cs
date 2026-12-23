using UnityEngine;

/// <summary>
/// Campaign replacement for EnemyMovement: follows its own route from the RouteSet, sets distanceToGoal along that
/// route (so First/Last targeting stays correct) and leaks at the exit. It never reads WayPoints.points, so a static
/// path left over from a classic scene cannot affect it.
/// </summary>
[RequireComponent(typeof(Enemies))]
public class RouteMovement : MonoBehaviour
{
    private Enemies enemy;
    private RouteSet.Route route;
    private int next;

    // set only while Continue creates a robot
    private static SpawnState<WaveModifier>? inherited;
    private bool continued;

    public string RouteName { get { return route != null ? route.name : ""; } }

    /// <summary>Where this robot is on its route and what its wave did to it.</summary>
    public SpawnState<WaveModifier> State()
    {
        Vector3 at = transform.position;
        WaveModifier modifier = TryGetComponent(out WaveEffect effect) ? effect.Modifier : WaveModifier.None;
        return new SpawnState<WaveModifier>(route.name, next, at.x, at.y, at.z, modifier);
    }

    /// <summary>A robot that goes on from another's state: it takes no route from the wave's queue and no new dice effect.</summary>
    public static RouteMovement Continue(Transform prefab, SpawnState<WaveModifier> state)
    {
        inherited = state;
        Transform robot;
        try { robot = Instantiate(prefab, new Vector3(state.X, state.Y, state.Z), Quaternion.identity); }
        finally { inherited = null; }
        WaveEffect.Apply(robot.GetComponent<Enemies>(), state.Modifier);
        return robot.GetComponent<RouteMovement>();
    }

    private void Awake()
    {
        enemy = GetComponent<Enemies>();
        RouteSet set = RouteSet.Current;
        if (set == null)
        {
            Debug.LogError("RouteMovement needs a RouteSet in the scene");
            enabled = false;
            return;
        }
        if (inherited.HasValue)
        {
            continued = true;
            route = set.Find(inherited.Value.Route);
            next = inherited.Value.NextPoint;
            enemy.distanceToGoal = route.Remaining(transform.position, next);
            return;
        }
        route = set.Claim();
        // the unchanged WaveSpawner put the enemy at its own spawn point: move it to the start of its route in the same frame
        transform.position = route.points[0];
        next = 1;
        enemy.distanceToGoal = route.Remaining(transform.position, next);
    }

    // after every Awake, so the wave die changes the robot's final numbers
    private void Start()
    {
        if (!continued && DicePanel.Current != null) DicePanel.Current.Apply(enemy);
    }

    private void Update()
    {
        if (enemy.IsDead) return;

        // MoveTowards never overshoots, so enemies cannot orbit a waypoint at high speed.
        transform.position = Vector3.MoveTowards(transform.position, route.points[next], enemy.speed * Time.deltaTime);

        if ((transform.position - route.points[next]).sqrMagnitude <= 0.0025f)
        {
            if (next >= route.LastIndex)
            {
                enemy.Leak();
                return;
            }
            next++;
        }

        enemy.distanceToGoal = route.Remaining(transform.position, next);
    }
}
