using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ObjectSpawner : MonoBehaviour
{
    public enum ObjectType { SmallGem, BigGem, Enemy }

    [Header("Settings")]
    public Tilemap tilemap;
    public GameObject[] objectPrefabs;

    // === SUPER AGGRESSIVE SETTINGS ===
    public float baseSpawnInterval = 0.15f;
    public float initialBurstInterval = 0.02f;
    public int baseMaxObjects = 10;
    public int maxObjectsLimit = 30;

    // === DIFFICULTY SCALING ===
    public int enemiesAddedPerLevel = 4;
    public float speedIncreasePerLevel = 0.02f;

    // === PROBABILITY ===
    [Header("Spawn Probability")]
    [Range(0f, 1f)] public float enemyChance = 0.40f;
    [Range(0f, 1f)] public float bigGemChance = 0.25f;

    private float currentSpawnInterval;
    private int currentMaxObjects;
    private float spawnHeightOffset = 2f;

    private List<Vector3> validSpawnPositions = new List<Vector3>();
    private List<GameObject> spawnObjects = new List<GameObject>();

    void Start()
    {
        currentMaxObjects = baseMaxObjects;
        currentSpawnInterval = baseSpawnInterval;

        GatherValidPositions();

        StartCoroutine(InitialBurstSpawn());
        StartCoroutine(MaintenanceSpawn());

        ScoreManager.OnDifficultyIncreased += HandleDifficultyIncrease;
    }

    private void OnDestroy()
    {
        ScoreManager.OnDifficultyIncreased -= HandleDifficultyIncrease;
    }

    private IEnumerator InitialBurstSpawn()
    {
        int objectsToSpawn = Mathf.Min(baseMaxObjects, validSpawnPositions.Count);

        for (int i = 0; i < objectsToSpawn; i++)
        {
            SpawnObject();
            yield return new WaitForSeconds(initialBurstInterval);
        }

        Debug.Log($"INITIAL BURST DONE: {objectsToSpawn} objects spawned instantly!");
    }

    private IEnumerator MaintenanceSpawn()
    {
        yield return new WaitForSeconds(1f);

        while (true)
        {
            if (ActiveObjectCount() < currentMaxObjects)
            {
                SpawnObject();
            }
            yield return new WaitForSeconds(currentSpawnInterval);
        }
    }

    private void HandleDifficultyIncrease(int difficultyLevel)
    {
        currentMaxObjects = Mathf.Min(
            baseMaxObjects + (difficultyLevel * enemiesAddedPerLevel),
            maxObjectsLimit
        );

        currentSpawnInterval = Mathf.Max(
            baseSpawnInterval - (difficultyLevel * speedIncreasePerLevel),
            0.05f
        );

        Debug.Log($"LEVEL {difficultyLevel}! Max: {currentMaxObjects} | Interval: {currentSpawnInterval:F2}s");
    }

    private void SpawnObject()
    {
        if (validSpawnPositions.Count == 0) return;

        Vector3 spawnPosition = Vector3.zero;
        bool validPositionFound = false;
        int attempts = 0;
        int maxAttempts = Mathf.Min(validSpawnPositions.Count, 40);

        while (!validPositionFound && attempts < maxAttempts)
        {
            int randomIndex = Random.Range(0, validSpawnPositions.Count);
            Vector3 potentialPosition = validSpawnPositions[randomIndex];

            if (!PositionHasObject(potentialPosition, 1.0f))
            {
                spawnPosition = potentialPosition;
                validPositionFound = true;
            }
            attempts++;
        }

        if (validPositionFound)
        {
            ObjectType objectType = RandomObjectType();
            GameObject gameObject = Instantiate(objectPrefabs[(int)objectType], spawnPosition, Quaternion.identity);
            spawnObjects.Add(gameObject);

            if (objectType != ObjectType.Enemy)
            {
                StartCoroutine(DestroyObjectAfterTime(gameObject, 6f));
            }
        }
    }

    private ObjectType RandomObjectType()
    {
        float roll = Random.value;
        if (roll <= enemyChance) return ObjectType.Enemy;
        if (roll <= enemyChance + bigGemChance) return ObjectType.BigGem;
        return ObjectType.SmallGem;
    }

    private void GatherValidPositions()
    {
        validSpawnPositions.Clear();
        if (tilemap == null) return;

        BoundsInt boundsInt = tilemap.cellBounds;
        TileBase[] allTiles = tilemap.GetTilesBlock(boundsInt);
        Vector3 start = tilemap.CellToWorld(new Vector3Int(boundsInt.xMin, boundsInt.yMin, 0));

        for (int x = 0; x < boundsInt.size.x; x++)
        {
            for (int y = 0; y < boundsInt.size.y; y++)
            {
                int currentIndex = x + y * boundsInt.size.x;
                TileBase tile = allTiles[currentIndex];

                if (tile != null)
                {
                    bool ceilingTooLow = false;
                    if (y + 2 < boundsInt.size.y)
                    {
                        int tileAbove = x + (y + 2) * boundsInt.size.x;
                        if (allTiles[tileAbove] != null) ceilingTooLow = true;
                    }
                    if (ceilingTooLow) continue;

                    bool wallLeft = (x - 1 >= 0) && (allTiles[(x - 1) + y * boundsInt.size.x] != null);
                    bool wallRight = (x + 1 < boundsInt.size.x) && (allTiles[(x + 1) + y * boundsInt.size.x] != null);
                    if (wallLeft && wallRight) continue;

                    Vector3 place = start + new Vector3(x + 0.5f, y + spawnHeightOffset, 0);

                    if (!PositionHasObject(place, 0.8f))
                    {
                        validSpawnPositions.Add(place);
                    }
                }
            }
        }

        Debug.Log($"[Spawner] Found {validSpawnPositions.Count} valid spawn positions");
    }

    private int ActiveObjectCount()
    {
        spawnObjects.RemoveAll(item => item == null);
        return spawnObjects.Count;
    }

    private bool PositionHasObject(Vector3 positionToCheck, float minDistance = 1.3f)
    {
        return spawnObjects.Any(obj =>
            obj != null && Vector3.Distance(obj.transform.position, positionToCheck) < minDistance
        );
    }

    private IEnumerator DestroyObjectAfterTime(GameObject gameObject, float time)
    {
        yield return new WaitForSeconds(time);
        if (gameObject != null)
        {
            Vector3 pos = gameObject.transform.position;
            spawnObjects.Remove(gameObject);
            Destroy(gameObject);
            validSpawnPositions.Add(pos);
        }
    }
}