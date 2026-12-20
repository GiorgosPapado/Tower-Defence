using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One short message at a time, above the build bar.</summary>
public class Toasts : MonoBehaviour
{
    public CanvasGroup group;
    public TMP_Text text;
    public Image accent;

    private float left;

    public void Show(string message, Color colour, float seconds = 2.5f)
    {
        text.text = message;
        accent.color = colour;
        left = seconds;
        group.alpha = 1f;
    }

    public void NotEnoughMoney(int cost)
    {
        Show("Not enough money: this turret costs $" + cost + ".", Theme.Danger);
    }

    private void Update()
    {
        if (left <= 0f) return;
        left -= Time.unscaledDeltaTime;
        group.alpha = UiSettings.ReducedMotion ? (left > 0f ? 1f : 0f) : Mathf.Clamp01(left * 3f);
    }
}
