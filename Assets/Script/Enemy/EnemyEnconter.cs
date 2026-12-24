using UnityEngine;
using UnityEngine.Events;

public class EnemyEnconter : MonoBehaviour
{
    [SerializeField] private EnemySpawn[] enemySpawns;
    [SerializeField] private UnityEvent afterEnconter;
    [SerializeField] private UnityEvent refreshWhenDeath;

    private float delayTime = 5f;
    private float timer = 0f;
    private bool isRefresh = false;

    void OnEnable()
    {
        GameEvent.OnPlayerDeath += Refresh;
    }
    void OnDisable()
    {
        GameEvent.OnPlayerDeath -= Refresh;
    }

    void Update()
    {
        if(isRefresh) return;

        if(timer <= delayTime){
            timer += Time.deltaTime;
            return;
        }

        bool flag = true;
        foreach(EnemySpawn enemySpawn in enemySpawns)
        {
            if(enemySpawn.currentEnemy != null) flag = false;
        }

        if (flag)
        {
            afterEnconter?.Invoke();
            this.enabled = false;
            timer = 0f;
        }
    }

    public void Refresh()
    {
        if(!isRefresh)Debug.Log("refresh");
        isRefresh = true;

        foreach(EnemySpawn enemySpawn in enemySpawns)
        {
            enemySpawn.DestoryEnemy();
        }

        refreshWhenDeath?.Invoke();
    }
}
