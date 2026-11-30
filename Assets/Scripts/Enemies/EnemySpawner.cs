using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public PlayerController playerController;
    public GameManager manager;
    public Transform enemyContainer;

    [Header("Spawn Distance")]
    public float baseSpawnDistance = 100f;
    public float distanceReductionPerDifficulty = 15f;
    public float minimumSpawnInterval = 40f;
    public float spawnHeightAhead = 8f;

    [Header("Spawn Position")]
    public float minX = -4.7f;
    public float maxX = 4.7f;

    [Header("Spider Muffin Respawn")]
    public float spiderMuffinRespawnDistance = 50f;

    private float nextSpiderMuffinSpawnHeight;
    private bool spiderMuffinOnCooldown;

    private EnemiesData[] availableEnemies;
    private int difficulty;
    private System.Random enemyRandom;

    private float lastSpawnHeight;
    private bool initialized;

    private class ActiveEnemy
    {
        public EnemiesData data;
        public GameObject instance;
    }

    private readonly List<ActiveEnemy> activeEnemies = new List<ActiveEnemy>();

    public void Configure(EnemiesData[] enemies, int levelDifficulty, int seed)
    {
        foreach (ActiveEnemy enemy in activeEnemies)
        {
            if (enemy.instance != null) Destroy(enemy.instance);
        }

        activeEnemies.Clear();

        availableEnemies = enemies;
        difficulty = Mathf.Max(1, levelDifficulty);

        enemyRandom = new System.Random(unchecked(seed ^ 0x419A72B));

        lastSpawnHeight = player != null ? player.position.y : 0f;

        initialized = availableEnemies != null && availableEnemies.Length > 0;

        spiderMuffinOnCooldown = false;
        nextSpiderMuffinSpawnHeight = 0f;
    }

    private void Update()
    {
        if (!initialized || manager == null || manager.isGameOver) return;

        if (player == null || playerController == null) return;

        if (!playerController.ControlsReady || !playerController.alreadyJumped) return;

        float spawnInterval = Mathf.Max(minimumSpawnInterval, baseSpawnDistance - (difficulty - 1) * distanceReductionPerDifficulty);
        float distanceTravelled = player.position.y - lastSpawnHeight;

        if (distanceTravelled >= spawnInterval)
        {
            lastSpawnHeight = player.position.y;
            TrySpawnEnemy();
        }
    }

    private void TrySpawnEnemy()
    {
        if (availableEnemies == null || availableEnemies.Length == 0) return;

        activeEnemies.RemoveAll(enemy => enemy.instance == null);

        List<EnemiesData> candidates = new List<EnemiesData>();
        int totalWeight = 0;

        foreach (EnemiesData enemy in availableEnemies)
        {
            if (enemy == null || enemy.enemyPrefab == null || enemy.spawnWeight <= 0) continue;
            if(difficulty < enemy.minDifficulty) continue;

            int activeCount = CountActiveEnemies(enemy);

            if (enemy.maxSimultaneous > 0 && activeCount >= enemy.maxSimultaneous) continue;

            candidates.Add(enemy);
            totalWeight += enemy.spawnWeight;

            if (IsSpiderMuffin(enemy) && spiderMuffinOnCooldown && player.position.y < nextSpiderMuffinSpawnHeight) continue;
        }

        if (candidates.Count == 0 || totalWeight <= 0) return;

        int selection = enemyRandom.Next(0, totalWeight);

        EnemiesData selectedEnemy = null;

        foreach (EnemiesData enemy in candidates)
        {
            selection -= enemy.spawnWeight;

            if (selection < 0)
            {
                selectedEnemy = enemy;
                break;
            }
        }

        if (selectedEnemy == null) return;
        SpawnEnemy(selectedEnemy);
    }

    private int CountActiveEnemies(EnemiesData data)
    {
        int count = 0;

        foreach (ActiveEnemy enemy in activeEnemies)
        {
            if (enemy.data == data && enemy.instance != null) count++;
        }

        return count;
    }

    private void SpawnEnemy(EnemiesData data)
    {
        float x = Mathf.Lerp(minX, maxX, (float)enemyRandom.NextDouble());
        float y = player.position.y + spawnHeightAhead;

        Vector3 position = new Vector3(x, y, 0f);

        GameObject instance = Instantiate(data.enemyPrefab, position, Quaternion.identity, enemyContainer);

        activeEnemies.Add(new ActiveEnemy{data = data, instance = instance});

        EnemyController controller = instance.GetComponent<EnemyController>();

        if (controller != null)
        {
            controller.SetSpawner(this);
            controller.ConfigureDifficulty(difficulty);
        }
    }

    private bool IsSpiderMuffin(EnemiesData data)
    {
        EnemyController controller = data.enemyPrefab.GetComponent<EnemyController>();
        return controller != null && controller.enemyType == EnemyType.SpiderMuffin;
    }

    public void RegisterSpiderMuffinFinished()
    {
        spiderMuffinOnCooldown = true;
        nextSpiderMuffinSpawnHeight = player.position.y + spiderMuffinRespawnDistance;
    }
}
