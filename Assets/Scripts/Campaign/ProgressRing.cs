using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Campaign only: the ring and seconds left over a turret that is being built or upgraded.</summary>
public class ProgressRing : MonoBehaviour
{
    public Image fill;
    public TMP_Text label;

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
        fill.fillAmount = condition.Progress;
        string text = Mathf.CeilToInt(condition.SecondsLeft) + "s";
        if (label.text != text) label.text = text;
    }
}
