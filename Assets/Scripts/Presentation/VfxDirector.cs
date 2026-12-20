using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Turns GameEvents into effects. Each effect kind is one particle system in the scene that is told to emit at a
/// position, so firing costs no allocations. Listens only; it never writes game state.
/// </summary>
public class VfxDirector : MonoBehaviour
{
    public static VfxDirector Instance { get; private set; }

    public ParticleSystem flash;
    public ParticleSystem sparks;
    public ParticleSystem smoke;
    public ParticleSystem coins;

    private Image leak;
    private float leakAlpha;

    /// <summary>Counts of handled events, so a test can tell that the wiring works.</summary>
    public int Shots { get; private set; }
    public int Kills { get; private set; }
    public int Leaks { get; private set; }
    public int Builds { get; private set; }

    private void Awake()
    {
        if (!Presentation.Active)
        {
            gameObject.SetActive(false);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        if (!Presentation.Active) return;
        GameEvents.ShotFired += OnShot;
        GameEvents.EnemyKilled += OnKilled;
        GameEvents.EnemyLeaked += OnLeaked;
        GameEvents.TurretBuilt += OnBuilt;
    }

    private void OnDisable()
    {
        GameEvents.ShotFired -= OnShot;
        GameEvents.EnemyKilled -= OnKilled;
        GameEvents.EnemyLeaked -= OnLeaked;
        GameEvents.TurretBuilt -= OnBuilt;
        if (Instance == this) Instance = null;
    }

    public void Flash(Vector3 at, int count = 1) { Emit(flash, at, count); }
    public void Sparks(Vector3 at, int count) { Emit(sparks, at, count); }
    public void Smoke(Vector3 at, int count = 1) { Emit(smoke, at, count); }

    private static void Emit(ParticleSystem system, Vector3 at, int count)
    {
        if (system == null) return;
        var where = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
        system.Emit(where, count);
    }

    private void OnShot(Turret turret)
    {
        Shots++;
        Flash(turret.firePoint.position);
        Sparks(turret.firePoint.position, 3);
        if (turret.TryGetComponent(out TurretVisual visual)) visual.Kick();
    }

    private void OnBuilt(GameObject turret)
    {
        Builds++;
        Vector3 at = turret.transform.position;
        Smoke(at + Vector3.up * 0.3f, 10);
        Sparks(at + Vector3.up * 0.5f, 14);
    }

    private void OnKilled(Enemies enemy)
    {
        Kills++;
        Vector3 at = enemy.transform.position + Vector3.up * 0.5f;
        Flash(at, 2);
        Sparks(at, 18);
        Smoke(at, 5);
        Emit(coins, at + Vector3.up, 6);
        CoinPop.Show(at + Vector3.up * 1.6f, enemy.value);
        if (enemy.TryGetComponent(out EnemyVisual visual)) visual.Wreck();
    }

    private void OnLeaked(Enemies enemy)
    {
        Leaks++;
        Sparks(enemy.transform.position, 24);
        Smoke(enemy.transform.position, 8);
        if (UiSettings.ReducedMotion) return;   // no full-screen flash
        if (leak == null) leak = MakeLeakOverlay();
        leakAlpha = 0.32f;
        leak.enabled = true;
    }

    private Image MakeLeakOverlay()
    {
        var canvas = new GameObject("LeakFlash", typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // under the HUD
        var image = new GameObject("Red", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(canvas.transform, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
        image.raycastTarget = false;
        return image;
    }

    private void Update()
    {
        if (leak == null || !leak.enabled) return;
        // unscaled, so the flash also clears if the last life ends the game
        leakAlpha -= Time.unscaledDeltaTime * 0.7f;
        leak.color = new Color(0.6f, 0.03f, 0.02f, Mathf.Max(0f, leakAlpha));
        if (leakAlpha <= 0f) leak.enabled = false;
    }
}

/// <summary>The "+12" that floats up from a destroyed robot.</summary>
public class CoinPop : MonoBehaviour
{
    private const float Lifetime = 0.9f;
    private TextMeshPro text;
    private float age;

    public static void Show(Vector3 at, int value)
    {
        var pop = new GameObject("CoinPop").AddComponent<CoinPop>();
        pop.text = pop.gameObject.AddComponent<TextMeshPro>();
        pop.text.text = "+$" + value;
        pop.text.fontSize = 9f;
        pop.text.fontStyle = FontStyles.Bold;
        pop.text.alignment = TextAlignmentOptions.Center;
        pop.text.color = new Color(1f, 0.74f, 0.28f);
        pop.text.rectTransform.sizeDelta = new Vector2(6f, 2f);
        pop.transform.position = at;
    }

    private void LateUpdate()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * Time.deltaTime * 1.8f;
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
        text.alpha = Mathf.Clamp01((Lifetime - age) * 2.5f);
        if (age >= Lifetime) Destroy(gameObject);
    }
}
