using UnityEngine;

/// <summary>
/// In a player built without the classic map (the portal), the title screen hides Training and "Watch the AI play"
/// and moves the rest of the menu up.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    public GameObject[] classicOnly;
    public RectTransform[] below;
    public RectTransform card;
    public float shift;

    private void Awake()
    {
        if (!Application.CanStreamedLevelBeLoaded(SceneFlow.GameScene)) HideClassic();
    }

    public void HideClassic()
    {
        foreach (GameObject item in classicOnly) item.SetActive(false);
        foreach (RectTransform item in below) item.anchoredPosition += new Vector2(0f, shift);
        card.sizeDelta -= new Vector2(0f, shift);
        // the outline has its own fixed size, so it does not follow the card
        if (card.Find("Frame") is RectTransform frame) frame.sizeDelta -= new Vector2(0f, shift);
    }
}
