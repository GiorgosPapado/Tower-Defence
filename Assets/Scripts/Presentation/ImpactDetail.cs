using UnityEngine;

/// <summary>Switches on the extra layer of an impact effect. It is saved inactive, so headless runs never pay for it.</summary>
public class ImpactDetail : MonoBehaviour
{
    public GameObject extra;

    private void Awake()
    {
        if (extra != null && Presentation.Active) extra.SetActive(true);
    }
}
