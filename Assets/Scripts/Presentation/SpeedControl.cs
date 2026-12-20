using TMPro;
using UnityEngine;

/// <summary>
/// The 1x/2x game speed. The only UI writer of Time.timeScale; Paused resumes to Speed. It writes only when the
/// player asks, so SimClock and EpisodeRunner keep control of the time scale in headless runs.
/// </summary>
public class SpeedControl : MonoBehaviour
{
    public const float Fast = 2f;

    public static float Speed { get; private set; } = 1f;

    public TMP_Text label;
    public KeyCode key = KeyCode.F;

    private void Awake()
    {
        Speed = 1f;
        Refresh();
    }

    private void Update()
    {
        if (Input.GetKeyDown(key)) Toggle();
    }

    public void Toggle()
    {
        if (GameManager.gameEnded) return;
        Speed = Speed > 1f ? 1f : Fast;
        if (Time.timeScale > 0f) Time.timeScale = Speed;   // while paused it applies on resume
        Refresh();
    }

    private void Refresh()
    {
        if (label == null) return;
        label.text = Speed > 1f ? "2x" : "1x";
        label.color = Speed > 1f ? Theme.Gold : Theme.Text;
    }
}
