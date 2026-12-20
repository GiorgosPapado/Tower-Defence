using UnityEngine;
using UnityEngine.UI;

public class Enemies : MonoBehaviour
{
    public float startSpeed = 10f;

    [HideInInspector]
    public float speed;

    public float health = 100;
    public int value = 30;

    [Tooltip("Flat damage removed from every hit (minimum MinHitDamage). Laser ticks use armor * LaserArmorFactor per second.")]
    public float armor = 0f;

    public const float MinHitDamage = 1f;
    public const float LaserArmorFactor = 0.5f;

    // Remaining path length, kept up to date by EnemyMovement. Used for "First/Last" targeting.
    [HideInInspector]
    public float distanceToGoal;

    [Header("Unity Stuff")]
    public Image HealthBar;

    private float maxHealth;
    private float slowPct;
    private float slowTimer;
    private bool isDead;

    public float MaxHealth { get { return maxHealth; } }
    public bool IsDead { get { return isDead; } }

    private void Awake()
    {
        health *= Difficulty.HealthMultiplier;   // balance tester / training hook, 1 in normal play
        maxHealth = Mathf.Max(1f, health);
        speed = startSpeed;
    }

    private void OnEnable()
    {
        EnemyRegistry.Register(this);
    }

    private void OnDisable()
    {
        EnemyRegistry.Unregister(this);
    }

    private void Update()
    {
        ApplySlowDecay(Time.deltaTime);
    }

    public void ApplySlowDecay(float dt)
    {
        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            speed = startSpeed * (1f - slowPct);
        }
        else
        {
            speed = startSpeed;
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        health -= amount;

        if (HealthBar != null)
            HealthBar.fillAmount = Mathf.Clamp01(health / maxHealth);

        if (health <= 0)
        {
            Die();
        }
    }

    /// <summary>Damage after armor for one discrete hit (bullet, missile blast): flat reduction, never below 1.</summary>
    public float EffectiveHit(float raw)
    {
        return Mathf.Max(MinHitDamage, raw - armor);
    }

    /// <summary>Damage per second after armor for continuous (laser) damage: reduced by armor * LaserArmorFactor, never below 1.</summary>
    public float EffectiveDps(float dps)
    {
        return Mathf.Max(MinHitDamage, dps - armor * LaserArmorFactor);
    }

    /// <summary>Apply one hit through armor.</summary>
    public void TakeHit(float raw)
    {
        TakeDamage(EffectiveHit(raw));
    }

    /// <summary>Apply one laser tick (dps over dt seconds) through armor.</summary>
    public void TakeTick(float dps, float dt)
    {
        TakeDamage(EffectiveDps(dps) * dt);
    }

    /// <summary>Slow for a short time; call every frame while a slow source is active.</summary>
    public void Slow(float pct, float duration = 0.25f)
    {
        slowPct = Mathf.Clamp01(pct);
        slowTimer = duration;
        speed = startSpeed * (1f - slowPct);
    }

    /// <summary>Enemy reached the end of the path: costs a life, cannot be killed afterwards.</summary>
    public void Leak()
    {
        if (isDead) return;
        isDead = true;
        PlayerStats.Lives--;

        // Destroy is deferred to the end of the frame, so listeners can still read the enemy.
        if (Application.isPlaying)
        {
            Destroy(gameObject);
            GameEvents.RaiseEnemyLeaked(this);
        }
        else DestroyImmediate(gameObject);
    }

    void Die()
    {
        isDead = true;
        PlayerStats.Money += value;

        if (Application.isPlaying)
        {
            Destroy(gameObject);
            GameEvents.RaiseEnemyKilled(this);
        }
        else DestroyImmediate(gameObject);
        GameEvents.RaiseMoneyChanged(PlayerStats.Money);
    }
}
