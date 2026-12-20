using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Countdown bar, next-wave preview and the armoured-wave tip. Reads the spawner only.</summary>
public class WavePanel : MonoBehaviour
{
    public WaveSpawner spawner;
    public Image countdown;
    public TMP_Text status;
    public TMP_Text preview;
    public Button next;
    public Toasts toasts;

    private int shownWave = -1;
    private float longest = 0.01f;
    private bool tipped;

    private void OnEnable() { GameEvents.WaveStarted += OnWave; }
    private void OnDisable() { GameEvents.WaveStarted -= OnWave; }

    private void Update()
    {
        if (spawner == null) return;
        bool last = spawner.TotalWaves > 0 && spawner.WaveNumber >= spawner.TotalWaves;
        bool waiting = !spawner.IsSpawning && !last;
        longest = waiting ? Mathf.Max(longest, spawner.Countdown) : 0.01f;
        countdown.fillAmount = waiting ? 1f - Mathf.Clamp01(spawner.Countdown / longest) : 1f;
        status.text = last ? "FINAL WAVE" : spawner.IsSpawning ? "INCOMING"
            : "NEXT IN " + Mathf.CeilToInt(Mathf.Max(0f, spawner.Countdown)) + "s";
        next.interactable = waiting && !GameManager.gameEnded;

        if (shownWave == spawner.WaveNumber) return;
        shownWave = spawner.WaveNumber;
        preview.text = last ? "No more waves. Clear the road." : "Next:  " + Describe(spawner.waves[shownWave]);
    }

    /// <summary>"6 Grunt, 4 Fast": counts per enemy type, in order of first appearance.</summary>
    public static string Describe(WaveDefinition wave)
    {
        var names = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (WaveDefinition.Group g in wave.groups)
        {
            string name = g.enemyPrefab.name;
            if (!counts.ContainsKey(name))
            {
                names.Add(name);
                counts[name] = 0;
            }
            counts[name] += g.count;
        }
        var text = new StringBuilder();
        foreach (string name in names)
        {
            if (text.Length > 0) text.Append(",  ");
            text.Append(counts[name]).Append(' ').Append(name);
        }
        return text.ToString();
    }

    private void OnWave(int number)
    {
        if (tipped || toasts == null || spawner == null || number < 1 || number > spawner.TotalWaves) return;
        foreach (WaveDefinition.Group g in spawner.waves[number - 1].groups)
        {
            if (g.enemyPrefab.GetComponent<Enemies>().armor <= 0f) continue;
            tipped = true;
            toasts.Show("Armoured robots: armour blunts Standard shots. Use Missile or Laser.", Theme.Teal, 5f);
            return;
        }
    }
}
