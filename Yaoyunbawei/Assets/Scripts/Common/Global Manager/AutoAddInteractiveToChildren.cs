using UnityEngine;

public class AutoAddInteractiveToChildren : MonoBehaviour
{
    [Tooltip("是否给自身也添加InteractiveObject")]
    public bool includeSelf = true;

    [Tooltip("是否跳过已挂载InteractiveObject的物体")]
    public bool skipExisting = true;

    [Tooltip("子物体是否保存位置（默认不保存UI位置）")]
    public bool childSavePosition = false;

    [Tooltip("子物体是否保存旋转（默认不保存UI旋转）")]
    public bool childSaveRotation = false;

    [Tooltip("子物体是否保存激活状态（UI常用）")]
    public bool childSaveActiveState = true;

    private void Awake()
    {
        // 处理自身
        if (includeSelf)
        {
            AddInteractiveComponent(transform);
        }

        // 处理所有子物体（包括嵌套子物体）
        foreach (Transform child in transform.GetComponentsInChildren<Transform>(true))
        {
            // 跳过自身（如果不包含自身的话）
            if (!includeSelf && child == transform)
                continue;

            AddInteractiveComponent(child);
        }
    }

    private void AddInteractiveComponent(Transform target)
    {
        // 如果已存在且需要跳过，则直接返回
        if (skipExisting && target.GetComponent<InteractiveObject>() != null)
            return;

        // 添加组件
        InteractiveObject interactive = target.gameObject.AddComponent<InteractiveObject>();

        // 配置子物体的保存选项（自身使用默认配置，可在Inspector手动修改）
        if (target != transform) // 只修改子物体的配置
        {
            interactive.savePosition = childSavePosition;
            interactive.saveRotation = childSaveRotation;
            interactive.saveActiveState = childSaveActiveState;
        }
    }
}