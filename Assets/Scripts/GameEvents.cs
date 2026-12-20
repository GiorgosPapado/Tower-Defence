using System;
using UnityEngine;

/// <summary>
/// Notifications for the presentation layer. Gameplay raises each one after its own logic has run and never reads
/// anything back, so listeners cannot change what the simulation does.
/// </summary>
public static class GameEvents
{
    public static event Action<Enemies> EnemyKilled;
    public static event Action<Enemies> EnemyLeaked;
    public static event Action<GameObject> TurretBuilt;
    public static event Action<Turret> ShotFired;
    public static event Action<int> WaveStarted;
    public static event Action<int> MoneyChanged;

    public static void RaiseEnemyKilled(Enemies enemy) { EnemyKilled?.Invoke(enemy); }
    public static void RaiseEnemyLeaked(Enemies enemy) { EnemyLeaked?.Invoke(enemy); }
    public static void RaiseTurretBuilt(GameObject turret) { TurretBuilt?.Invoke(turret); }
    public static void RaiseShotFired(Turret turret) { ShotFired?.Invoke(turret); }
    public static void RaiseWaveStarted(int wave) { WaveStarted?.Invoke(wave); }
    public static void RaiseMoneyChanged(int money) { MoneyChanged?.Invoke(money); }
}
