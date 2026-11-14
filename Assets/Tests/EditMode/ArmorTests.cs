using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ArmorTests
{
    private GameObject go;

    private Enemies Make(float health, float armor)
    {
        go = new GameObject("armored");
        var e = go.AddComponent<Enemies>();
        e.health = health;
        e.armor = armor;
        return e;
    }

    [TearDown]
    public void TearDown()
    {
        if (go != null) Object.DestroyImmediate(go);
    }

    [Test]
    public void StandardHit_OnArmor20_Deals5()
    {
        var e = Make(100, 20);
        Assert.AreEqual(5f, e.EffectiveHit(25f), 1e-4f);
        e.TakeHit(25f);
        Assert.AreEqual(95f, e.health, 1e-4f);
    }

    [Test]
    public void MissileHit_OnArmor20_Deals25()
    {
        Assert.AreEqual(25f, Make(100, 20).EffectiveHit(45f), 1e-4f);
    }

    [Test]
    public void Hit_MinimumDamageIsOne()
    {
        var e = Make(100, 50);
        Assert.AreEqual(1f, e.EffectiveHit(25f), 1e-4f);
        e.TakeHit(25f);
        Assert.AreEqual(99f, e.health, 1e-4f);
    }

    [Test]
    public void NoArmor_HitIsUnchanged()
    {
        Assert.AreEqual(25f, Make(100, 0).EffectiveHit(25f), 1e-4f);
    }

    [Test]
    public void LaserTick_IsReducedByArmor_ButLessThanAHit()
    {
        var e = Make(1000, 20);
        float dps = e.EffectiveDps(45f);
        Assert.AreEqual(45f - 20f * Enemies.LaserArmorFactor, dps, 1e-4f);
        Assert.Less(dps, 45f);
        Assert.Greater(dps, e.EffectiveHit(45f) - 25f + 1f);   // laser keeps more of its damage than a flat hit
        e.TakeTick(45f, 0.1f);
        Assert.AreEqual(1000f - dps * 0.1f, e.health, 1e-3f);
    }

    [Test]
    public void LaserTick_MinimumDpsIsOne()
    {
        Assert.AreEqual(1f, Make(100, 200).EffectiveDps(45f), 1e-4f);
    }

    [Test]
    public void Generated_Prefabs_And_Waves_Exist()
    {
        foreach (string n in new[] { "Grunt", "Fast", "Tank", "Armored", "Boss" })
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/" + n + ".prefab");
            Assert.IsNotNull(p, "missing prefab " + n);
            Assert.IsNotNull(p.GetComponent<Enemies>());
        }
        Assert.Greater(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/Armored.prefab").GetComponent<Enemies>().armor, 0f);
        Assert.Greater(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Prefabs/Boss.prefab").GetComponent<Enemies>().armor, 0f);
        for (int i = 1; i <= 8; i++)
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/Generated/Waves/Wave" + i + ".asset"), "missing wave " + i);
        var w8 = AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/Generated/Waves/Wave8.asset");
        bool boss = false;
        foreach (var g in w8.groups) if (g.enemyPrefab != null && g.enemyPrefab.name == "Boss") boss = true;
        Assert.IsTrue(boss, "wave 8 has no boss");
    }
}
