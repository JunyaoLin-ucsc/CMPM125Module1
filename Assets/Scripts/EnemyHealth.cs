using UnityEngine;
using UnityEngine.UI;
using System.Collections; 

public class EnemyHealth : MonoBehaviour
{
    [Header("UI 链接")]
    public RectTransform healthFillRect; 

    [Header("血量设置")]
    // 【修改】: 这个值现在只是一个 *默认值*，它会被 GameManager 覆盖
    public float maxHealth = 100f; 
    
    private float currentHealth;
    private float maxBarWidth = -1f; 
    private EnemyAI enemyAI;

    void Start()
    {
        enemyAI = GetComponentInParent<EnemyAI>(); // 【修复】: 应该使用 GetComponentInParent
        
        StartCoroutine(InitializeWidth());
    }
    
    IEnumerator InitializeWidth()
    {
        if (healthFillRect == null)
        {
            Debug.LogError("【敌人血条】错误: 'Green_Fill' (healthFillRect) 没有在Inspector中被引用!", this);
            yield break; 
        }

        yield return null; 

        maxBarWidth = healthFillRect.sizeDelta.x;
        
        if (maxBarWidth <= 0)
        {
            Debug.LogError("【敌人血条】致命错误: maxBarWidth 仍然为 0! 检查 'Green' 对象的 Inspector 设置。", this);
        }
        else
        {
            Debug.Log("【敌人血条】初始化成功。 'Green_Fill' 的初始宽度 (maxBarWidth) 是: " + maxBarWidth, this);
        }
        
        UpdateHealthUI();
    }
    
    void OnEnable() 
    {
        // OnEnable 会在 Setup 之后运行, 所以 currentHealth = maxHealth 会使用新值
        currentHealth = maxHealth;
        UpdateHealthUI(); 
    }

    // --------------------------------------------------
    // 【新增】: 允许 GameManager 覆盖血量
    // --------------------------------------------------
    public void SetMaxHealth(float newMaxHealth)
    {
        maxHealth = newMaxHealth;
        // OnEnable() 会自动处理 currentHealth 的重置
    }

    public void TakeDamage(float damage)
    {
        if (IsDead()) return; 

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth); 

        UpdateHealthUI(); 

        if (IsDead())
        {
            Die(); 
        }
    }

    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    void UpdateHealthUI()
    {
        if (healthFillRect == null || maxBarWidth <= 0) return;
        
        float healthRatio = currentHealth / maxHealth;
        float newWidth = maxBarWidth * healthRatio;
        healthFillRect.sizeDelta = new Vector2(newWidth, healthFillRect.sizeDelta.y);
    }

    void Die()
    {
        if (enemyAI == null)
        {
            // 如果 enemyAI 仍然是 null, 再次尝试获取它
            enemyAI = GetComponentInParent<EnemyAI>();
        }
        
        if (enemyAI != null)
        {
            enemyAI.Die(); 
        }
        else
        {
            Debug.LogError("【敌人血条】: 找不到 EnemyAI (父对象) 来调用 Die()!");
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.HandleEnemyDeath();
        }
    }
}