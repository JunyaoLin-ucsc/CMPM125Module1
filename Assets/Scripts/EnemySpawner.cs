using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [Header("生成设置")]
    public string enemyTag = "Enemy";
    public int maxEnemiesInScene = 5;
    // 【删除】: public float respawnDelay = 2f; // 不再需要，由 GameManager 控制
    public float spawnRange = 15f; 

    private List<GameObject> activeEnemies; 
    
    private bool isSpawning = false; 
    private float currentEnemySpeed;
    private int currentEnemyDamage;
    private float currentEnemyHealth; 
    private float currentSpawnDelay; // 【新增】: 存储动态生成速度
    private Coroutine spawnCoroutine; 

    void Awake()
    {
        activeEnemies = new List<GameObject>();
    }

    void Start()
    {
        Debug.Log("EnemySpawner 准备就绪，等待 GameManager 命令...");
    }
    
    // --------------------------------------------------
    // 【核心修改】: 接收新的 'spawnDelay' 参数
    // --------------------------------------------------
    public void StartSpawningWave(float speed, int damage, float health, float spawnDelay) // 【修改】
    {
        isSpawning = true;
        currentEnemySpeed = speed;
        currentEnemyDamage = damage;
        currentEnemyHealth = health; 
        currentSpawnDelay = spawnDelay; // 【新增】
        
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
        spawnCoroutine = StartCoroutine(CheckAndRespawnRoutine());
        Debug.Log("EnemySpawner 已收到命令，开始生成...");
    }

    public void StopSpawning()
    {
        isSpawning = false;
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
        Debug.Log("EnemySpawner 已收到命令，停止生成。");
    }

    // --------------------------------------------------
    // 【核心修改】: 使用 'currentSpawnDelay'
    // --------------------------------------------------
    IEnumerator CheckAndRespawnRoutine()
    {
        while (isSpawning)
        {
            activeEnemies.RemoveAll(enemy => !enemy.activeInHierarchy);

            if (activeEnemies.Count < maxEnemiesInScene)
            {
                SpawnNewEnemy();
            }
            
            // 【修改】: 使用动态延迟
            yield return new WaitForSeconds(currentSpawnDelay); 
        }
    }

    void SpawnNewEnemy()
    {
        if (ObjectPooler.Instance == null) return;
        
        Vector3 randomPoint = transform.position + Random.insideUnitSphere * spawnRange;
        randomPoint.y = transform.position.y + 10f;
        RaycastHit hit;
        Vector3 finalSpawnPosition = transform.position;
        if (Physics.Raycast(randomPoint, Vector3.down, out hit, 20f)) 
        {
            finalSpawnPosition = hit.point;
        }

        GameObject newEnemy = ObjectPooler.Instance.SpawnFromPool(
            enemyTag, 
            finalSpawnPosition, 
            Quaternion.identity
        );
        
        if (newEnemy != null)
        {
            EnemyAI aiScript = newEnemy.GetComponent<EnemyAI>();
            if (aiScript != null)
            {
                aiScript.Setup(currentEnemySpeed, currentEnemyDamage, currentEnemyHealth);
            }
            
            newEnemy.SetActive(true); 
            activeEnemies.Add(newEnemy);
        }
    }
    
    // --------------------------------------------------
    // 【新增】: 清场函数
    // --------------------------------------------------
    public void ClearAllActiveEnemies()
    {
        // 创建一个列表副本进行迭代，防止在循环中修改列表
        List<GameObject> enemiesToClear = new List<GameObject>(activeEnemies);
        
        foreach (GameObject enemy in enemiesToClear)
        {
            if (enemy != null && enemy.activeInHierarchy)
            {
                // 让敌人死亡 (这会自动调用 Die() 和 ReturnToPool())
                EnemyHealth health = enemy.GetComponentInChildren<EnemyHealth>();
                if (health != null)
                {
                    // 使用一个很大的伤害值确保它死亡
                    health.TakeDamage(99999); 
                }
                else
                {
                    // 如果没有血条，就直接返回对象池
                    ObjectPooler.Instance.ReturnToPool(enemyTag, enemy);
                }
            }
        }
        
        // 清空主列表
        activeEnemies.Clear();
    }
}