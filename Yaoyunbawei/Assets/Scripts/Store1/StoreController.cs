using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;


public class StoreController : MonoBehaviour
{
    [Header("任务系统相关")]
    [SerializeField] private GameObject taskItemPrefab;
    [SerializeField] private Transform taskContent;

    [SerializeField] private Scrollbar verticalScrollbar;

    private List<TaskItem> taskItems = new List<TaskItem>();

    private void UpdateTaskItem(int taskId)
    {
        var allTasks = TaskManager.Instance.GetAllTasks();
        var taskData = allTasks.Find(t => t.taskId == taskId);
        if (taskData == null) return;

        // 直接通过列表查找任务项
        var taskItem = taskItems.Find(item => item.currentTaskId == taskId);
        if (taskItem != null)
        {
            taskItem.Init(taskData, OnClaimReward); // 仅更新当前项UI，不重建
        }
        else
        {
            // 只重新实例化当前任务项，不销毁其他项
            int index = allTasks.FindIndex(t => t.taskId == taskId);
            if (index >= 0)
            {
                // 销毁可能存在的旧实例（如果有）
                foreach (var item in taskItems)
                {
                    if (item.currentTaskId == taskId)
                    {
                        Destroy(item.gameObject);
                        taskItems.Remove(item);
                        break;
                    }
                }
                // 实例化新的任务项并插入到正确位置
                GameObject itemObj = Instantiate(taskItemPrefab, taskContent);
                TaskItem newTaskItem = itemObj.GetComponent<TaskItem>();
                newTaskItem.Init(taskData, OnClaimReward);
                taskItems.Insert(index, newTaskItem);
            }
        }
    }



    private void RefreshTaskList(bool needSort = false)
    {
        // 清除现有任务
        foreach (var item in taskItems)
        {
            Destroy(item.gameObject);
        }
        taskItems.Clear();

        // 获取所有任务数据
        var allTasks = TaskManager.Instance.GetAllTasks();

        // 仅在需要时排序
        if (needSort)
        {
            allTasks.Sort((a, b) => {
                if (a.state == b.state) return 0;
                if (a.state == TaskState.Completed) return -1;
                if (b.state == TaskState.Completed) return 1;
                if (a.state == TaskState.Uncompleted) return -1;
                if (b.state == TaskState.Uncompleted) return 1;
                return 0;
            });
        }

        foreach (var taskData in allTasks)
        {
            GameObject itemObj = Instantiate(taskItemPrefab, taskContent);
            TaskItem taskItem = itemObj.GetComponent<TaskItem>();
            taskItem.Init(taskData, OnClaimReward);
            taskItems.Add(taskItem);
        }
    }

    // 领取奖励回调
    private void OnClaimReward(int taskId)
    {
        TaskManager.Instance.ClaimReward(taskId);
        UpdateTaskItem(taskId); // 只刷新当前领取的任务项
    }


    [Header("商店基础组件")]
    [SerializeField] private Button storeButton;
    [SerializeField] private GameObject storePanel;
    [SerializeField] private Button closeButton;

    private void Start()
    {
        storePanel.SetActive(false);
        storeButton.onClick.AddListener(ShowStorePanel);
        closeButton.onClick.AddListener(HideStorePanel);

        EventManager.Instance.AddListener("OnTaskUpdated", OnTaskUpdated);
    }

    private void OnDestroy()
    {
        EventManager.Instance.RemoveListener("OnTaskUpdated", OnTaskUpdated);
    }


    private void OnTaskUpdated()
    {
        // 只刷新状态变化的任务项，而非全量刷新
        var allTasks = TaskManager.Instance.GetAllTasks();
        foreach (var task in allTasks)
        {
            UpdateTaskItem(task.taskId);
        }
    }

    public void ShowStorePanel()
    {
        TaskManager.Instance.CheckAllTasks();
        RefreshTaskList(true);

        if (verticalScrollbar != null)
        {
            StartCoroutine(ResetScrollbarAfterFrame());
        }


        storePanel.SetActive(true);
    }

    private IEnumerator ResetScrollbarAfterFrame()
    {
        yield return null; 
        verticalScrollbar.value = 1;
    }

    public void HideStorePanel()
    {
        storePanel.SetActive(false);
        RefreshTaskList(true); 
    }
}