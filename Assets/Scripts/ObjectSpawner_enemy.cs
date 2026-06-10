using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectSpawner_Enemy : MonoBehaviour
{
    [Header("Settings")]
    public LayerMask groundLayer;
    public GameObject enemyPrefab;
    public Camera mainCamera;
    public Transform[] customSpawnPoints;

    [Header("Spawn Settings")]
    public float baseSpawnInterval = 18f;
    public int baseMaxEnemies = 1;
    public float minSpawnInterval = 10f;
    public int maxEnemiesLimit = 3;

    [Header("Spawn Area")]
    public float spawnAreaWidth = 40f;
    public float spawnAreaHeight = 20f;
    public float spawnOffsetY = 1f;
    public int maxRaycastAttempts = 20;

    [Header("Difficulty")]
    public int scoreThresholdToStart = 80;
    public int enemiesAddedPerLevel = 1;
    public float speedIncreasePerLevel = 0.08f;

    [Header("Advanced")]
    public float minDistanceFromPlayer = 5f;
    public float horizontalClearance = 0.8f;  // ⭐ Jarak aman dari tembok kiri/kanan
    public bool showDebugGizmos = true;

    private float currentSpawnInterval;
    private int currentMaxEnemies;
    private int chaosLevel = 0;
    private List<GameObject> spawnedEnemies = new List<GameObject>();
    private Transform player;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        player = GameObject.FindWithTag("Player")?.transform;

        currentMaxEnemies = baseMaxEnemies;
        currentSpawnInterval = baseSpawnInterval;

        StartCoroutine(SpawnEnemiesLoop());
        ScoreManager.OnDifficultyIncreased += HandleDifficultyIncrease;

        Debug.Log($"[SPAWNER] Flexible Mode: Area {spawnAreaWidth}x{spawnAreaHeight}, spawn/{baseSpawnInterval}s");
    }

    private void OnDestroy()
    {
        ScoreManager.OnDifficultyIncreased -= HandleDifficultyIncrease;
    }

    private void HandleDifficultyIncrease(int difficultyLevel)
    {
        int currentScoreEstimate = difficultyLevel * 10;
        if (currentScoreEstimate < scoreThresholdToStart) return;

        chaosLevel = difficultyLevel - (scoreThresholdToStart / 10) + 1;
        currentMaxEnemies = Mathf.Min(baseMaxEnemies + (chaosLevel * enemiesAddedPerLevel), maxEnemiesLimit);
        currentSpawnInterval = Mathf.Max(baseSpawnInterval - (chaosLevel * speedIncreasePerLevel), minSpawnInterval);

        Debug.Log($"[SPAWNER] Score {currentScoreEstimate} | Max: {currentMaxEnemies} | Interval: {currentSpawnInterval:F1}s");
    }

    private IEnumerator SpawnEnemiesLoop()
    {
        yield return new WaitForSeconds(3f);
        while (true)
        {
            if (ActiveEnemyCount() < currentMaxEnemies)
            {
                SpawnEnemy();
            }
            yield return new WaitForSeconds(currentSpawnInterval);
        }
    }

    private void SpawnEnemy()
    {
        Vector3? spawnPos = FindValidSpawnPosition();

        if (spawnPos.HasValue)
        {
            GameObject enemy = Instantiate(enemyPrefab, spawnPos.Value, Quaternion.identity);
            spawnedEnemies.Add(enemy);
            Debug.Log($"[SPAWNER] Enemy spawned at {spawnPos.Value}");
        }
        else
        {
            Debug.LogWarning("[SPAWNER] No valid spawn position found!");
        }
    }

    private Vector3? FindValidSpawnPosition()
    {
        if (customSpawnPoints != null && customSpawnPoints.Length > 0)
        {
            var validCustom = new List<Vector3>();
            foreach (var point in customSpawnPoints)
            {
                if (IsValidPosition(point.position))
                    validCustom.Add(point.position);
            }
            if (validCustom.Count > 0)
                return validCustom[Random.Range(0, validCustom.Count)];
        }

        Vector3 center = player != null ? player.position : transform.position;

        for (int i = 0; i < maxRaycastAttempts; i++)
        {
            float randomX = Random.Range(center.x - spawnAreaWidth / 2, center.x + spawnAreaWidth / 2);
            float randomY = Random.Range(center.y - spawnAreaHeight / 2, center.y + spawnAreaHeight / 2);
            Vector3 randomPos = new Vector3(randomX, randomY, 0);

            if (IsValidPosition(randomPos))
            {
                return randomPos;
            }
        }

        return null;
    }

    // === ✅ FIXED: Semua raycast pakai Vector2, plus cek tembok kiri/kanan ===
    private bool IsValidPosition(Vector3 pos)
    {
        // Konversi ke Vector2 untuk 2D physics
        Vector2 pos2D = new Vector2(pos.x, pos.y);

        // 1. Jarak dari player
        if (player != null && Vector2.Distance(pos2D, (Vector2)player.position) < minDistanceFromPlayer)
            return false;

        // 2. Raycast ke bawah untuk cari tanah (PAKAI Vector2!)
        RaycastHit2D groundHit = Physics2D.Raycast(pos2D + Vector2.up * 2f, Vector2.down, 10f, groundLayer);
        if (!groundHit) return false;

        // 3. ⭐ CEK TEMBOK KIRI & KANAN (PAKAI Vector2!)
        Vector2 checkHeight = pos2D + Vector2.up * 0.5f;
        bool hitLeft = Physics2D.Raycast(checkHeight, Vector2.left, horizontalClearance, groundLayer);
        bool hitRight = Physics2D.Raycast(checkHeight, Vector2.right, horizontalClearance, groundLayer);
        if (hitLeft || hitRight) return false;

        // 4. Cek atap
        RaycastHit2D ceiling = Physics2D.Raycast(pos2D, Vector2.up, 2f, groundLayer);
        if (ceiling) return false;

        // 5. Gak overlap dengan enemy lain
        foreach (var enemy in spawnedEnemies)
        {
            if (enemy != null && Vector2.Distance(pos2D, (Vector2)enemy.transform.position) < 2f)
                return false;
        }

        // 6. Batasi jarak dari kamera
        if (mainCamera != null && Vector2.Distance(pos2D, (Vector2)mainCamera.transform.position) > 30f)
            return false;

        return true;
    }

    private int ActiveEnemyCount()
    {
        spawnedEnemies.RemoveAll(e => e == null);
        return spawnedEnemies.Count;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;

        Vector3 center = player != null ? player.position : transform.position;

        Gizmos.color = new Color(1, 0.5f, 0, 0.2f);
        Gizmos.DrawCube(center, new Vector3(spawnAreaWidth, spawnAreaHeight, 1));

        Gizmos.color = Color.gray;
        Gizmos.DrawWireCube(center, new Vector3(spawnAreaWidth, spawnAreaHeight, 1));

        if (player != null)
        {
            Gizmos.color = new Color(1, 0, 0, 0.3f);
            Gizmos.DrawWireSphere(player.position, minDistanceFromPlayer);
        }
    }
}