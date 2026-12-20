using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the sound effects and the quiet loop. A small pool of sources and a minimum gap per clip keep a busy wave
/// from turning into noise. Listens only; it never writes game state. Off when Presentation is inactive.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public AudioClip music;
    public AudioClip click, shot, missile, kill, build, leak, wave, win, lose;
    public float musicVolume = 0.22f;

    private const int Voices = 8;

    private static float musicTime;   // carries the loop across scene loads

    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private AudioSource[] voices;
    private AudioSource musicSource;
    private int nextVoice;
    private bool ended;

    /// <summary>Number of sounds started, so a test can tell that the wiring works.</summary>
    public int Played { get; private set; }

    private void Awake()
    {
        if (!Presentation.Active)
        {
            gameObject.SetActive(false);
            return;
        }
        SoundSettings.Apply();
        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++) voices[i] = Source();
        musicSource = Source();
        if (music == null) return;
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.time = musicTime < music.length ? musicTime : 0f;
        musicSource.Play();
    }

    private AudioSource Source()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    private void Start()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            button.onClick.AddListener(PlayClick);
    }

    private void OnEnable()
    {
        if (!Presentation.Active) return;
        GameEvents.ShotFired += OnShot;
        GameEvents.EnemyKilled += OnKilled;
        GameEvents.EnemyLeaked += OnLeaked;
        GameEvents.TurretBuilt += OnBuilt;
        GameEvents.WaveStarted += OnWave;
    }

    private void OnDisable()
    {
        GameEvents.ShotFired -= OnShot;
        GameEvents.EnemyKilled -= OnKilled;
        GameEvents.EnemyLeaked -= OnLeaked;
        GameEvents.TurretBuilt -= OnBuilt;
        GameEvents.WaveStarted -= OnWave;
        if (musicSource != null) musicTime = musicSource.time;
    }

    private void Update()
    {
        // only the game scene has a GameManager; its flag is static and stays set after leaving
        if (ended || !GameManager.gameEnded || GameManager.Instance == null) return;
        ended = true;
        Play(PlayerStats.Lives > 0 ? win : lose, 0.7f, 0f);
    }

    /// <summary>Plays a clip unless the same one started less than 'gap' seconds ago.</summary>
    public void Play(AudioClip clip, float volume, float gap)
    {
        if (clip == null || voices == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(clip, out float last) && now - last < gap) return;
        lastPlayed[clip] = now;
        AudioSource source = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        source.clip = clip;
        source.volume = volume;
        source.Play();
        Played++;
    }

    private void PlayClick() { Play(click, 0.5f, 0.05f); }

    private void OnShot(Turret turret)
    {
        Bullet bullet = turret.bulletPrefab != null ? turret.bulletPrefab.GetComponent<Bullet>() : null;
        if (bullet != null && bullet.explosionRadius > 0f) Play(missile, 0.32f, 0.18f);
        else Play(shot, 0.22f, 0.09f);
    }

    private void OnKilled(Enemies enemy) { Play(kill, 0.4f, 0.1f); }
    private void OnLeaked(Enemies enemy) { Play(leak, 0.6f, 0.25f); }
    private void OnBuilt(GameObject turret) { Play(build, 0.55f, 0.05f); }
    private void OnWave(int number) { Play(wave, 0.45f, 1f); }
}
