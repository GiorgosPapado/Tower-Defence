using UnityEngine;

/// <summary>Colour roles of the UI. One place, used by UiBuilder and by the runtime views.</summary>
public static class Theme
{
    public static readonly Color Panel = new Color(0.043f, 0.055f, 0.071f, 0.93f);
    public static readonly Color Raised = new Color(0.082f, 0.102f, 0.129f, 1f);
    public static readonly Color Line = new Color(0.20f, 0.235f, 0.28f, 1f);
    public static readonly Color Text = new Color(0.855f, 0.875f, 0.898f);
    public static readonly Color Muted = new Color(0.50f, 0.555f, 0.62f);
    public static readonly Color Gold = new Color(0.80f, 0.65f, 0.40f);
    public static readonly Color Danger = new Color(0.76f, 0.34f, 0.31f);
    public static readonly Color Teal = new Color(0.36f, 0.66f, 0.69f);
    public static readonly Color Standard = new Color(0.78f, 0.62f, 0.34f);
    public static readonly Color Missile = new Color(0.74f, 0.39f, 0.31f);
    public static readonly Color Laser = new Color(0.34f, 0.64f, 0.73f);
    public static readonly Color Railgun = new Color(0.60f, 0.50f, 0.80f);
    public static readonly Color Repair = new Color(0.42f, 0.70f, 0.46f);
    public static readonly Color Frost = new Color(0.62f, 0.76f, 0.88f);
}

/// <summary>Player display preferences, kept in PlayerPrefs.</summary>
public static class UiSettings
{
    private const string MotionKey = "td.reducedMotion";
    private const string ScaleKey = "td.uiScale";
    private static int motion = -1;   // cached: read every frame by effects

    public static bool ReducedMotion
    {
        get
        {
            if (motion < 0) motion = PlayerPrefs.GetInt(MotionKey, 0);
            return motion == 1;
        }
        set
        {
            motion = value ? 1 : 0;
            PlayerPrefs.SetInt(MotionKey, motion);
        }
    }

    /// <summary>Factor on top of the canvas scaling. 1.15 is the most that keeps the pads clear of the HUD.</summary>
    public static float Scale
    {
        get { return Mathf.Clamp(PlayerPrefs.GetFloat(ScaleKey, 1f), 0.85f, 1.15f); }
        set { PlayerPrefs.SetFloat(ScaleKey, value); }
    }
}
