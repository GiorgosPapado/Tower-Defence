using System;
using UnityEngine;

/// <summary>
/// Notifications for the presentation layer. Gameplay raises each one after its own logic has run and never reads
/// anything back, so listeners cannot change what the simulation does. A listener that throws is logged and
/// swallowed here, so a broken effect cannot stall gameplay or keep the listeners after it from hearing the event.
/// </summary>
public static class GameEvents
{
    public static event Action<Enemies> EnemyKilled;
    public static event Action<Enemies> EnemyLeaked;
    public static event Action<GameObject> TurretBuilt;
    public static event Action<Turret> ShotFired;
    public static event Action<int> WaveStarted;
    public static event Action<int> MoneyChanged;

    public static void RaiseEnemyKilled(Enemies enemy) { Raise(EnemyKilled, enemy); }
    public static void RaiseEnemyLeaked(Enemies enemy) { Raise(EnemyLeaked, enemy); }
    public static void RaiseTurretBuilt(GameObject turret) { Raise(TurretBuilt, turret); }
    public static void RaiseShotFired(Turret turret) { Raise(ShotFired, turret); }
    public static void RaiseWaveStarted(int wave) { Raise(WaveStarted, wave); }
    public static void RaiseMoneyChanged(int money) { Raise(MoneyChanged, money); }

    private static void Raise<T>(Action<T> handlers, T value)
    {
        if (handlers == null) return;
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try { ((Action<T>)handler)(value); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
