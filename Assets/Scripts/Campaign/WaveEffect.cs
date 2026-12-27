using UnityEngine;

/// <summary>Campaign only: what the wave die did to one robot; added as it spawns, and runs its recovery with game time.</summary>
public class WaveEffect : MonoBehaviour
{
    private Enemies enemy;

    public WaveModifier Modifier { get; private set; }

    /// <summary>Health the robot appeared with; recovery stops there.</summary>
    public float SpawnHealth { get; private set; }

    public static void Apply(Enemies enemy, WaveModifier modifier)
    {
        if (modifier == WaveModifier.None) return;
        enemy.startSpeed = modifier.Speed(enemy.startSpeed);
        enemy.speed = enemy.startSpeed;
        enemy.armor = modifier.Armor(enemy.armor);
        enemy.health = modifier.Health(enemy.health);
        enemy.value = modifier.Reward(enemy.value);
        if (enemy.HealthBar != null) enemy.HealthBar.fillAmount = Mathf.Clamp01(enemy.health / enemy.MaxHealth);
        if (modifier.PowersOff)
        {
            // the third power, Split, reads the modifier when the robot dies
            if (enemy.TryGetComponent(out TurretAttacker attacker)) attacker.enabled = false;
            if (enemy.TryGetComponent(out HealAura heal)) heal.enabled = false;
        }

        var effect = enemy.gameObject.AddComponent<WaveEffect>();
        effect.enemy = enemy;
        effect.Modifier = modifier;
        effect.SpawnHealth = enemy.health;
    }

    private void Update()
    {
        if (enemy.IsDead || Modifier.RegenPerSecond <= 0f) return;
        enemy.health = Modifier.Regenerate(enemy.health, SpawnHealth, Time.deltaTime);
        if (enemy.HealthBar != null) enemy.HealthBar.fillAmount = Mathf.Clamp01(enemy.health / enemy.MaxHealth);
    }
}
