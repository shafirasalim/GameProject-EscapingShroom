using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ObjectSpawner_Gem : MonoBehaviour
{
    [Header("Settings")]
    public Tilemap tilemap;

    [Header("Gem Prefabs")]
    public GameObject smallGemPrefab;
    public GameObject bigGemPrefab;

    [Header("Spawn Settings")]
    public float baseSpawnInterval = 0.1f;
    public float minSpawnInterval = 0.05f;
    public int baseMaxGems = 8;
    public int maxGemsLimit = 20;

    // Offset kecil saja (0.3 - 0.5) karena posisi Y sudah dihitung presisi di GatherValidPositions
    public float spawnVerticalOffset = 0.4f;

    [Header("Difficulty Scaling")]
    public int gemsAddedPerLevel = 2;
    public float speedIncreasePerLevel = 0.015f;

    [Header("Probability")]
    [Range(0f, 1f)] public float bigGemChance = 0.25f;

    private float currentSpawnInterval;
    private int currentMaxGems;

    // Variabel ini tidak lagi digunakan untuk kalkulasi posisi, tapi biarkan saja untuk kompatibilitas
    private float spawnHeightOffset = 2f;

    private List<Vector3> validSpawnPositions = new List<Vector3>();
    private List<GameObject> spawnedGems = new List<GameObject>();

    void Start()
    {
        currentMaxGems = baseMaxGems;
        currentSpawnInterval = baseSpawnInterval;

        GatherValidPositions();
        StartCoroutine(SpawnGemsLoop());

        ScoreManager.OnDifficultyIncreased += HandleDifficultyIncrease;
    }

    private void OnDestroy()
    {
        ScoreManager.OnDifficultyIncreased -= HandleDifficultyIncrease;
    }

    private void HandleDifficultyIncrease(int difficultyLevel)
    {
        currentMaxGems = Mathf.Min(
            baseMaxGems + (difficultyLevel * gemsAddedPerLevel),
            maxGemsLimit
        );

        currentSpawnInterval = Mathf.Max(
            baseSpawnInterval - (difficultyLevel * speedIncreasePerLevel),
            minSpawnInterval
        );

        Debug.Log($"GEM LEVEL {difficultyLevel}! Max: {currentMaxGems} | Interval: {currentSpawnInterval:F2}s");
    }

    private IEnumerator SpawnGemsLoop()
    {
        yield return new WaitForSeconds(0.5f);

        while (true)
        {
            if (ActiveGemCount() < currentMaxGems)
            {
                SpawnGem();
            }
            yield return new WaitForSeconds(currentSpawnInterval);
        }
    }

    private void SpawnGem()
    {
        if (validSpawnPositions.Count == 0) return;

        Vector3 spawnPosition = Vector3.zero;
        bool validPositionFound = false;
        int attempts = 0;
        int maxAttempts = Mathf.Min(validSpawnPositions.Count, 30);

        while (!validPositionFound && attempts < maxAttempts)
        {
            int randomIndex = Random.Range(0, validSpawnPositions.Count);
            Vector3 potentialPosition = validSpawnPositions[randomIndex];

            if (!PositionHasObject(potentialPosition, 0.9f))
            {
                spawnPosition = potentialPosition;
                validPositionFound = true;
            }
            attempts++;
        }

        if (validPositionFound)
        {
            GameObject gemToSpawn = (Random.value <= bigGemChance) ? bigGemPrefab : smallGemPrefab;

            // POSISI SUDAH BENAR DARI GatherValidPositions, jadi kita langsung instantiate
            // Tidak perlu tambah offset lagi di sini agar tidak dobel-offset
            GameObject gem = Instantiate(gemToSpawn, spawnPosition, Quaternion.identity);

            // Setup sorting order agar gem di DEPAN platform
            SetupGemRenderer(gem, "Items", 10);

            spawnedGems.Add(gem);
            StartCoroutine(DestroyGemAfterTime(gem, 7f));
        }
    }

    // Method untuk setup rendering gem
    private void SetupGemRenderer(GameObject gem, string sortingLayer, int orderInLayer)
    {
        SpriteRenderer sr = gem.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = orderInLayer;
        }
    }

    // === METHOD BARU: Anti-Clipping & Wall Detection ===
    private void GatherValidPositions()
    {
        validSpawnPositions.Clear();
        if (tilemap == null) return;

        BoundsInt bounds = tilemap.cellBounds;
        TileBase[] allTiles = tilemap.GetTilesBlock(bounds);
        Vector3Int size = bounds.size;
        Vector3 start = tilemap.CellToWorld(bounds.min);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                int idx = x + y * size.x;

                // 1. Cek apakah ada tile di posisi ini
                if (allTiles[idx] == null) continue;

                // 2. HARUS PERMUKAAN ATAS (Tidak boleh ada tile tepat di atasnya)
                // Jika ada tile di atas, berarti ini dinding/sisi dalam -> SKIP
                if (y + 1 < size.y && allTiles[x + (y + 1) * size.x] != null)
                    continue;

                // 3. CLEARANCE VERTIKAL (Minimal 2 tile kosong di atas)
                // Agar gem tidak spawn mentok langit-langit
                if (y + 2 < size.y && allTiles[x + (y + 2) * size.x] != null)
                    continue;

                // 4. HINDARI DINDING SAMPING & LORONG SEMPIT
                bool wallLeft = (x - 1 >= 0) && allTiles[(x - 1) + y * size.x] != null;
                bool wallRight = (x + 1 < size.x) && allTiles[(x + 1) + y * size.x] != null;

                // Jika terjepit kiri & kanan (corridor sempit 1 tile), skip
                if (wallLeft && wallRight) continue;

                // 5. HITUNG POSISI SPAWN YANG PRESISI
                // y + 1.0f = batas paling atas tile saat ini (karena y mulai dari 0 di bawah)
                // spawnVerticalOffset = tambahan kecil agar gem "duduk" manis di atas platform
                float spawnY = y + 1.0f + spawnVerticalOffset;

                Vector3 worldPos = start + new Vector3(x + 0.5f, spawnY, 0);

                // 6. CEK OVERLAP DENGAN GEM LAIN
                if (!PositionHasObject(worldPos, 0.8f))
                {
                    validSpawnPositions.Add(worldPos);
                }
            }
        }
        Debug.Log($"[GEM SPAWNER] Found {validSpawnPositions.Count} safe positions.");
    }

    private int ActiveGemCount()
    {
        spawnedGems.RemoveAll(item => item == null);
        return spawnedGems.Count;
    }

    private bool PositionHasObject(Vector3 positionToCheck, float minDistance)
    {
        return spawnedGems.Any(obj =>
            obj != null && Vector3.Distance(obj.transform.position, positionToCheck) < minDistance
        );
    }

    private IEnumerator DestroyGemAfterTime(GameObject gem, float time)
    {
        yield return new WaitForSeconds(time);
        if (gem != null)
        {
            Vector3 pos = gem.transform.position;
            spawnedGems.Remove(gem);
            Destroy(gem);
            validSpawnPositions.Add(pos);
        }
    }
}