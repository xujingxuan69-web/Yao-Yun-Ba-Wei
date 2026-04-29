using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 剧情数据管理器：管理剧情列表和状态（单例模式）
/// </summary>
public class StoryDataManager : MonoBehaviour
{
    // 单例实例（关键：添加这行）
    public static StoryDataManager Instance;

    // 待触发的剧情列表
    public List<string> pendingStories = new List<string>();

    // 已完成的剧情ID（避免重复触发）
    public List<string> completedStories = new List<string>();

    // 初始化单例（关键：添加Awake方法）
    private void Awake()
    {
        // 确保全局唯一实例
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 可选：如果需要跨场景持久化
        }
        else
        {
            Destroy(gameObject); // 重复实例则销毁
        }
    }

    /// <summary>
    /// 向待触发列表添加剧情（去重）
    /// </summary>
    public void AddStory(string storyId)
    {
        if (string.IsNullOrEmpty(storyId)) return;

        // 已在列表中或已完成，则不重复添加
        if (!pendingStories.Contains(storyId) && !completedStories.Contains(storyId))
        {
            pendingStories.Add(storyId);
            Debug.Log($"剧情 [{storyId}] 已加入待触发列表，当前数量：{pendingStories.Count}");
        }
    }

    /// <summary>
    /// 检查是否有可触发的剧情
    /// </summary>
    public bool HasPendingStories()
    {
        return pendingStories.Count > 0;
    }

    /// <summary>
    /// 获取并移除下一个剧情
    /// </summary>
    public string GetNextStory()
    {
        if (pendingStories.Count == 0) return null;

        string nextStory = pendingStories[0];
        pendingStories.RemoveAt(0);
        return nextStory;
    }

    /// <summary>
    /// 标记剧情为已完成
    /// </summary>
    public void MarkAsCompleted(string storyId)
    {
        if (!completedStories.Contains(storyId))
        {
            completedStories.Add(storyId);
            Debug.Log($"剧情 [{storyId}] 已标记为完成");
        }
    }
}