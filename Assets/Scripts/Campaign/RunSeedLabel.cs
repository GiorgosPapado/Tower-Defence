using TMPro;
using UnityEngine;

/// <summary>Campaign only, on the end cards: the run seed the dice were thrown with.</summary>
public class RunSeedLabel : MonoBehaviour
{
    public TMP_Text label;

    private void OnEnable()
    {
        if (label != null && DicePanel.Current != null) label.text = "Run " + DicePanel.Current.Seed;
    }
}
