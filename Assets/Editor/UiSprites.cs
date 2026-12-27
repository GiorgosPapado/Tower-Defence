using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws the UI sprites (rounded panels and line icons) from signed distances, so no third-party art is needed.
/// Deterministic; the PNG files are rewritten on every build.
/// </summary>
public static class UiSprites
{
    const string Dir = "Assets/Art/UI";

    public static Sprite Fill() { return Save("panel_fill", 48, p => Box(p, Vector2.zero, new Vector2(23.5f, 23.5f), 9f), 12); }
    public static Sprite Outline() { return Save("panel_line", 48, p => Mathf.Abs(Box(p, Vector2.zero, new Vector2(23f, 23f), 9f) + 0.5f) - 0.9f, 12); }
    public static Sprite Bar() { return Save("bar", 8, p => -1f, 0); }

    // Icons are drawn on a 96 px canvas with the origin in the middle and y pointing up. Each has its own shape.
    public static Sprite Standard()
    {
        return Save("icon_standard", 96, p => Min(
            Box(p, new Vector2(-11f, 14f), new Vector2(6f, 24f), 2f), Box(p, new Vector2(11f, 14f), new Vector2(6f, 24f), 2f),
            Box(p, new Vector2(0f, -16f), new Vector2(24f, 12f), 5f), Box(p, new Vector2(0f, -34f), new Vector2(34f, 5f), 2f)), 0);
    }

    public static Sprite Missile()
    {
        return Save("icon_missile", 96, p => Min(
            Box(p, new Vector2(0f, -2f), new Vector2(11f, 24f), 3f), Triangle(p, new Vector2(0f, 32f), 12f, 16f),
            Triangle(p, new Vector2(-15f, -18f), 9f, 24f), Triangle(p, new Vector2(15f, -18f), 9f, 24f),
            Box(p, new Vector2(0f, -36f), new Vector2(6f, 5f), 2f)), 0);
    }

    public static Sprite Laser()
    {
        return Save("icon_laser", 96, p =>
        {
            float diamond = (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 20f) * 0.7071f;
            float rays = Min(Box(p, new Vector2(0f, 33f), new Vector2(3.5f, 9f), 2f), Box(p, new Vector2(0f, -33f), new Vector2(3.5f, 9f), 2f),
                Box(p, new Vector2(33f, 0f), new Vector2(9f, 3.5f), 2f), Box(p, new Vector2(-33f, 0f), new Vector2(9f, 3.5f), 2f));
            return Mathf.Min(diamond, rays);
        }, 0);
    }

    /// <summary>A long bolt through three coils.</summary>
    public static Sprite Railgun()
    {
        return Save("icon_railgun", 96, p => Min(
            Box(p, new Vector2(-6f, 0f), new Vector2(32f, 4f), 2f), Triangle(new Vector2(p.y, p.x), new Vector2(0f, 42f), 11f, 18f),
            Box(p, new Vector2(-28f, 0f), new Vector2(4f, 20f), 2f), Box(p, new Vector2(-12f, 0f), new Vector2(4f, 20f), 2f),
            Box(p, new Vector2(4f, 0f), new Vector2(4f, 20f), 2f)), 0);
    }

    /// <summary>A plus sign.</summary>
    public static Sprite Repair()
    {
        return Save("icon_repair", 96, p => Min(Box(p, Vector2.zero, new Vector2(12f, 36f), 4f), Box(p, Vector2.zero, new Vector2(36f, 12f), 4f)), 0);
    }

    /// <summary>A snowflake: three crossed bars with a small tip on each arm.</summary>
    public static Sprite Frost()
    {
        return Save("icon_frost", 96, p =>
        {
            float d = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                Vector2 q = Quaternion.Euler(0f, 0f, 60f * i) * p;
                d = Min(d, Box(q, new Vector2(0f, 20f), new Vector2(3.5f, 20f), 2f), Box(q, new Vector2(0f, 28f), new Vector2(10f, 3f), 2f));
            }
            return d;
        }, 0);
    }

    public static Sprite Heart()
    {
        return Save("icon_heart", 96, p => Mathf.Min(
            Mathf.Min((p - new Vector2(-15f, 10f)).magnitude - 19f, (p - new Vector2(15f, 10f)).magnitude - 19f),
            Mathf.Max((Mathf.Abs(p.x) * 0.72f - (p.y + 34f) * 0.69f), p.y - 6f)), 0);
    }

    public static Sprite Coin()
    {
        return Save("icon_coin", 96, p => Mathf.Min(Mathf.Abs(p.magnitude - 34f) - 5f, Box(p, Vector2.zero, new Vector2(6f, 17f), 3f)), 0);
    }

    /// <summary>A die face, 1 to 6: a rounded square with the pips cut out.</summary>
    public static Sprite Die(int face)
    {
        var pips = new System.Collections.Generic.List<Vector2>();
        if (face % 2 == 1) pips.Add(Vector2.zero);
        if (face >= 2) { pips.Add(new Vector2(-16f, 16f)); pips.Add(new Vector2(16f, -16f)); }
        if (face >= 4) { pips.Add(new Vector2(16f, 16f)); pips.Add(new Vector2(-16f, -16f)); }
        if (face == 6) { pips.Add(new Vector2(-16f, 0f)); pips.Add(new Vector2(16f, 0f)); }
        return Save("die" + face, 64, p =>
        {
            float d = Box(p, Vector2.zero, new Vector2(31f, 31f), 12f);
            foreach (Vector2 pip in pips) d = Mathf.Max(d, 6f - (p - pip).magnitude);
            return d;
        }, 0);
    }

    public static Sprite Ring()
    {
        return Save("ring", 96, p => Mathf.Abs(p.magnitude - 39f) - 7f, 0);
    }

    public static Sprite Pause()
    {
        return Save("icon_pause", 96, p => Min(Box(p, new Vector2(-15f, 0f), new Vector2(8f, 30f), 2f),
            Box(p, new Vector2(15f, 0f), new Vector2(8f, 30f), 2f)), 0);
    }

    static float Min(params float[] values)
    {
        float m = values[0];
        foreach (float v in values) m = Mathf.Min(m, v);
        return m;
    }

    static float Box(Vector2 p, Vector2 centre, Vector2 half, float radius)
    {
        var d = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - half + Vector2.one * radius;
        return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
    }

    // Upward isosceles triangle with its tip at 'tip'.
    static float Triangle(Vector2 p, Vector2 tip, float halfBase, float height)
    {
        float down = tip.y - p.y;
        float side = (Mathf.Abs(p.x - tip.x) * height - down * halfBase) / Mathf.Sqrt(height * height + halfBase * halfBase);
        return Mathf.Max(side, down - height);
    }

    static Sprite Save(string name, int size, Func<Vector2, float> distance, int border)
    {
        Directory.CreateDirectory(Dir);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = distance(new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f));
            }
        tex.SetPixels32(pixels);
        string path = Dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = Vector4.one * border;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
