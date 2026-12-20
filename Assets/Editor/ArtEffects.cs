using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the effects: the scene's VfxDirector with its particle systems, bullet trails, impact bursts and the laser
/// halo. Everything is renderer-only, without colliders, and switched off at run time when Presentation is inactive.
/// </summary>
public static class ArtEffects
{
    static Material Additive(string name, Color hdr) { return ArtLibrary.Glow(name, hdr); }

    // Same soft dot, but alpha blended, so dark smoke can darken what is behind it.
    static Material SmokeMaterial()
    {
        Material m = ArtLibrary.Glow("FxSmoke", new Color(0.20f, 0.21f, 0.24f, 0.55f));
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem System(Transform parent, string name, Material material, float life, float speed, float size,
        float gravity, int max)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = max;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        var fade = ps.sizeOverLifetime;
        fade.enabled = true;
        fade.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    public static void Director()
    {
        var root = new GameObject("Presentation");
        var director = root.AddComponent<VfxDirector>();
        director.flash = System(root.transform, "Flash", Additive("FxFlash", new Color(3.2f, 1.7f, 0.5f)), 0.09f, 0.2f, 1.5f, 0f, 120);
        director.sparks = System(root.transform, "Sparks", Additive("FxSparks", new Color(3f, 1.4f, 0.35f)), 0.35f, 7f, 0.24f, 0.8f, 600);
        director.smoke = System(root.transform, "Smoke", SmokeMaterial(), 0.8f, 0.9f, 0.9f, -0.05f, 500);
        director.coins = System(root.transform, "Coins", Additive("FxCoins", new Color(2.4f, 1.6f, 0.25f)), 0.7f, 4f, 0.34f, 2f, 120);
    }

    static TrailRenderer Trail(GameObject go, Material material, float time, float width)
    {
        var trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = time;
        trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, 0f);
        trail.minVertexDistance = 0.2f;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        return trail;
    }

    /// <summary>Replaces the ball with a tracer or a missile model and gives it a trail. Damage and size stay.</summary>
    public static void DressBullet(GameObject bullet, bool missile)
    {
        var shell = new GameObject("Shell").transform;
        shell.SetParent(bullet.transform, false);
        Material hot = Additive(missile ? "FxMissileTrail" : "FxTracer",
            missile ? new Color(2.6f, 0.7f, 0.15f) : new Color(2.8f, 1.7f, 0.4f));
        if (missile)
        {
            Material metal = ArtLibrary.Lit("Gunmetal", new Color(0.27f, 0.31f, 0.38f));
            ArtLibrary.Part(shell, "Body", ArtLibrary.Prism(8, 1f), metal, new Vector3(0f, 0f, -0.9f),
                new Vector3(0.6f, 1.4f, 0.6f), new Vector3(90f, 0f, 0f));
            ArtLibrary.Part(shell, "Nose", ArtLibrary.Prism(8, 0.2f), ArtLibrary.Emit(
                ArtLibrary.Lit("AccentMissile", new Color(0.05f, 0.05f, 0.06f)), new Color(2.6f, 0.25f, 0.12f)),
                new Vector3(0f, 0f, 0.5f), new Vector3(0.6f, 0.7f, 0.6f), new Vector3(90f, 0f, 0f));
        }
        else
        {
            Material tracer = ArtLibrary.Emit(ArtLibrary.Lit("Tracer", new Color(0.1f, 0.07f, 0.02f)), new Color(3f, 1.8f, 0.4f));
            ArtLibrary.Part(shell, "Slug", ArtLibrary.Cube(), tracer, Vector3.zero, new Vector3(0.45f, 0.45f, 2.2f));
        }
        bullet.GetComponent<Renderer>().enabled = false;
        var driver = bullet.AddComponent<BulletTrail>();
        driver.shell = shell;
        driver.smoke = missile;
        driver.trail = Trail(bullet, hot, missile ? 0.18f : 0.07f, missile ? 0.4f : 0.2f);
    }

    /// <summary>Adds the second layer of an impact: a fireball and smoke for missiles, a flash for bullets.</summary>
    public static void DressImpact(GameObject impact, bool explosive)
    {
        var extra = new GameObject("Extra");
        extra.transform.SetParent(impact.transform, false);
        if (explosive)
        {
            Burst(System(extra.transform, "Fireball", Additive("FxFire", new Color(3f, 0.9f, 0.18f)), 0.35f, 5f, 2.0f, 0f, 30), 14);
            Burst(System(extra.transform, "Cloud", SmokeMaterial(), 0.9f, 3f, 1.8f, -0.05f, 30), 10);
        }
        else
            Burst(System(extra.transform, "Pop", Additive("FxFlash", new Color(3.2f, 1.7f, 0.5f)), 0.1f, 0.1f, 1.1f, 0f, 4), 1);
        extra.SetActive(false);
        impact.AddComponent<ImpactDetail>().extra = extra;
    }

    static void Burst(ParticleSystem ps, int count)
    {
        var main = ps.main;
        main.loop = false;
        main.duration = 0.2f;
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    /// <summary>A wide faint line around the laser beam and a glow where it hits.</summary>
    public static void DressLaser(Transform root, TurretVisual visual)
    {
        var go = new GameObject("Halo");
        go.transform.SetParent(root, false);
        var halo = go.AddComponent<LineRenderer>();
        halo.positionCount = 2;
        halo.startWidth = halo.endWidth = 0.65f;
        halo.useWorldSpace = true;
        halo.sharedMaterial = Additive("FxBeamHalo", new Color(0.04f, 0.5f, 0.75f, 0.6f));
        halo.shadowCastingMode = ShadowCastingMode.Off;
        halo.enabled = false;
        visual.halo = halo;

        var hit = new GameObject("HitGlow").transform;
        hit.SetParent(root, false);
        ArtLibrary.Pool(hit, Additive("FxBeamHit", new Color(0.3f, 2.2f, 3f)), Vector3.zero, 1.4f);
        hit.gameObject.SetActive(false);
        visual.hitGlow = hit;
    }
}
