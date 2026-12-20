using UnityEngine;

/// <summary>
/// H hides and shows the whole HUD and the health bars, for taking screenshots. Only the canvases stop drawing, so the game and the
/// hotkeys carry on. The HUD comes back by itself when the game ends, so the result card cannot be missed.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class PhotoMode : MonoBehaviour
{
    private Canvas hud;

    /// <summary>True while the HUD is hidden; the board overlays (ghost, rings, hover) hide with it.</summary>
    public static bool Active { get; private set; }

    private void Awake() { hud = GetComponent<Canvas>(); Active = false; }

    private void OnDestroy() { Active = false; }

    public void Toggle() { hud.enabled = !hud.enabled; Active = !hud.enabled; }

    private bool barsHidden;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.H)) Toggle();
        if (GameManager.gameEnded) { hud.enabled = true; Active = false; }
    }

    // Health bars are world-space canvases on the enemies. New enemies keep arriving, so they are swept every
    // frame while the HUD is hidden, and once more when it comes back.
    private void LateUpdate()
    {
        if (hud.enabled && !barsHidden) return;
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (canvas.renderMode == RenderMode.WorldSpace) canvas.enabled = hud.enabled;
        barsHidden = !hud.enabled;
    }
}
