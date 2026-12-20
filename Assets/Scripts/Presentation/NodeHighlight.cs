using UnityEngine;

/// <summary>
/// Shows the hover state of a Node on its pad art. Node still tints its own (now hidden) renderer, and this reads
/// that tint, so the gameplay script stays untouched.
/// </summary>
[RequireComponent(typeof(Node))]
public class NodeHighlight : MonoBehaviour
{
    public Renderer marker;
    public Renderer ring;
    public Material allowed;
    public Material denied;

    private Node node;
    private Renderer source;

    private void Start()
    {
        node = GetComponent<Node>();
        source = GetComponent<Renderer>();
        enabled = Presentation.Active && marker != null;
    }

    private void LateUpdate()
    {
        // sharedMaterial is the instance Node.Start created, so reading it does not clone anything.
        Color tint = source.sharedMaterial.color;
        bool ok = tint == node.hoverColor;
        bool no = tint == node.notEnoughMoneyColor;
        marker.enabled = ok || no;
        if (marker.enabled) marker.sharedMaterial = ok ? allowed : denied;
        if (ring == null) return;
        ring.enabled = marker.enabled;
        if (ring.enabled) ring.sharedMaterial = marker.sharedMaterial;
    }
}
