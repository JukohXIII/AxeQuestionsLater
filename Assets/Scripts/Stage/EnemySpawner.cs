using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SpawnEntry
{
    public GameObject prefab;
    public int count = 3;
}

[Serializable]
public class Wave
{
    public SpawnEntry[] entries;
    public float delayBeforeWave;
    public float delayBetweenSpawns;
}

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("If empty, found by the 'Player' tag.")]
    [SerializeField] private Transform player;
    [Tooltip("Spawn points closer than this to the player are skipped.")]
    [SerializeField] private float minDistanceFromPlayer = 6f;
    [Tooltip("Max enemies alive at once. The rest waits.")]
    [SerializeField] private int maxAlive = 2;
    [SerializeField] private Wave[] waves;
    private const float MinSpacing = 1.5f;       // a point is skipped while an enemy stands this close to it
    private const float PointCooldown = 2f;      // seconds a point stays unused after a spawn on it
    private const float MaxBlockedWait = 3f;     // after that, spacing is ignored so a wave never stalls

    private readonly Dictionary<Transform, float> lastSpawnTime = new();

    public event Action<int> OnWaveStarted;   // wave index
    public event Action OnAllWavesCleared;

    private readonly HashSet<Health> alive = new();

    private void Start()
    {
        // The map decides what spawns: the scene's own waves are only used when it is opened without one
        EncounterDefinition encounter = RunMap.Current?.encounter;
        if (encounter != null)
        {
            waves = encounter.waves;
            maxAlive = encounter.maxAlive;
            PlaytestLog.Mark("encounter", encounter.name, RunMap.Current.floor);
        }

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        for (int i = 0; i < waves.Length; i++)
        {
            Wave wave = waves[i];
            yield return new WaitForSeconds(wave.delayBeforeWave);
            OnWaveStarted?.Invoke(i);

            var queue = new List<GameObject>();
            foreach (var entry in wave.entries)
                for (int n = 0; n < entry.count; n++)
                    queue.Add(entry.prefab);
            Shuffle(queue);

            foreach (var prefab in queue)
            {
                yield return new WaitUntil(() => AliveCount() < maxAlive);
                yield return SpawnWhenClear(prefab);
                yield return new WaitForSeconds(wave.delayBetweenSpawns);
            }

            yield return new WaitUntil(() => AliveCount() == 0);
        }

        OnAllWavesCleared?.Invoke();

    }

    private int AliveCount()
    {
        alive.RemoveWhere(h => h == null);
        return alive.Count;
    }

    // Waits for a free spawn point instead of stacking two enemies on the same spot.
    private IEnumerator SpawnWhenClear(GameObject prefab)
    {
        if (prefab == null || spawnPoints.Length == 0)
        {
            yield break;
        }
        float waited = 0f;

        while (true)
        {
            Transform point = PickSpawnPoint(ignoreSpacing: waited >= MaxBlockedWait);
            if (point != null)
            {
                Spawn(prefab, point);
                yield break;
            }
            waited += Time.deltaTime;
            yield return null;
        }
    }

    private void Spawn(GameObject prefab, Transform point)
    {
        GameObject enemy = Instantiate(prefab, point.position, Quaternion.identity);
        lastSpawnTime[point] = Time.time;

        if (!enemy.TryGetComponent<Health>(out var health)) return;

        alive.Add(health);
        health.OnDeath += () => alive.Remove(health);
    }

    private Transform PickSpawnPoint(bool ignoreSpacing)
    {
        var farEnough = new List<Transform>();
        Transform farthest = null;
        float farthestDistance = -1f;

        foreach (var point in spawnPoints)
        {
            if (!IsClear(point, ignoreSpacing)) continue;

            float distance = player != null ? Vector2.Distance(point.position, player.position) : float.MaxValue;
            if (distance >= minDistanceFromPlayer) farEnough.Add(point);
            if (distance > farthestDistance) { farthestDistance = distance; farthest = point; }
        }

        if (farEnough.Count > 0) return farEnough[UnityEngine.Random.Range(0, farEnough.Count)];
        return farthest;   // every free point is close to the player: take the farthest one
    }

    private bool IsClear(Transform point, bool ignoreSpacing)
    {
        if (lastSpawnTime.TryGetValue(point, out float t) && Time.time - t < PointCooldown) return false;
        if (ignoreSpacing) return true;

        foreach (var health in alive)
            if (health != null && Vector2.Distance(health.transform.position, point.position) < MinSpacing)
                return false;
        return true;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void OnGizmosSelected()
    {
        if (spawnPoints == null) return;
        Gizmos.color = Color.green;
        foreach (var p in spawnPoints)
            if (p != null) Gizmos.DrawWireSphere(p.position, 0.4f);
    }
}