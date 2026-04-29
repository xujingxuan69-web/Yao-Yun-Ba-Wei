using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class IntIntPair
{
    public int key;
    public int value;
}

[System.Serializable]
public class IntIntKvp
{
    public int key;
    public int value;

    public IntIntKvp(int k, int v)
    {
        key = k;
        value = v;
    }
}

public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance;
    public GameData currentData;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            currentData = new GameData();

        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (currentData != null)
        {
            // 每帧累加时间（Time.deltaTime为上一帧耗时）
            currentData.playTime += Time.deltaTime;
        }
    }

    private void InitNewGame()
    {
        // 重置任务相关数据
        currentData.unlockProcessList.Clear();
        currentData.unlockQiMinList.Clear();
        currentData.unlockChanpinList.Clear();

        // 重置资源数据（根据需要）
        currentData.unlockResourceList.Clear();
        currentData.unlockYaocaiList.Clear();

        // 重新初始化任务
        TaskManager.Instance.InitTasks();
    }

    public void SetMaxEnergy(int newMaxEnergy)
    {
        if (currentData != null)
        {
            currentData.maxEnergy += newMaxEnergy;
            // 确保当前体力不超过新的最大体力（可选）
            if (currentData.energy > currentData.maxEnergy)
            {
                currentData.energy = currentData.maxEnergy;
            }
        }
    }

    public void ReplaceCurrentData(GameData newData)
    {
        currentData = newData;
        // 触发数据更新事件，通知所有依赖模块
        EventManager.Instance.TriggerEvent("OnGameDataUpdated");
    }


    public void InitializeData()
    {
        if (currentData == null)
        {
            currentData = new GameData();
        }
        // 若最大体力未设置（如首次游戏），赋予初始值（例如100）
        if (currentData.maxEnergy <= 0)
        {
            currentData.maxEnergy = 80; // 初始最大体力
        }
        // 当前体力设为最大体力
        currentData.energy = currentData.maxEnergy;

        TaskManager.Instance.InitTasks();


        currentData.storyCurList.Add("0");
        Debug.Log("初始化添加剧情0到当前剧情列表");

        StoryTrigger.Instance.CheckTaskCompletedCountTrigger();

    }

    public void AddMoney(int amount)
    {
        currentData.money = Mathf.Clamp(currentData.money + amount, 0, 99999999);

        if (currentData.money > currentData.maxMoney)
        {
            currentData.maxMoney = currentData.money;
        }
        TaskManager.Instance.CheckAllTasks();

    }

    public void ConsumeEnergy(int cost)
    {
        currentData.energy = Mathf.Max(currentData.energy - cost, 0);
        // 新增：检测能量是否归0
        if (currentData.energy == 0)
        {
            currentData.hasReachedZeroEnergy = true;   
        }
        TaskManager.Instance.CheckAllTasks(); // 触发任务检查

    }

    public void AddUnlockResource(int id, int count)
    {
        if (currentData.unlockResourceList.ContainsKey(id))
            currentData.unlockResourceList[id] += count;
        else
            currentData.unlockResourceList[id] = count;
    }

    /// <summary>
    /// 用存档数据覆盖当前游戏数据的所有字段
    /// </summary>
    public void OverwriteData(GameData loadedData)
    {
        if (loadedData == null) return;

        // 覆盖基础数值
        currentData.playTime = loadedData.playTime;
        currentData.playMonth = loadedData.playMonth;
        currentData.playDay = loadedData.playDay;
        currentData.money = loadedData.money;
        currentData.energy = loadedData.energy;
        currentData.lastActiveScene = loadedData.lastActiveScene;

        // 覆盖列表和字典（先清空再添加，避免引用问题）
        currentData.storyCurList.Clear();
        currentData.storyCurList.AddRange(loadedData.storyCurList);

        currentData.storyDoneList.Clear();
        currentData.storyDoneList.AddRange(loadedData.storyDoneList);

        currentData.unlockResourceList.Clear();
        foreach (var kvp in loadedData.unlockResourceList)
            currentData.unlockResourceList[kvp.Key] = kvp.Value;

        currentData.unlockProcessList.Clear();
        currentData.unlockProcessList.AddRange(loadedData.unlockProcessList);

        currentData.unlockYaocaiList.Clear();
        foreach (var kvp in loadedData.unlockYaocaiList)
            currentData.unlockYaocaiList[kvp.Key] = kvp.Value;

        currentData.unlockQiMinList.Clear();
        currentData.unlockQiMinList.AddRange(loadedData.unlockQiMinList);

        currentData.unlockChanpinList.Clear();
        foreach (var kvp in loadedData.unlockChanpinList)
            currentData.unlockChanpinList[kvp.Key] = kvp.Value;

        currentData.onChanpinList.Clear();
        currentData.onChanpinList.AddRange(loadedData.onChanpinList);


        // 新增：恢复任务状态
        TaskManager.Instance.LoadTasksFromGameData(loadedData);

        // 触发任务更新事件
        EventManager.Instance.TriggerEvent("OnTaskUpdated");
    }

}