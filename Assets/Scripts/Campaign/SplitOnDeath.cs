using UnityEngine;

/// <summary>
/// Campaign only: sits on a Splitter. When it is killed (not when it leaks) its children appear at once, so the
/// spawner never sees an empty map in between. The rules are in <see cref="SplitRules"/>.
/// </summary>
[RequireComponent(typeof(RouteMovement))]
public class SplitOnDeath : MonoBehaviour
{
    // the children share one position; only what the player sees is moved apart
    private const float Spread = 0.6f;

    /// <summary>The map's Swarm.</summary>
    public Transform child;

    private Enemies enemy;

    private void Awake()
    {
        enemy = GetComponent<Enemies>();
        GameEvents.EnemyKilled += OnKilled;
    }

    // not OnDisable: Destroy calls that at once, before the kill is announced
    private void OnDestroy() { GameEvents.EnemyKilled -= OnKilled; }

    private void OnKilled(Enemies killed)
    {
        if (killed != enemy) return;
        SpawnState<WaveModifier> parent = GetComponent<RouteMovement>().State();
        SpawnState<WaveModifier>[] children = SplitRules.Children(RobotSpec.SplitterName, parent.Modifier.PowersOff, parent);
        for (int i = 0; i < children.Length; i++)
        {
            Transform robot = RouteMovement.Continue(child, children[i]).transform;
            Vector3 aside = Quaternion.Euler(0f, 360f * i / children.Length, 0f) * Vector3.forward * Spread;
            foreach (Transform part in robot) part.position += aside;
        }
    }
}
