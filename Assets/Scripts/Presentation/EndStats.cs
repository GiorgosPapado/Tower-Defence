using TMPro;
using UnityEngine;

/// <summary>Fills the figures on the game-over and win cards when they open.</summary>
public class EndStats : MonoBehaviour
{
    public WaveSpawner spawner;
    public TMP_Text values;

    private void OnEnable()
    {
        if (spawner == null || values == null) return;
        values.text = PlayerStats.Rounds + " / " + spawner.TotalWaves
            + "\n" + Mathf.Max(0, PlayerStats.Lives)
            + "\n" + FindObjectsByType<Turret>(FindObjectsSortMode.None).Length
            + "\n$" + PlayerStats.Money;
    }
}
