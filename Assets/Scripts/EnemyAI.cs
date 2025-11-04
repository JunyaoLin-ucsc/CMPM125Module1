using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class EnemyAI : MonoBehaviour
{
    [Header("属性")]
    public float attackRange = 2f; 
    public float attackRate = 1f; 
    
    [Header("特效 (可选)")]
    public GameObject deathEffectPrefab;
    
    // --- 私有变量 ---
    private float nextAttackTime = 0f;
    private NavMeshAgent agent;
    private Transform player; 
    private Animator animator;
    private EnemyHealth enemyHealth; 
    private float dynamicSpeed;
    private int dynamicDamage;


    // (Setup 函数 - 不变)
    public void Setup(float speed, int damage, float health) 
    {
        dynamicSpeed = speed;
        dynamicDamage = damage;
        
        if (enemyHealth == null)
        {
            enemyHealth = GetComponentInChildren<EnemyHealth>();
        }
        if (enemyHealth != null)
        {
            enemyHealth.SetMaxHealth(health); 
        }
        else
        {
            Debug.LogError("【EnemyAI】: Setup 失败, 找不到 EnemyHealth 脚本!");
        }
    }

    // (Start 函数 - 不变)
    void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.playerTransform != null)
        {
            player = GameManager.Instance.playerTransform;
        }
        else
        {
            Debug.LogError("【EnemyAI】: 找不到 GameManager 或 playerTransform！无法获取玩家目标！");
        }
        
        if (enemyHealth == null) enemyHealth = GetComponentInChildren<EnemyHealth>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();
    }

    // (OnEnable 函数 - 不变)
    void OnEnable()
    {
        enemyHealth = GetComponentInChildren<EnemyHealth>(); 
        if (enemyHealth == null)
        {
             Debug.LogError("【EnemyAI】错误：未能找到 EnemyHealth 脚本！(请确保它在子对象中)", this);
        }
        
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        
        if (agent != null) 
        {
            agent.enabled = true;
            agent.isStopped = false; 
            agent.stoppingDistance = attackRange - 0.1f; 
            agent.speed = dynamicSpeed; 
            agent.updateRotation = true;
        }
        
        this.enabled = true;
        if (animator != null)
        {
            animator.ResetTrigger("Attack"); 
            animator.ResetTrigger("Hit"); 
            animator.SetBool("IsRunning", true); 
        }
        GetComponent<CapsuleCollider>().enabled = true; 
    }

    // (Update 函数 - 不变)
    void Update()
    {
        if (enemyHealth == null || enemyHealth.IsDead() || player == null || !agent.enabled) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer > attackRange)
        {
            if (agent.enabled)
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);
            }
            if (animator != null) animator.SetBool("IsRunning", true); 
        }
        else
        {
            if (agent.enabled) agent.isStopped = true;
            if (animator != null) animator.SetBool("IsRunning", false);
            FaceTarget(); 
            if (Time.time >= nextAttackTime)
            {
                if (animator != null) animator.SetTrigger("Attack"); 
                nextAttackTime = Time.time + 1f / attackRate;
                Invoke("DealDamageToPlayer", 0.5f); 
            }
        }
    }
    
    // (DealDamageToPlayer 函数 - 不变)
    void DealDamageToPlayer()
    {
        if (enemyHealth == null || enemyHealth.IsDead() || player == null) return;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= attackRange + 0.5f)
        {
            PlayerController playerScript = player.GetComponent<PlayerController>();
            if (playerScript != null)
            {
                playerScript.TakeDamage(dynamicDamage);
            }
        }
    }
    
    // (FaceTarget 函数 - 不变)
    void FaceTarget()
    {
        if (player == null) return; 
        Vector3 direction = (player.position - transform.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
    }
    
    // (TakeDamage 函数 - 不变)
    public void TakeDamage(int damage)
    {
        if (enemyHealth == null) 
        {
             Debug.LogError("【EnemyAI】: 无法转发伤害！ 'enemyHealth' 引用是 null！(是否忘记使用 GetComponentInChildren?)");
             return;
        }
        if (enemyHealth.IsDead()) return; 

        enemyHealth.TakeDamage(damage);

        if (!enemyHealth.IsDead())
        {
            if (animator != null) animator.SetTrigger("Hit"); 
            if (agent != null) agent.isStopped = true;
            Invoke("ResumeChase", 0.3f); 
        }
    }

    // (ResumeChase 函数 - 不变)
    void ResumeChase()
    {
        if (agent != null && !enemyHealth.IsDead())
        {
            agent.isStopped = false;
        }
    }

    // (Die 函数 - 不变)
    public void Die()
    {
        if (deathEffectPrefab != null)
        {
            Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
        }

        if (agent != null) agent.enabled = false;
        GetComponent<CapsuleCollider>().enabled = false; 
        
        ObjectPooler.Instance.ReturnToPool("Enemy", gameObject);
    }
    
    // --------------------------------------------------
    // 【核心修复】: 修改了 ApplyKnockback 函数
    // --------------------------------------------------
    public void ApplyKnockback(Vector3 direction)
    {
        if (agent != null && agent.enabled)
        {
            float knockbackDistance = 2f; 
            
            // 【修改】: 必须是 + 才能被 "推开"
            Vector3 knockbackPosition = transform.position + (direction.normalized * knockbackDistance); 
            
            // 安全地传送到新位置 (Warp 会自动寻找最近的 NavMesh 点)
            agent.Warp(knockbackPosition);
        }
    }
}