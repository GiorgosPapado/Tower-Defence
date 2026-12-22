using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Campaign only, on the win card: the stars of this run and "Next map" (hidden after the last map).</summary>
public class CampaignEndCard : MonoBehaviour
{
    public string mapId;
    public TMP_Text label;
    public Image[] pips;
    public GameObject nextButton;

    public int Stars { get; private set; }

    /// <summary>The campaign map after this one, or null after the last.</summary>
    public static MapDefinition Next(string id)
    {
        bool found = false;
        foreach (MapDefinition def in MapDefinition.All)
        {
            if (!def.isCampaign) continue;
            if (found) return def;
            found = def.id == id;
        }
        return null;
    }

    private void OnEnable()
    {
        Stars = StarRating.For(true, PlayerStats.Lives, MapDefinition.ById(mapId).startLives);
        if (label != null) label.text = "Stars  " + Stars + " / " + StarRating.Max;
        for (int i = 0; pips != null && i < pips.Length; i++) pips[i].color = i < Stars ? Theme.Gold : Theme.Raised;
        if (nextButton != null) nextButton.SetActive(Next(mapId) != null);
    }

    public void NextMap()
    {
        MapDefinition next = Next(mapId);
        if (next == null) return;
        Time.timeScale = 1f;   // the end card froze time
        GameManager.gameEnded = false;
        SceneManager.LoadScene(Path.GetFileNameWithoutExtension(next.scene));
    }
}
