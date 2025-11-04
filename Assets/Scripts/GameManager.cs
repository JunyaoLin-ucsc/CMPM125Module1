using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro; 
using UnityEngine.UI; 
using UnityEngine.SceneManagement; 

public class GameManager : MonoBehaviour
{
    // --- 静态单例 ---
    public static GameManager Instance;

    [Header("游戏状态")]
    [SerializeField] private int currentWaveIndex = 0; 
    [SerializeField] private int killsRemainingInWave; 
    private bool isGameActive = true; 
    private int[] killsPerWave = { 5, 7, 9, 11, 13, 15, 17, 19, 20, 25 };
    private int totalWaves = 10;

    // --------------------------------------------------
    // 【核心修改】: 调整了动态难度
    // --------------------------------------------------
    [Header("动态难度参数")]
    [Tooltip("Wave 1 时的基础速度")]
    public float baseEnemySpeed = 2.5f; 
    [Tooltip("Wave 1 时的基础伤害")]
    public int baseEnemyDamage = 5; 
    [Tooltip("Wave 1 时的基础血量")]
    public float baseEnemyHealth = 100f;
    
    [Space(10)] // 空一行
    [Header("动态 *生成* 难度")]
    [Tooltip("Wave 1 时的生成间隔 (例如 3.0 = 慢)")]
    public float baseSpawnDelay = 3.0f;
    [Tooltip("Wave 10 时的生成间隔 (例如 1.0 = 疯狂)")]
    public float finalSpawnDelay = 1.0f;
    // --------------------------------------------------
    

    [Header("系统引用 (【必须】在 Inspector 中手动拖入)")]
    public EnemySpawner enemySpawner; 
    public PlayerController playerController; 
    public HealthBarManager healthBarManager; 
    public Transform playerTransform; 

    [Header("Buff 主列表 (在Inspector中配置)")]
    public List<BuffDefinition> allPossibleBuffs;
    
    // (私有 Buff 变量 - 保持不变)
    private BuffDefinition[] currentShopBuffs = new BuffDefinition[3];
    private BuffDefinition selectedBuff; 
    private bool playerHasHealOnKill = false;
    private int healOnKillAmount = 5; 
    
    // (UI 引用 - 保持不变)
    [Header("游戏 UI 引用")]
    public TextMeshProUGUI waveText; 
    public TextMeshProUGUI enemiesRemainingText;
    public GameObject youDiedPanel; 
    public GameObject youWonPanel; 

    [Header("商店 UI 引用")]
    public GameObject shopPanel; 
    public Button continueButton; 
    [Header("Buff 卡片 1")]
    public TextMeshProUGUI buff1_Description;
    public Button buff1_SelectButton; 
    [Header("Buff 卡片 2")]
    public TextMeshProUGUI buff2_Description;
    public Button buff2_SelectButton; 
    [Header("Buff 卡片 3")]
    public TextMeshProUGUI buff3_Description;
    public Button buff3_SelectButton; 

    // (Awake 和 Start - 保持不变)
    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        if (playerController == null) { Debug.LogError("【GameManager】致命错误: 'Player Controller' 引用未在 Inspector 中设置！"); }
        if (playerTransform == null && playerController != null) { playerTransform = playerController.transform; }
        else if (playerTransform == null) { Debug.LogError("【GameManager】致命错误: 'Player Transform' 引用未在 Inspector 中设置！敌人将不知道追谁！"); }
        if (healthBarManager == null) { Debug.LogError("【GameManager】错误: 'Health Bar Manager' 引用未在 Inspector 中设置！"); }
    }
    void Start()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        if (youDiedPanel != null) youDiedPanel.SetActive(false);
        if (youWonPanel != null) youWonPanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log("GameManager 启动，准备开始第一波...");
        StartNewWave();
    }


    // --------------------------------------------------
    // 【核心修改】: StartNewWave() 现在计算 *生成速度*
    // --------------------------------------------------
    void StartNewWave()
    {
        if (currentWaveIndex >= totalWaves)
        {
            HandleGameWon(); 
            return;
        }

        isGameActive = true;
        killsRemainingInWave = killsPerWave[currentWaveIndex];
        
        // --- 敌人属性 (不变) ---
        float multiplier = Mathf.Pow(1.05f, currentWaveIndex);
        float currentSpeed = baseEnemySpeed * multiplier;
        int currentDamage = Mathf.RoundToInt(baseEnemyDamage * multiplier); 
        float currentMaxHealth = baseEnemyHealth * multiplier; 

        // --- 【新增】: 计算动态生成速度 ---
        // (totalWaves - 1) = 9. 波次索引 0-9
        // 这是一个线性插值 (Lerp)，从慢到快
        float wavePercentage = (float)currentWaveIndex / (totalWaves - 1);
        float currentSpawnDelay = Mathf.Lerp(baseSpawnDelay, finalSpawnDelay, wavePercentage);
        
        Debug.Log($"--- 开始波次 {currentWaveIndex + 1} --- (速度={currentSpeed}, 伤害={currentDamage}, 血量={currentMaxHealth})");
        Debug.Log($"--- 生成速度: {currentSpawnDelay} 秒/个 ---");
        
        // 【修改】: 将新的 *生成速度* 传递给 Spawner
        enemySpawner.StartSpawningWave(currentSpeed, currentDamage, currentMaxHealth, currentSpawnDelay);
        
        UpdateUI();
    }

    // (HandleEnemyDeath - 保持不变)
    public void HandleEnemyDeath()
    {
        if (!isGameActive) return;
        killsRemainingInWave--;
        UpdateUI(); 
        if (playerHasHealOnKill) { healthBarManager.Heal(healOnKillAmount); }
        if (killsRemainingInWave <= 0)
        {
            if (currentWaveIndex == totalWaves - 1)
            {
                HandleGameWon();
            }
            else
            {
                isGameActive = false; 
                EndWaveAndShowShop();
            }
        }
    }

    // --------------------------------------------------
    // 【核心修改】: EndWaveAndShowShop() 现在会 "清场"
    // --------------------------------------------------
    void EndWaveAndShowShop()
    {
        Debug.Log($"--- 波次 {currentWaveIndex + 1} 完成！ ---");
        
        // 1. 停止 *未来* 的生成
        enemySpawner.StopSpawning();
        
        // 2. 【新增】: 清除 *当前* 幸存的敌人
        Debug.Log("正在清除剩余敌人...");
        enemySpawner.ClearAllActiveEnemies(); // (我们下一步去创建这个函数)
        
        // 3. 准备商店
        GenerateRandomBuffs(); 
        UpdateShopUI();      
        ResetShop();         
        
        // 4. 显示商店并暂停
        shopPanel.SetActive(true);
        Time.timeScale = 0f; 
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // (CloseShopAndStartNextWave - 保持不变)
    public void CloseShopAndStartNextWave()
    {
        shopPanel.SetActive(false);
        Time.timeScale = 1f; 
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (selectedBuff != null) { ApplyBuff(selectedBuff); }
        currentWaveIndex++;
        StartNewWave();
    }
    
    // (GenerateRandomBuffs, UpdateShopUI, OnBuffSelected, ApplyBuff, ResetShop - 保持不变)
    #region (商店和Buff逻辑 - 无需修改)
    void GenerateRandomBuffs()
    {
        if (allPossibleBuffs == null || allPossibleBuffs.Count < 3)
        {
            Debug.LogError("【GameManager】致命错误: 'All Possible Buffs' 列表为空或少于3个！请在 Inspector 中添加 Buff！");
            return;
        }
        List<BuffDefinition> availableBuffs = new List<BuffDefinition>(allPossibleBuffs);
        
        if (availableBuffs.Count > 0) { currentShopBuffs[0] = availableBuffs[Random.Range(0, availableBuffs.Count)]; availableBuffs.Remove(currentShopBuffs[0]); } else { currentShopBuffs[0] = null; }
        if (availableBuffs.Count > 0) { currentShopBuffs[1] = availableBuffs[Random.Range(0, availableBuffs.Count)]; availableBuffs.Remove(currentShopBuffs[1]); } else { currentShopBuffs[1] = null; }
        if (availableBuffs.Count > 0) { currentShopBuffs[2] = availableBuffs[Random.Range(0, availableBuffs.Count)]; } else { currentShopBuffs[2] = null; }
    }
    
    void UpdateShopUI()
    {
        if (currentShopBuffs[0] != null) { buff1_Description.text = currentShopBuffs[0].buffDescription; buff1_SelectButton.gameObject.SetActive(true); } else { buff1_Description.text = "N/A"; buff1_SelectButton.gameObject.SetActive(false); }
        if (currentShopBuffs[1] != null) { buff2_Description.text = currentShopBuffs[1].buffDescription; buff2_SelectButton.gameObject.SetActive(true); } else { buff2_Description.text = "N/A"; buff2_SelectButton.gameObject.SetActive(false); }
        if (currentShopBuffs[2] != null) { buff3_Description.text = currentShopBuffs[2].buffDescription; buff3_SelectButton.gameObject.SetActive(true); } else { buff3_Description.text = "N/A"; buff3_SelectButton.gameObject.SetActive(false); }
    }

    public void OnBuffSelected(int shopSlot)
    {
        selectedBuff = currentShopBuffs[shopSlot - 1];
        buff1_SelectButton.interactable = false;
        buff2_SelectButton.interactable = false;
        buff3_SelectButton.interactable = false;
        if (shopSlot == 1) buff1_SelectButton.Select(); 
        if (shopSlot == 2) buff2_SelectButton.Select();
        if (shopSlot == 3) buff3_SelectButton.Select();
        if (continueButton != null) { continueButton.interactable = true; }
    }

    void ApplyBuff(BuffDefinition buffToApply)
    {
        if (playerController == null) { Debug.LogError("ApplyBuff 失败: PlayerController 引用为空!"); return; }
        if (healthBarManager == null) { Debug.LogError("ApplyBuff 失败: HealthBarManager 引用为空!"); return; }

        switch (buffToApply.buffID)
        {
            case 1: playerController.ApplyFireRateBuff(1.15f); break;
            case 2: playerController.ApplySpeedBuff(1.2f); break;
            case 3: playerController.ApplyJumpBuff(1.25f); break;
            case 4: healthBarManager.IncreaseMaxHealth(25); break;
            case 5: playerController.ApplyDamageBuff(10); break;
            case 6: playerHasHealOnKill = true; Debug.Log("Buff 已激活: 击杀回血"); break;
            case 7: playerController.ApplyKnockbackBuff(); break;
            case 8: playerController.ApplyAmmoBuff(1.20f); break;
            case 9: playerController.ApplyReloadBuff(0.8f); break;
            default: Debug.LogWarning("未知的 Buff ID: " + buffToApply.buffID); break;
        }
    }

    void ResetShop()
    {
        selectedBuff = null; 
        buff1_SelectButton.interactable = true;
        buff2_SelectButton.interactable = true;
        buff3_SelectButton.interactable = true;
        if (continueButton != null) { continueButton.interactable = true; }
    }
    #endregion
    
    // (HandlePlayerDeath, HandleGameWon, UpdateUI, RestartGame - 保持不变)
    #region (游戏结束和UI - 无需修改)
    public void HandlePlayerDeath()
    {
        if (!isGameActive) return; 
        isGameActive = false;
        if (youDiedPanel != null) youDiedPanel.SetActive(true);
        if (enemySpawner != null) enemySpawner.StopSpawning();
        Time.timeScale = 0f; 
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void HandleGameWon()
    {
        if (!isGameActive) return; 
        isGameActive = false;
        if (youWonPanel != null) youWonPanel.SetActive(true);
        if (enemySpawner != null) enemySpawner.StopSpawning();
        
        Time.timeScale = 0f; 
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void UpdateUI()
    {
        if (waveText != null) { waveText.text = $"Wave: {currentWaveIndex + 1} / {totalWaves}"; }
        if (enemiesRemainingText != null) { enemiesRemainingText.text = $"Enemy Remaining: {killsRemainingInWave}"; }
    }
    
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    #endregion
}