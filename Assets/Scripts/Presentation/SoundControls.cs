using TMPro;
using UnityEngine;

/// <summary>Mute and volume, kept in PlayerPrefs and applied to the listener.</summary>
public static class SoundSettings
{
    private const string MuteKey = "td.muted";
    private const string VolumeKey = "td.volume";

    public static bool Muted
    {
        get { return PlayerPrefs.GetInt(MuteKey, 0) == 1; }
        set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); Apply(); }
    }

    public static float Volume
    {
        get { return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.75f)); }
        set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Apply(); }
    }

    public static void Apply()
    {
        AudioListener.volume = Muted ? 0f : Volume;
    }
}

/// <summary>The sound buttons of the title screen and the pause card; M mutes.</summary>
public class SoundControls : MonoBehaviour
{
    public TMP_Text muteLabel;
    public TMP_Text volumeLabel;
    public KeyCode muteKey = KeyCode.M;

    private void Start()
    {
        SoundSettings.Apply();
        Refresh();
    }

    private void Update()
    {
        if (Input.GetKeyDown(muteKey)) ToggleMute();
    }

    public void ToggleMute()
    {
        SoundSettings.Muted = !SoundSettings.Muted;
        Refresh();
    }

    /// <summary>25, 50, 75, 100 %, then round again.</summary>
    public void CycleVolume()
    {
        float next = (Mathf.Floor(SoundSettings.Volume * 4f + 0.01f) + 1f) / 4f;
        SoundSettings.Volume = next > 1f ? 0.25f : next;
        Refresh();
    }

    private void Refresh()
    {
        if (muteLabel != null) muteLabel.text = SoundSettings.Muted ? "Sound: Off" : "Sound: On";
        if (volumeLabel != null) volumeLabel.text = "Volume: " + Mathf.RoundToInt(SoundSettings.Volume * 100f) + "%";
    }
}
