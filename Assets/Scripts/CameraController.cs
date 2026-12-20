using UnityEngine;

/// <summary>
/// Frames the whole map at load, then: WASD / arrows or a middle-button drag pan, the mouse wheel zooms smoothly.
/// The camera keeps its authored angle; it looks at a focus point on the ground that is clamped to the map, with
/// more room the further in the player has zoomed. Uses unscaled time so it works while paused.
/// </summary>
public class CameraController : MonoBehaviour
{
    public float panSpeed = 25f;
    public float zoomStep = 4f;
    public float smoothTime = 0.12f;
    public float minDistance = 16f;
    public Vector2 xLimits = new Vector2(0f, 36f);   // the map on the ground plane
    public Vector2 zLimits = new Vector2(0f, 27f);

    private const float AuthoredAspect = 16f / 9f;
    private const float EdgeMargin = 2f;

    private Camera view;
    private Vector3 home, focus, velocity;
    private float homeDistance, distance, targetDistance, distanceVelocity;
    private Vector3 target;
    private Vector3 lastMouse;

    private void Start()
    {
        view = GetComponent<Camera>();
        Vector3 forward = transform.forward;
        float length = forward.y < -0.01f ? -transform.position.y / forward.y : 40f;
        home = focus = target = transform.position + forward * length;
        // a window narrower than the authored one needs more distance to show the full width
        homeDistance = distance = targetDistance = length * FitFactor(view != null ? view.aspect : AuthoredAspect);
        Apply();
    }

    public static float FitFactor(float aspect)
    {
        return aspect <= 0f ? 1f : Mathf.Max(1f, AuthoredAspect / aspect);
    }

    /// <summary>Keeps one axis of the focus inside the map. At the home zoom only the margin is free.</summary>
    public static float ClampAxis(float value, float homeValue, Vector2 limits, float zoomedIn)
    {
        float t = Mathf.Clamp01(zoomedIn);
        return Mathf.Clamp(value, Mathf.Lerp(homeValue, limits.x, t) - EdgeMargin, Mathf.Lerp(homeValue, limits.y, t) + EdgeMargin);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Vector3 pan = Vector3.zero;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) pan.z += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) pan.z -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) pan.x += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) pan.x -= 1f;
        target += pan * panSpeed * dt;

        Vector3 mouse = Input.mousePosition;
        if (Input.GetMouseButton(2) && !Input.GetMouseButtonDown(2)
            && OnGround(lastMouse, out Vector3 from) && OnGround(mouse, out Vector3 to))
        {
            // the ground stays under the pointer, so no smoothing while dragging
            target += from - to;
            focus += from - to;
        }
        lastMouse = mouse;

        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f) targetDistance -= Mathf.Sign(wheel) * zoomStep;
        targetDistance = Mathf.Clamp(targetDistance, minDistance, homeDistance * 1.15f);

        target = Clamp(target, targetDistance);
        distance = Mathf.SmoothDamp(distance, targetDistance, ref distanceVelocity, smoothTime, Mathf.Infinity, dt);
        focus = Clamp(Vector3.SmoothDamp(focus, target, ref velocity, smoothTime, Mathf.Infinity, dt), distance);
        Apply();
    }

    private Vector3 Clamp(Vector3 point, float at)
    {
        float zoomedIn = 1f - at / homeDistance;
        point.x = ClampAxis(point.x, home.x, xLimits, zoomedIn);
        point.z = ClampAxis(point.z, home.z, zLimits, zoomedIn);
        point.y = home.y;
        return point;
    }

    private bool OnGround(Vector3 screen, out Vector3 point)
    {
        point = Vector3.zero;
        if (view == null) return false;
        Ray ray = view.ScreenPointToRay(screen);
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float hit)) return false;
        point = ray.GetPoint(hit);
        return true;
    }

    private void Apply()
    {
        transform.position = focus - transform.forward * distance;
    }
}
