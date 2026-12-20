using UnityEngine;
using UnityEngine.UI;

/// <summary>Hides a health bar until the enemy is hurt and colours it by how much is left. Reads the fill only.</summary>
public class HealthBarStyle : MonoBehaviour
{
    public Image fill;

    private Canvas canvas;

    private static readonly Color Full = new Color(0.45f, 0.82f, 0.42f);
    private static readonly Color Half = new Color(0.95f, 0.66f, 0.18f);
    private static readonly Color Low = new Color(0.90f, 0.20f, 0.14f);

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        enabled = Presentation.Active && fill != null;
    }

    private void LateUpdate()
    {
        float left = fill.fillAmount;
        if (canvas != null) canvas.enabled = left < 0.999f;
        fill.color = left > 0.5f ? Color.Lerp(Half, Full, (left - 0.5f) * 2f) : Color.Lerp(Low, Half, left * 2f);
    }
}
