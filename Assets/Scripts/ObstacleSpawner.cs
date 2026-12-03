using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public GameObject colorGatePrefab;
    public GameObject energySpherePrefab;
    public GameObject neutralBarrierPrefab;

    [Header("Spawn")]
    public bool spawnAhead = true;
    public float spawnDistanceAhead = 60f;
    public float minSpawnGapZ = 12f;
    public float maxSpawnGapZ = 20f;
    public int maxActive = 18;
    public float laneWidth = 3f;
    public float despawnBehindDistance = 20f;

    [Header("Difficulty")]
    public float minGapAtSpeed = 10f;
    public float maxGapAtSpeed = 16f;
    public float speedForTightSpawn = 24f;

    public float firstSpawnZ = 200f;
    private float nextSpawnZ;
    private bool initialized;
    private readonly List<GameObject> active = new List<GameObject>();
    private RunnerColor lastColor = RunnerColor.Red;

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        nextSpawnZ = Mathf.Max(firstSpawnZ, (player != null ? player.position.z : 0f) + 35f);
        initialized = true;
    }

    void Update()
    {
        if (!spawnAhead || player == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsRunning) return;

        Cleanup();
        float speed = 14f;
        var pc = player.GetComponent<PlayerController>();
        if (pc != null) speed = pc.CurrentSpeed;
        float t = Mathf.InverseLerp(14f, speedForTightSpawn, speed);
        float gapMin = Mathf.Lerp(minSpawnGapZ, minGapAtSpeed, t);
        float gapMax = Mathf.Lerp(maxSpawnGapZ, maxGapAtSpeed, t);

        while (active.Count < maxActive && nextSpawnZ < player.position.z + spawnDistanceAhead)
        {
            SpawnOne(nextSpawnZ);
            nextSpawnZ += Random.Range(gapMin, gapMax);
        }
    }

    private void Cleanup()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var go = active[i];
            if (go == null) { active.RemoveAt(i); continue; }
            if (player != null && go.transform.position.z < player.position.z - despawnBehindDistance)
            {
                Destroy(go);
                active.RemoveAt(i);
            }
        }
    }

    private void SpawnOne(float z)
    {
        int roll = Random.Range(0, 100);
        GameObject prefab = null;
        Vector3 pos = new Vector3(0f, 0f, z);
        RunnerColor color = PickColor();

        if (roll < 55 && colorGatePrefab != null)
        {
            prefab = colorGatePrefab;
            pos = new Vector3(0f, 1.5f, z);
        }
        else if (roll < 80 && energySpherePrefab != null)
        {
            prefab = energySpherePrefab;
            float lane = (Random.Range(0, 3) - 1) * laneWidth;
            pos = new Vector3(lane, 1.0f, z);
        }
        else if (neutralBarrierPrefab != null)
        {
            prefab = neutralBarrierPrefab;
            float lane = (Random.Range(0, 3) - 1) * laneWidth;
            pos = new Vector3(lane, 0.5f, z);
        }
        else if (colorGatePrefab != null)
        {
            prefab = colorGatePrefab;
            pos = new Vector3(0f, 1.5f, z);
        }

        if (prefab == null) return;
        GameObject go = Instantiate(prefab, pos, Quaternion.identity, transform);
        go.name = prefab.name + "_Spawned";

        var obs = go.GetComponent<Obstacle>();
        if (obs != null)
        {
            if (obs.type == ObstacleType.ColorGate)
            {
                obs.requiredColor = color;
                ApplyColor(go, color);
            }
            else if (obs.type == ObstacleType.EnergyCore)
            {
                obs.requiredColor = color;
                ApplyColor(go, color);
            }
            else if (obs.type == ObstacleType.NeutralBarrier)
            {
                var r = go.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null) { /* keep */ }
            }
        }

        var motion = go.GetComponent<ObstacleMotion>();
        if (motion == null) motion = go.AddComponent<ObstacleMotion>();
        if (obs != null && obs.type == ObstacleType.EnergyCore)
        {
            motion.spin = true; motion.spinSpeed = new Vector3(0, 120f, 0); motion.bob = true; motion.bobAmplitude = 0.2f;
        }
        else if (obs != null && obs.type == ObstacleType.ColorGate)
        {
            motion.pulse = true; motion.pulseAmount = 0.03f; motion.pulseSpeed = 2.2f;
        }

        active.Add(go);
    }

    private RunnerColor PickColor()
    {
        // Bias toward changing color sometimes to force interaction.
        if (Random.value < 0.35f)
        {
            lastColor = (RunnerColor)(((int)lastColor + Random.Range(1, 3)) % 3);
        }
        else
        {
            lastColor = (RunnerColor)Random.Range(0, 3);
        }
        return lastColor;
    }

    private void ApplyColor(GameObject go, RunnerColor color)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        Color c = ColorState.ToUnityColor(color);
        if (r.material.HasProperty("_Color")) r.material.color = c;
        if (r.material.HasProperty("_EmissionColor")) { r.material.EnableKeyword("_EMISSION"); r.material.SetColor("_EmissionColor", c * 0.4f); }
    }
}
