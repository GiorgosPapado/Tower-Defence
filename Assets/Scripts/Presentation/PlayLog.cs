using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One record per campaign run (map, result, stars, upgrades, sells, early calls, leaks per route, play time). It is
/// stored as "left" at each wave start and lost life, because closing a browser tab raises no quit callback, and
/// replaced when the run ends or the scene is left. Kept in PlayerPrefs on this device only; nothing is sent anywhere.
/// </summary>
public class PlayLog : MonoBehaviour
{
    public const string Key = "playLog";
    public const int Keep = 100;

    [Serializable]
    public class RouteLeaks
    {
        public string route;
        public int leaks;
    }

    [Serializable]
    public class Record
    {
        public string run;           // tells the updates of one run apart from other runs
        public string map, result;   // result: win, loss or left
        public int stars, waves, upgrades, sells, earlyCalls;
        public float seconds;
        public List<RouteLeaks> leaks = new List<RouteLeaks>();
    }

    [Serializable]
    public class Log
    {
        public List<Record> records = new List<Record>();
    }

    public WaveSpawner spawner;
    public TurretUpgrades upgrades;
    public WaveCallBonus bonus;

    private readonly Record record = new Record { run = Guid.NewGuid().ToString("N") };
    private bool written, built;

    private void OnEnable()
    {
        GameEvents.EnemyLeaked += OnLeak;
        GameEvents.TurretBuilt += OnBuilt;
        GameEvents.WaveStarted += OnWave;
    }

    private void OnDisable()
    {
        GameEvents.EnemyLeaked -= OnLeak;
        GameEvents.TurretBuilt -= OnBuilt;
        GameEvents.WaveStarted -= OnWave;
    }

    private void OnBuilt(GameObject turret) { built = true; }

    private void OnLeak(Enemies enemy)
    {
        string name = enemy.TryGetComponent(out RouteMovement movement) ? movement.RouteName : "";
        RouteLeaks entry = record.leaks.Find(l => l.route == name);
        if (entry == null) record.leaks.Add(entry = new RouteLeaks { route = name });
        entry.leaks++;
        Checkpoint();
    }

    private void OnWave(int round) { Checkpoint(); }

    private void Checkpoint()
    {
        if (!written && built) Store("left");
    }

    private void Update()
    {
        if (written) return;
        if (GameManager.gameEnded) Write(PlayerStats.Lives > 0 ? "win" : "loss");
        else if (Time.timeScale > 0f) record.seconds += Time.unscaledDeltaTime;   // paused time does not count
    }

    // retry, menu or quit in the middle of a run; a scene opened and left untouched is not a run
    private void OnDestroy()
    {
        if (!written && built) Write("left");
    }

    private void OnApplicationQuit() { OnDestroy(); }

    private void Write(string result)
    {
        written = true;
        Store(result);
    }

    private void Store(string result)
    {
        CampaignRules rules = GetComponent<CampaignRules>();
        record.map = rules != null ? rules.mapId : "";
        record.result = result;
        record.stars = result == "win" ? StarRating.For(true, PlayerStats.Lives, rules.Definition.startLives) : 0;
        record.waves = spawner != null ? spawner.WaveNumber : 0;
        record.upgrades = upgrades != null ? upgrades.Upgrades : 0;
        record.sells = upgrades != null ? upgrades.Sells : 0;
        record.earlyCalls = bonus != null ? bonus.Calls : 0;

        Log log = Read();
        int at = log.records.FindIndex(r => r.run == record.run);
        if (at >= 0) log.records[at] = record;
        else log.records.Add(record);
        if (log.records.Count > Keep) log.records.RemoveRange(0, log.records.Count - Keep);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(log));
        PlayerPrefs.Save();
    }

    /// <summary>The stored log; empty when there is none or it cannot be read.</summary>
    public static Log Read()
    {
        try
        {
            Log log = JsonUtility.FromJson<Log>(PlayerPrefs.GetString(Key, ""));
            if (log != null && log.records != null) return log;
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("PlayLog: unreadable log, starting a new one");
        }
        return new Log();
    }
}
