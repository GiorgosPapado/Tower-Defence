using UnityEngine;

/// <summary>
/// Turret feedback: scale-in when built, recoil on each shot, and the glow of a laser beam. Only the model parts are
/// scaled and moved. The turret root, the rotating head and the fire point are never written.
/// </summary>
public class TurretVisual : MonoBehaviour
{
    private const float BuildTime = 0.35f;

    public Transform weapon;          // child of the head that holds the gun model
    public Transform[] parts;         // model parts that grow in when built
    public LineRenderer halo;         // wider, fainter copy of the laser beam
    public Transform hitGlow;

    private Turret turret;
    private Vector3[] sizes;
    private Vector3 rest;
    private float age;
    private float recoil;
    private float nextSpark;
    private float beamWidth;

    private void Start()
    {
        if (!Presentation.Active)
        {
            enabled = false;
            return;
        }
        turret = GetComponent<Turret>();
        if (weapon != null) rest = weapon.localPosition;
        sizes = new Vector3[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            sizes[i] = parts[i].localScale;
            parts[i].localScale = sizes[i] * 0.05f;
        }
        if (turret.lineRenderer != null) beamWidth = turret.lineRenderer.widthMultiplier;
    }

    public void Kick() { recoil = 1f; }

    private void LateUpdate()
    {
        Grow();
        if (weapon != null)
        {
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 6f);
            weapon.localPosition = rest + Vector3.back * (0.28f * recoil * recoil);
        }
        if (turret.useLaser) Beam();
    }

    private void Grow()
    {
        if (age >= BuildTime) return;
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / BuildTime) - 1f;
        float size = 1f + 2.7f * t * t * t + 1.7f * t * t;   // ease out with a small overshoot
        for (int i = 0; i < parts.Length; i++) parts[i].localScale = sizes[i] * Mathf.Max(0.05f, size);
    }

    private void Beam()
    {
        LineRenderer beam = turret.lineRenderer;
        bool on = beam != null && beam.enabled;
        if (halo != null) halo.enabled = on;
        if (hitGlow != null) hitGlow.gameObject.SetActive(on);
        if (!on) return;

        float pulse = 1f + 0.25f * Mathf.Sin(Time.time * 40f);
        beam.widthMultiplier = beamWidth * pulse;
        Vector3 end = beam.GetPosition(1);
        if (halo != null)
        {
            halo.SetPosition(0, beam.GetPosition(0));
            halo.SetPosition(1, end);
        }
        if (hitGlow != null)
        {
            hitGlow.position = end;
            hitGlow.localScale = Vector3.one * (1.3f * pulse);
            Camera cam = Camera.main;
            if (cam != null) hitGlow.rotation = Quaternion.LookRotation(-cam.transform.up, -cam.transform.forward);
        }
        if (Time.time >= nextSpark && VfxDirector.Instance != null)
        {
            nextSpark = Time.time + 0.08f;
            VfxDirector.Instance.Sparks(end, 2);
        }
    }
}
