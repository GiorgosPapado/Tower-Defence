using UnityEngine;

/// <summary>
/// Plays the walk clip of an enemy's model and turns the model towards where it is going. Only the visual child is
/// rotated: the root (collider, position, scale) belongs to the simulation and is never written here.
/// </summary>
public class EnemyVisual : MonoBehaviour
{
    public Transform visual;
    public Animator animator;
    public float turnSpeed = 12f;

    private Vector3 lastPosition;

    private void Awake()
    {
        bool active = Presentation.Active;
        if (animator != null) animator.enabled = active;
        enabled = active;
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 step = transform.position - lastPosition;
        lastPosition = transform.position;
        step.y = 0f;
        if (visual == null || step.sqrMagnitude < 0.000001f) return;
        visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(step), Time.deltaTime * turnSpeed);
    }
}
