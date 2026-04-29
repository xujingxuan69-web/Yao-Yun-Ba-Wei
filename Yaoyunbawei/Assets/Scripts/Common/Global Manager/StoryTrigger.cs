using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

/// <summary>
/// 剧情触发管理器，负责时间更新和剧情触发逻辑
/// </summary>
public class StoryTrigger : MonoBehaviour
{
    public static StoryTrigger Instance;

    // 引用剧情数据管理器
    public StoryDataManager storyDataManager;

    private int lastCompletedTaskCount = -1;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        
        // 自动获取剧情数据管理器（如果未在Inspector赋值）
        if (storyDataManager == null)
        {
            storyDataManager = GetComponent<StoryDataManager>();
        }
    }


    /// <summary>时间变更时检查剧情触发条件</summary>
    public void CheckStoryTriggers(int oldMonth, int oldDay, int newMonth, int newDay)
    {
        CheckTaskCompletedCountTrigger();

        if (storyDataManager.HasPendingStories() &&
            SceneManager.GetActiveScene().name != "Story")
        {
            SceneManager.LoadScene("Story");
        }
    }



    /// <summary>检查任务完成数量触发剧情</summary>
    public void CheckTaskCompletedCountTrigger()
    {
        if (TaskManager.Instance == null) return;

        // 计算当前完成的任务数量
        int completedCount = TaskManager.Instance.GetAllTasks()
    .Count(task => task.state == TaskState.Completed || task.state == TaskState.Claimed);

        // 如果任务完成数没有变化则不处理
        if(completedCount == 0)
        {
            string targetStoryId = "0";
            TryAddStory("0");
            // 确保剧情0未被标记为已完成
            if (GameDataManager.Instance != null && GameDataManager.Instance.currentData != null
                && !GameDataManager.Instance.currentData.storyDoneList.Contains(targetStoryId))
            {
                TryAddStory("0");
                if (SceneManager.GetActiveScene().name != "Story")
                {
                    Debug.Log("直接触发剧情0");
                    SceneManager.LoadScene("Story");
                }
            }
        }
        else if (completedCount == lastCompletedTaskCount) return;

        lastCompletedTaskCount = completedCount;

        // 根据任务完成数添加对应剧情
        if(completedCount >= 15)
        {
            TryAddStory("1");
            TryAddStory("2");
            TryAddStory("3");
            TryAddStory("4");
            TryAddStory("5");
        }
        else if(completedCount >= 12)
        {
            TryAddStory("1");
            TryAddStory("2");
            TryAddStory("3");
            TryAddStory("4");
        }
        else if(completedCount >= 9)
        {
            TryAddStory("1");
            TryAddStory("2");
            TryAddStory("3");
        }
        else if (completedCount >= 6)
        {
            TryAddStory("1");
            TryAddStory("2");
        }
        else if (completedCount >= 3)
        {
            TryAddStory("1");
        }
    }

    /// <summary>尝试添加剧情，已完成的剧情不再添加</summary>
    private void TryAddStory(string storyId)
    {
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
            return;

        // 检查剧情是否已完成
        if (!GameDataManager.Instance.currentData.storyDoneList.Contains(storyId))
        {
            // 即使再检查 storyCurList，直接尝试添加到 pendingStories（内部会自动去重）
            storyDataManager.AddStory(storyId);

            // 仅当 storyCurList 中没有时才添加（保持原有数据一致性）
            if (!GameDataManager.Instance.currentData.storyCurList.Contains(storyId))
            {
                GameDataManager.Instance.currentData.storyCurList.Add(storyId);
                Debug.Log($"剧情添加剧情到当前列表: {storyId}");
            }
            else
            {
                Debug.Log($"剧情 {storyId} 已在 storyCurList 中，同步到 pendingStories");
            }
        }
    }

    /// <summary>增加一天并检查剧情</summary>
    public void AddOneDay()
    {
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            Debug.LogWarning("GameDataManager未初始化，无法增加天数");
            return;
        }

        var data = GameDataManager.Instance.currentData;
        int oldMonth = data.playMonth;
        int oldDay = data.playDay;

        // 经营天数+1，上限999，超过后重置为1
        data.playDay++;
        if (data.playDay > 999)
        {
            data.playDay = 1;
        }
    }

    
}
