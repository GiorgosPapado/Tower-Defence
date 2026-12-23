using UnityEngine;
using UnityEngine.UI;

/// <summary>Campaign only: the health bar over a damaged turret.</summary>
public class TurretHealth : MonoBehaviour
{
    public Image fill;

    private Vector3 anchor;
    private TurretCondition condition;

    public void Follow(Vector3 at, TurretCondition state)
    {
        anchor = at;
        condition = state;
        Show();
    }

    private void LateUpdate() { Show(); }

    private void Show()
    {
        if (condition == null) return;
        Camera cam = Camera.main;
        if (cam != null) transform.position = cam.WorldToScreenPoint(anchor);
        float left = condition.HealthFraction;
        fill.fillAmount = left;
        fill.color = left > 0.5f ? Theme.Teal : left > 0.25f ? Theme.Gold : Theme.Danger;
    }
}
