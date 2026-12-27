using UnityEngine;

/// <summary>
/// Campaign only: the card that shows the turrets a map offers for the first time. It goes away with its button, or as
/// soon as the player picks or places a turret, so it never covers a pad while building.
/// </summary>
public class NewTurretCard : MonoBehaviour
{
    private void OnEnable() { GameEvents.TurretBuilt += OnBuilt; }
    private void OnDisable() { GameEvents.TurretBuilt -= OnBuilt; }

    private void OnBuilt(GameObject turret) { Dismiss(); }

    public void Dismiss() { gameObject.SetActive(false); }

    private void Update()
    {
        if (GameManager.gameEnded || (BuildManager.instance != null && BuildManager.instance.CanBuild)) Dismiss();
    }
}
