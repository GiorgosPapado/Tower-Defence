using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pins the physical facts of the generated Main scene and prefabs that the simulation and the trained policy depend
/// on, so an art change cannot move them: nodes, build-slot order, path, enemy colliders, turret fire points and stats.
/// Golden/scene_invariants.json is recorded on purpose only, by running the explicit test Record_Scene_Invariants.
/// </summary>
public class ArtInvariantTests
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [Serializable]
    private class NodeInfo
    {
        public string name;
        public Vector3 position, eulerAngles, scale, colliderCenter, colliderSize;
        public bool colliderEnabled;
    }

    [Serializable]
    private class EnemyInfo
    {
        public string name, tag;
        public Vector3 scale, capsuleCenter;
        public float capsuleRadius, capsuleHeight;
        public int capsuleDirection, collidersInHierarchy;
        public bool isTrigger;
        public float health, speed, armor;
        public int value;
    }

    [Serializable]
    private class TurretInfo
    {
        public string name;
        public int cost, damageOverTime, bulletDamage, collidersInHierarchy;
        public float range, fireRate, turnSpeed, slowPct, explosionRadius;
        public bool useLaser;
        public Vector3 scale, firePointOffset, pivotOffset;
    }

    [Serializable]
    private class Snapshot
    {
        public int nodeCount, sceneColliderCount;
        public List<NodeInfo> nodes = new List<NodeInfo>();
        public List<Vector3> slotOrder = new List<Vector3>();
        public List<Vector3> waypoints = new List<Vector3>();
        public Vector3 spawnPoint;
        public List<EnemyInfo> enemies = new List<EnemyInfo>();
        public List<TurretInfo> turrets = new List<TurretInfo>();
    }

    private static string GoldenPath
    {
        get { return Path.Combine(Application.dataPath, "Tests/EditMode/Golden/scene_invariants.json"); }
    }

    [Test]
    public void Scene_And_Prefabs_Match_The_Invariant_Snapshot()
    {
        Assert.IsTrue(File.Exists(GoldenPath), "No golden at " + GoldenPath + ": run Record_Scene_Invariants");
        string[] want = Lines(File.ReadAllText(GoldenPath));
        string[] got = Lines(JsonUtility.ToJson(Capture(), true));
        for (int i = 0; i < Math.Min(want.Length, got.Length); i++)
            Assert.AreEqual(want[i], got[i], "Invariant changed at golden line " + (i + 1));
        Assert.AreEqual(want.Length, got.Length, "Invariant snapshot length changed");
    }

    [Test]
    public void Enemy_Prefabs_Have_Only_Their_Root_Collider()
    {
        foreach (EnemyInfo e in Capture().enemies)
        {
            Assert.AreEqual(1, e.collidersInHierarchy, e.name + " has extra colliders");
            Assert.AreEqual("Enemy", e.tag, e.name);
        }
    }

    [Test, Explicit("Overwrites the golden"), Category("Record")]
    public void Record_Scene_Invariants()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(GoldenPath));
        File.WriteAllText(GoldenPath, JsonUtility.ToJson(Capture(), true).Replace("\r\n", "\n") + "\n");
        Assert.Ignore("RECORDED " + GoldenPath);
    }

    private static string[] Lines(string json)
    {
        return json.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    }

    private static Snapshot Capture()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var snap = new Snapshot();
        WaveSpawner spawner = UnityEngine.Object.FindFirstObjectByType<WaveSpawner>();
        snap.spawnPoint = spawner.spawnPoint.position;
        snap.sceneColliderCount = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
        CaptureMap(snap);
        CaptureEnemies(snap, spawner);
        CaptureTurrets(snap);
        return snap;
    }

    private static void CaptureMap(Snapshot snap)
    {
        // WayPoints.points is filled in Awake, which does not run in edit mode.
        Transform wp = UnityEngine.Object.FindFirstObjectByType<WayPoints>().transform;
        Transform[] path = Enumerable.Range(0, wp.childCount).Select(wp.GetChild).ToArray();
        snap.waypoints = path.Select(t => t.position).ToList();

        Node[] nodes = UnityEngine.Object.FindObjectsByType<Node>(FindObjectsSortMode.None)
            .OrderBy(n => n.transform.position.x).ThenBy(n => n.transform.position.z).ToArray();
        snap.nodeCount = nodes.Length;
        foreach (Node n in nodes)
        {
            var box = n.GetComponent<BoxCollider>();
            snap.nodes.Add(new NodeInfo
            {
                name = n.name, position = n.transform.position, eulerAngles = n.transform.eulerAngles,
                scale = n.transform.lossyScale, colliderCenter = box.center, colliderSize = box.size,
                colliderEnabled = box.enabled,
            });
        }
        snap.slotOrder = BuilderContext.SelectSlots(nodes, path).Select(n => n.transform.position).ToList();
    }

    private static void CaptureEnemies(Snapshot snap, WaveSpawner spawner)
    {
        IEnumerable<Transform> prefabs = spawner.waves.SelectMany(w => w.groups).Select(g => g.enemyPrefab)
            .Concat(new[] { spawner.enemyPrefab }).Distinct().OrderBy(t => t.name, StringComparer.Ordinal);
        foreach (Transform t in prefabs)
        {
            var capsule = t.GetComponent<CapsuleCollider>();
            var e = t.GetComponent<Enemies>();
            snap.enemies.Add(new EnemyInfo
            {
                name = t.name, tag = t.tag, scale = t.localScale, capsuleCenter = capsule.center,
                capsuleRadius = capsule.radius, capsuleHeight = capsule.height, capsuleDirection = capsule.direction,
                collidersInHierarchy = t.GetComponentsInChildren<Collider>(true).Length, isTrigger = capsule.isTrigger,
                health = e.health, speed = e.startSpeed, armor = e.armor, value = e.value,
            });
        }
    }

    private static void CaptureTurrets(Snapshot snap)
    {
        Shop shop = UnityEngine.Object.FindFirstObjectByType<Shop>();
        foreach (TurretBlueprint bp in new[] { shop.standardTurret, shop.missileLauncher, shop.LaserLauncher })
        {
            var t = bp.prefab.GetComponent<Turret>();
            Bullet bullet = t.bulletPrefab != null ? t.bulletPrefab.GetComponent<Bullet>() : null;
            Vector3 root = bp.prefab.transform.position;
            snap.turrets.Add(new TurretInfo
            {
                name = bp.prefab.name, cost = bp.cost, range = t.range, fireRate = t.fireRate, turnSpeed = t.turnSpeed,
                useLaser = t.useLaser, damageOverTime = t.damageOverTime, slowPct = t.slowPct,
                bulletDamage = bullet != null ? bullet.damage : 0,
                explosionRadius = bullet != null ? bullet.explosionRadius : 0f,
                collidersInHierarchy = bp.prefab.GetComponentsInChildren<Collider>(true).Length,
                scale = bp.prefab.transform.localScale,
                firePointOffset = t.firePoint.position - root, pivotOffset = t.partToRotate.position - root,
            });
        }
    }
}
