using UnityEngine;

public class EnemySpawnAnimation : MonoBehaviour
{
    private EnemySpawn owner;

    public void Init(EnemySpawn spawner)
    {
        owner = spawner;
    }

    public void OnSpawnFrame()
    {
        owner.CreateEnemy();
    }

    public void OnAnimationEnd()
    {
        Destroy(gameObject);
    }
}