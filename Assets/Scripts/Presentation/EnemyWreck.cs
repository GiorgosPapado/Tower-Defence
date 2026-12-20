using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// The short death of a robot: power down (or tip over, for rigs without a clip), then collapse into the ground with
/// smoke. It is a free-standing model with no collider, so nothing in the simulation can see it.
/// </summary>
public class EnemyWreck : MonoBehaviour
{
    public const float Lifetime = 0.9f;
    private const float CollapseAt = 0.5f;

    private PlayableGraph graph;
    private Vector3 startScale;
    private float age;
    private float nextPuff;
    private bool tumble;

    public void Play(Animator animator, AnimationClip clip)
    {
        startScale = transform.lossyScale;
        tumble = clip == null;
        if (animator == null) return;
        animator.speed = 1f;
        if (clip != null) AnimationPlayableUtilities.PlayClip(animator, clip, out graph);
        else animator.speed = 0f;
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (tumble)
        {
            transform.position += Vector3.down * Time.deltaTime * age * 3f;
            transform.Rotate(140f * Time.deltaTime, 220f * Time.deltaTime, 0f, Space.Self);
        }
        if (age > CollapseAt)
        {
            float left = Mathf.Clamp01(1f - (age - CollapseAt) / (Lifetime - CollapseAt));
            transform.localScale = new Vector3(startScale.x, startScale.y * left, startScale.z) * (0.4f + 0.6f * left);
        }
        if (age >= nextPuff && VfxDirector.Instance != null)
        {
            nextPuff = age + 0.15f;
            VfxDirector.Instance.Smoke(transform.position + Vector3.up * 0.8f, 2);
        }
        if (age >= Lifetime) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
