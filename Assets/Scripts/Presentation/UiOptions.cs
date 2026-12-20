using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reduced motion and UI size, offered on the pause card.</summary>
public class UiOptions : MonoBehaviour
{
    public CanvasScaler scaler;
    public TMP_Text motionLabel;
    public TMP_Text scaleLabel;

    private static readonly float[] Scales = { 0.85f, 1f, 1.15f };
    private Vector2 reference;

    private void Awake()
    {
        reference = scaler.referenceResolution;
        Apply();
    }

    public void ToggleMotion()
    {
        UiSettings.ReducedMotion = !UiSettings.ReducedMotion;
        Apply();
    }

    public void CycleScale()
    {
        int i = System.Array.FindIndex(Scales, s => Mathf.Approximately(s, UiSettings.Scale));
        UiSettings.Scale = Scales[(i + 1) % Scales.Length];
        Apply();
    }

    private void Apply()
    {
        // a smaller reference resolution draws everything larger
        scaler.referenceResolution = reference / UiSettings.Scale;
        if (motionLabel != null) motionLabel.text = "Reduced motion: " + (UiSettings.ReducedMotion ? "On" : "Off");
        if (scaleLabel != null) scaleLabel.text = "UI size: " + Mathf.RoundToInt(UiSettings.Scale * 100f) + "%";
    }
}
