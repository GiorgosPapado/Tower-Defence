using UnityEngine;

/// <summary>
/// Plays the walk clip of an enemy's model, turns the model towards where it is going, and hands it over to an
/// EnemyWreck when the enemy dies. Only the visual child is touched: the root (collider, position, scale) belongs to
/// the simulation and is never written here.
/// </summary>
public class EnemyVisual : MonoBehaviour
{
    public Transform visual;
    public Animator animator;
    public AnimationClip deathClip;   // null when the rig has no power-down clip
    public float turnSpeed = 12f;

    private Vector3 lastPosition;
    private Enemies enemy;
    private bool moved;

    private void Awake()
    {
        bool active = Presentation.Active;
        if (animator != null) animator.enabled = active;
        enabled = active;
        lastPosition = transform.position;
    }

    private void Start()
    {
        enemy = GetComponent<Enemies>();
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 step = transform.position - lastPosition;
        lastPosition = transform.position;
        step.y = 0f;
        // a slowed robot also walks slower
        if (animator != null && enemy != null && enemy.startSpeed > 0f) animator.speed = enemy.speed / enemy.startSpeed;
        if (visual == null || step.sqrMagnitude < 0.000001f) return;
        Quaternion heading = Quaternion.LookRotation(step);
        visual.rotation = moved ? Quaternion.Slerp(visual.rotation, heading, Time.deltaTime * turnSpeed) : heading;
        moved = true;
    }

    /// <summary>Detaches the model so it can outlive the enemy object. The enemy is destroyed right afterwards.</summary>
    public void Wreck()
    {
        if (!enabled || visual == null) return;
        visual.SetParent(null, true);
        visual.gameObject.AddComponent<EnemyWreck>().Play(animator, deathClip);
        visual = null;
        enabled = false;
    }
}
