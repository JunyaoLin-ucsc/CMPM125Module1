using UnityEngine;

public class KillZone : MonoBehaviour
{
    [Tooltip("玩家掉落后将要传送回的地点")]
    public Transform spawnPoint; // 你创建的 SpawnPoint 将被拖到这里

    // 当有物体进入这个触发器时
    private void OnTriggerEnter(Collider other)
    {
        // 检查这个物体是不是 "Player"
        // (确保你的玩家对象 Tag 被设置为了 "Player")
        if (other.CompareTag("Player"))
        {
            Debug.Log("玩家已坠落，正在传送回重生点...");

            // 必须使用 CharacterController 来传送，否则会和物理引擎冲突
            CharacterController controller = other.GetComponent<CharacterController>();
            
            if (controller != null)
            {
                // 1. 必须先禁用 CharacterController 才能传送
                controller.enabled = false;
                
                // 2. 传送到重生点 (位置和朝向)
                other.transform.position = spawnPoint.position;
                other.transform.rotation = spawnPoint.rotation;
                
                // 3. 重新启用 CharacterController
                controller.enabled = true;
            }
        }
    }
}