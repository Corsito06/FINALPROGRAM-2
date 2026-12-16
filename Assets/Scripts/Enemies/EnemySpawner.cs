using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public GameObject[] enemyPrefabs;
    public Transform spawnPoint;
    public float initialDelay = 1.5f;
    public float spawnInterval = 5f;
    public int maxAliveEnemies = 4;
    public int maxGlobalEnemies = 0;
    public float spawnRadius = 0f;
    public bool chasePlayerImmediately = true;

    private readonly List<GameObject> spawnedEnemies = new List<GameObject>();

    public int AliveCount
    {
        get
        {
            CleanupDeadEnemies();
            return spawnedEnemies.Count;
        }
    }

    private void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            yield return null;
        }

        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(initialDelay);
        }

        while (true)
        {
            while (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                yield return null;
            }

            CleanupDeadEnemies();

            bool canSpawnLocal = spawnedEnemies.Count < maxAliveEnemies;
            bool canSpawnGlobal = maxGlobalEnemies <= 0 || EnemyBase.ActiveEnemyCount < maxGlobalEnemies;
            GameObject prefabToSpawn = GetEnemyPrefabToSpawn();

            if (prefabToSpawn != null && canSpawnLocal && canSpawnGlobal)
            {
                SpawnEnemy(prefabToSpawn);
            }

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private GameObject GetEnemyPrefabToSpawn()
    {
        if (enemyPrefabs != null && enemyPrefabs.Length > 0)
        {
            int validCount = 0;
            for (int i = 0; i < enemyPrefabs.Length; i++)
            {
                if (enemyPrefabs[i] != null)
                {
                    validCount++;
                }
            }

            if (validCount > 0)
            {
                int targetIndex = Random.Range(0, validCount);
                for (int i = 0; i < enemyPrefabs.Length; i++)
                {
                    if (enemyPrefabs[i] == null)
                    {
                        continue;
                    }

                    if (targetIndex == 0)
                    {
                        return enemyPrefabs[i];
                    }

                    targetIndex--;
                }
            }
        }

        return enemyPrefab;
    }

    private void SpawnEnemy(GameObject prefabToSpawn)
    {
        Transform origin = spawnPoint != null ? spawnPoint : transform;
        Vector3 randomOffset = Vector3.zero;

        if (spawnRadius > 0f)
        {
            Vector2 circle = Random.insideUnitCircle * spawnRadius;
            randomOffset = new Vector3(circle.x, 0f, circle.y);
        }

        Vector3 targetPosition = origin.position + randomOffset;
        if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            targetPosition = hit.position;
        }

        GameObject enemyObject = Instantiate(prefabToSpawn, targetPosition, origin.rotation);
        if (chasePlayerImmediately)
        {
            EnemyBase enemy = enemyObject.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                enemy.Provoke();
            }
        }
        spawnedEnemies.Add(enemyObject);
    }

    private void CleanupDeadEnemies()
    {
        spawnedEnemies.RemoveAll(item =>
        {
            if (item == null)
            {
                return true;
            }

            EnemyBase enemy = item.GetComponent<EnemyBase>();
            return enemy != null && enemy.CurrentState == EnemyState.Muerto;
        });
    }
}
