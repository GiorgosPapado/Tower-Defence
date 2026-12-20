using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The single switch for everything that is only there to be looked at. Off in batch mode and without a graphics
/// device, so training and tests do not pay for animation or effects. Presentation code never writes game state.
/// </summary>
public static class Presentation
{

    /// <summary>Lets a test run the presentation code in batch mode. Set it before the scene loads and reset it.</summary>
    public static bool ForceOn;

    public static bool Active
    {
        get { return ForceOn || (!Application.isBatchMode && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null); }
    }
}
