using UnityEngine;

/// <summary>Tracer or missile trail: points the shell model along its flight and leaves smoke behind a missile.</summary>
public class BulletTrail : MonoBehaviour
{
    public TrailRenderer trail;
    public Transform shell;
    public bool smoke;

    private Vector3 last;
    private float nextPuff;

    private void Awake()
    {
        bool active = Presentation.Active;
        if (trail != null) trail.enabled = active;
        enabled = active;
        last = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 step = transform.position - last;
        last = transform.position;
        if (shell != null && step.sqrMagnitude > 0.000001f) shell.rotation = Quaternion.LookRotation(step);
        if (!smoke || Time.time < nextPuff || VfxDirector.Instance == null) return;
        nextPuff = Time.time + 0.025f;
        VfxDirector.Instance.Smoke(transform.position);
    }
}
