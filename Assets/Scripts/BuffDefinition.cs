using UnityEngine;

// [System.Serializable] 允许我们在 GameManager 的 Inspector 中看到这个类
// (这个脚本不需要挂在任何物体上，它只是一个数据容器)
[System.Serializable]
public class BuffDefinition
{
    [Tooltip("在 Inspector 中给自己看的唯一ID (1=射速, 2=移速, 3=跳跃, 4=血量, 5=伤害, 6=回血, 7=击退)")]
    public int buffID; 
    public string buffName;
    [TextArea(2, 4)] // 让描述框可以写多行
    public string buffDescription;
}