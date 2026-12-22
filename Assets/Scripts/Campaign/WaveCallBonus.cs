using TMPro;
using UnityEngine;

/// <summary>
/// Campaign only: the Next-wave button pays a small bonus for calling a wave early. The bonus scales with the time left
/// on the countdown, is paid once per wave, and is zero once the countdown has ended. Wraps WaveSpawner.SkipCountdown,
/// which stays as it is.
/// </summary>
public class WaveCallBonus : MonoBehaviour
{
    public const int MaxBonus = 15;

    public WaveSpawner spawner;
    public Toasts toasts;
    public TMP_Text label;   // the button's text, shows the bonus on offer

    private int paidForWave = -1;

    /// <summary>Total paid so far, for tests and the end card.</summary>
    public int TotalPaid { get; private set; }

    /// <summary>Waves called while a bonus was on offer.</summary>
    public int Calls { get; private set; }

    private static bool Held { get { return FirstWaveGate.Current != null && FirstWaveGate.Current.Waiting; } }

    public static WaveCallBonus Current { get; private set; }

    private void Awake() { Current = this; }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    /// <summary>MaxBonus times the share of the break still left, rounded down; zero when none is left.</summary>
    public static int Bonus(float remaining, float window)
    {
        if (window <= 0f || remaining <= 0f) return 0;
        return Mathf.FloorToInt(MaxBonus * Mathf.Clamp01(remaining / window));
    }

    /// <summary>
    /// What a call would pay now: 0 before the first wave (nothing to call early yet), when this wave was called already,
    /// or while a wave is spawning.
    /// </summary>
    public int Offer()
    {
        if (spawner == null || spawner.IsSpawning || GameManager.gameEnded || Held) return 0;
        if (spawner.WaveNumber == 0 || spawner.WaveNumber >= spawner.TotalWaves || paidForWave == spawner.WaveNumber) return 0;
        return Bonus(spawner.Countdown, spawner.timeBetweenWaves);
    }

    /// <summary>The Next-wave button: pays the offer once for this wave, then skips the countdown.</summary>
    public void Call()
    {
        if (spawner == null || spawner.IsSpawning || GameManager.gameEnded || Held) return;
        if (spawner.WaveNumber >= spawner.TotalWaves) return;
        int bonus = Offer();
        paidForWave = spawner.WaveNumber;
        if (bonus > 0)
        {
            PlayerStats.Money += bonus;
            TotalPaid += bonus;
            Calls++;
            GameEvents.RaiseMoneyChanged(PlayerStats.Money);
            if (toasts != null) toasts.Show("Called early: +$" + bonus, Theme.Gold);
        }
        spawner.SkipCountdown();
    }

    private void Update()
    {
        if (label == null) return;
        int offer = Offer();
        label.text = offer > 0 ? "Next wave  +$" + offer : "Next wave";
    }
}
