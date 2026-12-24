using UnityEngine;

public class EnemySpawn : MonoBehaviour
{
    [SerializeField] private bool rebornOnSave;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject currentEnemy;
    [SerializeField] private EnemySpawnAnimation spawnAni;

    private bool isSpawning;

    public void Spawn()
    {
        if (currentEnemy != null || isSpawning) return;

        isSpawning = true;
        EnemySpawnAnimation ani = Instantiate(spawnAni, transform.position, transform.rotation, transform);
        ani.Init(this);
    }

    public void CreateEnemy()
    {
        currentEnemy = Instantiate(enemyPrefab, transform.position, transform.rotation, transform);
        isSpawning = false;
    }
}