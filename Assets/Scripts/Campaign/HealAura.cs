using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Campaign only: sits on a Medic. The rules are in <see cref="HealRules"/>. Medics do not stack, so the first working
/// one heals every robot for all of them, with game time.
/// </summary>
[RequireComponent(typeof(Enemies))]
public class HealAura : MonoBehaviour
{
    private static readonly List<HealAura> working = new List<HealAura>();
    private static readonly List<HealSource> sources = new List<HealSource>();

    /// <summary>The ring that shows the reach; gone while the power is off.</summary>
    public GameObject ring;

    private Enemies enemy;

    private void Awake() { enemy = GetComponent<Enemies>(); }

    private void OnEnable()
    {
        working.Add(this);
        if (ring != null) ring.SetActive(true);
    }

    private void OnDisable()
    {
        working.Remove(this);
        if (ring != null) ring.SetActive(false);
    }

    private void Update()
    {
        if (working[0] != this) return;
        IReadOnlyList<Enemies> robots = EnemyRegistry.All;
        for (int i = 0; i < robots.Count; i++)
        {
            Enemies robot = robots[i];
            if (robot.IsDead) continue;
            sources.Clear();
            foreach (HealAura medic in working)
            {
                if (medic.enemy.IsDead) continue;
                Vector3 to = medic.transform.position - robot.transform.position;
                to.y = 0f;
                sources.Add(new HealSource(to.magnitude, medic.enemy == robot));
            }
            // a Rust wave's robots start below the maximum: healing stops at the health they appeared with
            float most = robot.TryGetComponent(out WaveEffect effect) ? effect.SpawnHealth : robot.MaxHealth;
            float healed = HealRules.Heal(robot.health, most, Time.deltaTime, sources);
            if (healed == robot.health) continue;
            robot.health = healed;
            if (robot.HealthBar != null) robot.HealthBar.fillAmount = Mathf.Clamp01(healed / robot.MaxHealth);
        }
    }

    // Keeps the list clean when "Enter Play Mode without domain reload" is enabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() { working.Clear(); }
}
