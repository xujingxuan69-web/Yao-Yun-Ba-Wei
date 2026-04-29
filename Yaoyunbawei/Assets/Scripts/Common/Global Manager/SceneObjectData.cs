// SceneObjectData.cs
using UnityEngine;

/// <summary>
/// 存储场景物体状态的数据结构，用于存档系统
/// </summary>
[System.Serializable]
public class SceneObjectData
{
    // 物体唯一标识
    public string uniqueId;
    // 位置信息
    public float positionX;
    public float positionY;
    public float positionZ;
    // 旋转信息
    public float rotationX;
    public float rotationY;
    public float rotationZ;
    public float rotationW;
    // 激活状态
    public bool isActive;
    // 自定义状态（如UI文本、进度等）
    public string customState;

    /// <summary>
    /// 从Transform初始化场景物体数据
    /// </summary>
    public SceneObjectData(Transform transform, string uniqueId, bool isActive, string customState)
    {
        this.uniqueId = uniqueId;
        // 位置
        positionX = transform.position.x;
        positionY = transform.position.y;
        positionZ = transform.position.z;
        // 旋转（四元数）
        rotationX = transform.rotation.x;
        rotationY = transform.rotation.y;
        rotationZ = transform.rotation.z;
        rotationW = transform.rotation.w;
        // 激活状态
        this.isActive = isActive;
        // 自定义状态
        this.customState = customState;
    }
}