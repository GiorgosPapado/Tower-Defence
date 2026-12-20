using UnityEngine;

/// <summary>
/// Hides its object in a browser, where the page cannot close the tab (the Quit button). The parent card is made
/// shorter by the height the hidden button took, so the menu has no empty strip at the bottom.
/// </summary>
public class DesktopOnly : MonoBehaviour
{
    public float shrinkParentBy;

    private void Awake()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer) return;
        var card = transform.parent as RectTransform;
        if (card != null)
        {
            var less = new Vector2(0f, shrinkParentBy);
            card.sizeDelta -= less;
            // The outline has its own fixed size (UiBuilder.Card), so it does not follow the card.
            if (card.Find("Frame") is RectTransform frame) frame.sizeDelta -= less;
        }
        gameObject.SetActive(false);
    }
}
