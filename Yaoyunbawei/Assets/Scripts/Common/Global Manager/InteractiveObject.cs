using UnityEngine;
using UnityEngine.SceneManagement; // 确保包含场景相关命名空间

public class InteractiveObject : MonoBehaviour
{
    [Tooltip("物体唯一标识，确保不重复")]
    public string uniqueId;
    [Tooltip("是否在保存时记录位置")]
    public bool savePosition = true;
    [Tooltip("是否在保存时记录旋转")]
    public bool saveRotation = true;
    [Tooltip("是否在保存时记录激活状态")]
    public bool saveActiveState = true;
    public string customState { get; private set; }

    private void Awake()
    {
        if (string.IsNullOrEmpty(uniqueId))
        {
            // 生成唯一ID：场景名_实例ID
            uniqueId = $"{SceneManager.GetActiveScene().name}_{gameObject.GetInstanceID()}";
        }
        // 注册到SaveManager
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterInteractiveObject(this);
        }
    }

    private void OnDestroy()
    {
        // 从SaveManager移除
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.UnregisterInteractiveObject(this);
        }
    }

    /// <summary>
    /// 获取当前物体的状态数据
    /// </summary>
    /// <returns>场景物体数据</returns>
    public SceneObjectData GetSceneObjectData()
    {
        return new SceneObjectData(
            transform,
            uniqueId,
            gameObject.activeSelf,
            customState
        );
    }

    /// <summary>
    /// 应用场景物体数据（从存档加载状态）
    /// </summary>
    /// <param name="data">场景物体数据</param>
    public void ApplySceneObjectData(SceneObjectData data)
    {
        if (data == null) return;

        // 恢复位置
        if (savePosition)
        {
            transform.position = new Vector3(data.positionX, data.positionY, data.positionZ);
        }
        // 恢复旋转
        if (saveRotation)
        {
            transform.rotation = new Quaternion(data.rotationX, data.rotationY, data.rotationZ, data.rotationW);
        }
        // 恢复激活状态
        if (saveActiveState)
        {
            gameObject.SetActive(data.isActive);
        }
        // 恢复自定义状态
        customState = data.customState;
        OnStateRestored?.Invoke(data.customState);
    }

    public event System.Action<string> OnStateRestored;

    public void SetCustomState(string state)
    {
        customState = state;
    }
}