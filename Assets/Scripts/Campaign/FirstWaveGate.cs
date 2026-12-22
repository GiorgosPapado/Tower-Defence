using UnityEngine;

/// <summary>
/// Campaign only: the first wave waits for the first turret. WaveSpawner stays as it is; it is just switched off until
/// a turret is built.
/// </summary>
public class FirstWaveGate : MonoBehaviour
{
    public WaveSpawner spawner;
    public WavePanel panel;

    public static FirstWaveGate Current { get; private set; }

    public bool Waiting { get; private set; }

    private void Awake()
    {
        Current = this;
        Waiting = true;
        spawner.enabled = false;
    }

    private void OnEnable() { GameEvents.TurretBuilt += OnBuilt; }
    private void OnDisable() { GameEvents.TurretBuilt -= OnBuilt; }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void OnBuilt(GameObject turret) { Release(); }

    /// <summary>Starts the countdown. Only the first call does anything.</summary>
    public void Release()
    {
        if (!Waiting) return;
        Waiting = false;
        spawner.enabled = true;
    }

    // after WavePanel.Update: there is no countdown yet, so say what starts it
    private void LateUpdate()
    {
        if (!Waiting || panel == null) return;
        panel.status.text = "BUILD TO START";
        panel.next.interactable = false;
    }
}
