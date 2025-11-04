using UnityEngine;
using UnityEngine.UI; 

public class HealthBarManager : MonoBehaviour
{
    [Header("血条配置")]
    [Tooltip("将要缩放的红色背景 RectTransform 拖到这里")]
    public RectTransform healthBarRect; 
    
    // 【修复】: 必须是非静态 (non-static)
    public float maxHealth = 100f; 
    
    // 【修复】: 必须是非静态 (non-static)
    private float currentHealth;
    private float maxBarWidth; 
    private bool isPlayerDead = false;

    void Start()
    {
        currentHealth = maxHealth;

        if (healthBarRect != null)
        {
            maxBarWidth = healthBarRect.sizeDelta.x; 
            UpdateBar();
        }
        else
        {
            Debug.LogError("【血条】错误: healthBarRect (RBackground) 没有在Inspector中被引用!");
        }
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 || isPlayerDead) return;
        
        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0; 
        
        Debug.Log("【血条】扣血成功。当前血量: " + currentHealth); 

        UpdateBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void UpdateBar()
    {
        if (healthBarRect == null) return;
        
        float healthRatio = currentHealth / maxHealth;
        float newWidth = maxBarWidth * healthRatio;

        healthBarRect.sizeDelta = new Vector2(newWidth, healthBarRect.sizeDelta.y);
    }

    void Die()
    {
        isPlayerDead = true; 
        Debug.Log("HealthBarManager: 玩家死亡！血条归零。正在通知 GameManager...");
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.HandlePlayerDeath();
        }
    }
    
    // --- Buff 接收函数 ---

    public void IncreaseMaxHealth(int amount)
    {
        maxHealth += amount;
        currentHealth += amount; 
        UpdateBar();
        Debug.Log("玩家血量上限提升！新上限: " + maxHealth);
    }
    
    public void Heal(int amount)
    {
        if (isPlayerDead) return; 
        
        currentHealth += amount;
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        UpdateBar();
    }
}