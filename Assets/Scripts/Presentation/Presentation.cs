using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The single switch for everything that is only there to be looked at. Off in batch mode and without a graphics
/// device, so training and tests do not pay for animation or effects. Presentation code never writes game state.
/// </summary>
public static class Presentation
{
    public static bool Active
    {
        get { return !Application.isBatchMode && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null; }
    }
}
