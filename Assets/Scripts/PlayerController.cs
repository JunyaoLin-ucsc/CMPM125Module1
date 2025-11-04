using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // --- 核心组件引用 ---
    [Header("UI引用")]
    public TextMeshProUGUI AmmoText; 
    
    [Header("枪械/特效引用")]
    public ParticleSystem MuzzleFlash;
    public LineRenderer BulletTracer; 
    
    [Header("控制参数")]
    public float MouseSensitivity = 1.5f; 
    public float MoveSpeed = 5f;
    [Tooltip("玩家的跳跃高度（米）")]
    public float JumpHeight = 1.2f; 

    [Header("弹药")]
    public int MaxAmmo = 30; // 这个变量将被 ApplyAmmoBuff 修改
    public float FireRate = 10f;
    public float ReloadTime = 2.3f; // 这个变量将被 ApplyReloadBuff 修改
    
    // --- 私有状态变量 ---
    private CharacterController controller;
    private int currentAmmo;
    private float nextTimeToFire = 0f;
    private bool isReloading = false;
    private float verticalRotation = 0f;
    private float horizontalRotation = 0f;
    private Vector3 playerVelocity;
    private float gravityValue = -9.81f;
    
    private int akDamage = 20; 
    private bool hasKnockback = false;


    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        currentAmmo = MaxAmmo;
        UpdateAmmoUI();
        
        Vector3 initialRotation = transform.localEulerAngles;
        horizontalRotation = initialRotation.y;
        verticalRotation = initialRotation.x;
        if (verticalRotation > 180f)
        {
            verticalRotation -= 360f;
        }
        
        if (BulletTracer != null) BulletTracer.enabled = false;
    }

    void Update()
    {
        HandleMovementAndLook(); 

        if (isReloading)
        {
            return;
        }
        
        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < MaxAmmo)
        {
            StartCoroutine(Reload());
            return; 
        }

        if (Input.GetButton("Fire1") && Time.time >= nextTimeToFire && currentAmmo > 0)
        {
            nextTimeToFire = Time.time + 1f / FireRate; 
            Shoot();
        }
    }

    public void TakeDamage(int damage)
    {
        Debug.Log("【玩家】收到伤害信号: " + damage + " 点."); 
        
        HealthBarManager healthManager = FindObjectOfType<HealthBarManager>();
        
        if (healthManager != null)
        {
            healthManager.TakeDamage(damage);
        }
        else
        {
            Debug.LogError("【玩家】错误：场景中未找到 HealthBarManager 脚本！");
        }
    }

    void HandleMovementAndLook()
    {
        bool isGrounded = controller.isGrounded;
        if (isGrounded && playerVelocity.y < 0)
        {
            playerVelocity.y = -2f; 
        }

        float mouseX = Input.GetAxis("Mouse X") * MouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * MouseSensitivity;
        horizontalRotation += mouseX;
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -90f, 90f);
        
        transform.localRotation = Quaternion.Euler(verticalRotation, horizontalRotation, 0f);
        
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 moveDirection = transform.right * x + transform.forward * z;
        controller.Move(moveDirection * MoveSpeed * Time.deltaTime);

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            playerVelocity.y = Mathf.Sqrt(JumpHeight * -2f * gravityValue);
        }
        
        playerVelocity.y += gravityValue * Time.deltaTime;
        controller.Move(playerVelocity * Time.deltaTime);
    }

    void Shoot()
    {
        if (MuzzleFlash != null) MuzzleFlash.Play();
        currentAmmo--;
        UpdateAmmoUI();
        
        RaycastHit hit;
        Vector3 targetPoint;

        if (Physics.Raycast(transform.position, transform.forward, out hit, 100f))
        {
            targetPoint = hit.point;
            
            EnemyAI enemy = hit.transform.GetComponent<EnemyAI>();
            if (enemy == null) { enemy = hit.transform.GetComponentInParent<EnemyAI>(); }
            if (enemy != null)
            {
                Debug.Log("【AK】击中敌人并发出 " + akDamage + " 点伤害信号。"); 
                enemy.TakeDamage(akDamage); 

                if (hasKnockback)
                {
                    enemy.ApplyKnockback(transform.forward); 
                }
            }
        }
        else
        {
            targetPoint = transform.position + transform.forward * 100f;
        }
        
        if (BulletTracer != null) StartCoroutine(DrawTracer(targetPoint));
        if (currentAmmo <= 0)
        {
            StartCoroutine(Reload());
        }
    }

    IEnumerator DrawTracer(Vector3 targetPoint)
    {
        BulletTracer.enabled = true;
        BulletTracer.SetPosition(0, MuzzleFlash.transform.position); 
        BulletTracer.SetPosition(1, targetPoint);
        yield return new WaitForSeconds(0.03f); 
        BulletTracer.enabled = false;
    }
    
    IEnumerator Reload()
    {
        isReloading = true;
        if (AmmoText != null) AmmoText.text = "Reloading...";
        
        // 【重要】: 它会在这里读取修改后的 ReloadTime
        yield return new WaitForSeconds(ReloadTime); 
        
        // 【重要】: 它会在这里读取修改后的 MaxAmmo
        currentAmmo = MaxAmmo; 
        UpdateAmmoUI();
        isReloading = false;
    }

    void UpdateAmmoUI()
    {
        if (AmmoText != null) 
        {
            AmmoText.text = currentAmmo + " / " + MaxAmmo;
        }
    }
    
    // --- Buff 接收函数 (已有) ---

    public void ApplySpeedBuff(float multiplier)
    {
        MoveSpeed *= multiplier;
        Debug.Log("玩家速度 Buff 已应用！新速度: " + MoveSpeed);
    }

    public void ApplyJumpBuff(float multiplier)
    {
        JumpHeight *= multiplier;
        Debug.Log("玩家跳跃 Buff 已应用！新高度: " + JumpHeight);
    }
    
    public void ApplyFireRateBuff(float multiplier)
    {
        FireRate *= multiplier;
        Debug.Log("玩家射速 Buff 已应用！新射速: " + FireRate);
    }
    
    public void ApplyDamageBuff(int damageIncrease)
    {
        akDamage += damageIncrease;
        Debug.Log("玩家伤害 Buff 已应用！新伤害: " + akDamage);
    }
    
    public void ApplyKnockbackBuff()
    {
        hasKnockback = true;
        Debug.Log("玩家击退 Buff 已应用！");
    }
    
    // --------------------------------------------------
    // 【新增】: 2 个新的 Buff 接收函数
    // --------------------------------------------------

    /**
     * 提升弹夹上限 (5% 复合)
     */
    public void ApplyAmmoBuff(float multiplier)
    {
        int oldMax = MaxAmmo;
        
        // 5% 叠加 (e.g., 30 * 1.05 = 31.5)
        float newMaxFloat = MaxAmmo * multiplier;
        
        // 四舍五入到最近的整数 (31.5 -> 32)
        MaxAmmo = Mathf.RoundToInt(newMaxFloat); 
        
        // 计算增加了多少 (e.g., 32 - 30 = 2)
        int difference = MaxAmmo - oldMax;
        
        // 把增加的子弹也加入到当前弹夹中
        currentAmmo += difference; 
        
        UpdateAmmoUI(); // 更新 UI (例如: 21/30 -> 23/32)
        Debug.Log("玩家弹夹 Buff 已应用！新弹夹上限: " + MaxAmmo);
    }
    
    /**
     * 减少换弹时间 (10% 复合)
     */
    public void ApplyReloadBuff(float multiplier)
    {
        // 10% 减少 (e.g., 2.3 * 0.9 = 2.07)
        ReloadTime *= multiplier; 
        Debug.Log("玩家换弹 Buff 已应用！新换弹时间: " + ReloadTime);
    }
}