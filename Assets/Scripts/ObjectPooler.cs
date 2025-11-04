using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI; 

public class ObjectPooler : MonoBehaviour
{
    [System.Serializable] 
    public class Pool
    {
        public string tag; 
        public GameObject prefab; 
        public int size; 
    }

    public static ObjectPooler Instance;
    public List<Pool> pools;
    
    private Dictionary<string, Queue<GameObject>> poolDictionary;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return; 
        }

        poolDictionary = new Dictionary<string, Queue<GameObject>>();

        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectPool = new Queue<GameObject>();
            for (int i = 0; i < pool.size; i++)
            {
                GameObject obj = Instantiate(pool.prefab);
                obj.SetActive(false); 
                obj.transform.SetParent(transform); 
                objectPool.Enqueue(obj); 
            }
            if (!poolDictionary.ContainsKey(pool.tag))
            {
                poolDictionary.Add(pool.tag, objectPool);
            }
        }
    }

    void Start()
    {
        // (空的)
    }

    // --------------------------------------------------
    // 【核心修复】: 修改了 SpawnFromPool 函数
    // --------------------------------------------------
    public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning("Pool with tag " + tag + " doesn't exist.");
            return null;
        }
        
        if (poolDictionary[tag].Count == 0)
        {
            // 【新增】: 如果池子空了，就扩充池子，而不是返回 null
            // 找到正确的 prefab
            GameObject prefabToGrow = null;
            foreach (Pool pool in pools)
            {
                if (pool.tag == tag)
                {
                    prefabToGrow = pool.prefab;
                    break;
                }
            }
            
            if (prefabToGrow != null)
            {
                Debug.LogWarning($"Pool {tag} is running out, growing pool size.");
                GameObject obj = Instantiate(prefabToGrow);
                obj.SetActive(false); 
                obj.transform.SetParent(transform); 
                poolDictionary[tag].Enqueue(obj);
            }
            else
            {
                 Debug.LogError($"Pool {tag} is empty and no prefab found to grow it.");
                 return null;
            }
        }
        
        GameObject objectToSpawn = poolDictionary[tag].Dequeue();
        
        NavMeshAgent agent = objectToSpawn.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = true; 
            agent.Warp(position); // 1. 使用 Warp() 安全传送到 NavMesh 上的新位置
        }
        else
        {
            objectToSpawn.transform.position = position;
        }
        
        objectToSpawn.transform.rotation = rotation;
        
        // 【修改】: 我们不再在这里激活物体！
        // objectToSpawn.SetActive(true); // <-- 【已删除】
        
        return objectToSpawn; // 返回这个 *仍然禁用* 的物体
    }

    // (ReturnToPool 函数保持不变)
    public void ReturnToPool(string tag, GameObject objectToReturn)
    {
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning("Pool with tag " + tag + " doesn't exist.");
            return;
        }

        NavMeshAgent agent = objectToReturn.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
        }

        objectToReturn.SetActive(false);
        poolDictionary[tag].Enqueue(objectToReturn);
    }
}