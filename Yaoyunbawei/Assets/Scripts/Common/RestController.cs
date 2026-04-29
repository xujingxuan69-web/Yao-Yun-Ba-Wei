using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;
using System;

public class RestController : MonoBehaviour
{
    private void Start()
    {
        GetComponent<Button>().onClick.AddListener(OnRestButtonClick);
    }

    private void OnRestButtonClick()
    {
        var data = GameDataManager.Instance.currentData;

        int restoredEnergy = data.maxEnergy - data.energy;
        data.energyRestCount += restoredEnergy;

        // 计算并添加每日收益
        int dailyMoney = 0;
        int dailySold = 0;
        int dailyTanbeiRevenue = 0; 
        foreach (int id in new List<int>(data.onChanpinList))
        {
            if (data.unlockChanpinList.TryGetValue(id, out int count) && count > 0)
            {
                int value = GetProductValueFromCSV(id);
                int revenue = count * value;
                dailyMoney += revenue;
                dailySold += count;

                if (id >= 5 && id <= 8)
                {
                    dailyTanbeiRevenue += revenue;
                }

                data.unlockChanpinList[id] = 0;
            }
            data.onChanpinList.Remove(id);
        }
        data.earningsFromTanbei += dailyTanbeiRevenue;

        data.soldProductCount += dailySold;
        data.money += dailyMoney;

        // 确保金钱不低于100
        if (data.money < 100) data.money = 100;

        // 恢复体力
        data.energy = data.maxEnergy;


        StoryTrigger.Instance?.AddOneDay();
        TaskManager.Instance.CheckAllTasks();

        if (!StoryDataManager.Instance.HasPendingStories())
        {
            Debug.Log("pendingStories为空");
        }
        // 检查是否有新剧情需要立即跳转
        if (StoryDataManager.Instance.HasPendingStories() &&
            SceneManager.GetActiveScene().name != "Story")
        {
            SceneManager.LoadScene("Story");
        }
    }

    private void CheckCompletedTasks()
    {
        // 创建临时列表副本，避免遍历原始集合时被修改
        var tasksCopy = new List<TaskData>(TaskManager.Instance.allTasks);
        bool hasCompletedTask = false;

        foreach (var task in tasksCopy)
        {
            if (!task.isCompleted && task.checkCondition.Invoke())
            {
                hasCompletedTask = true;
                // 标记任务为已完成（如果需要）
                task.isCompleted = true;
            }
        }

        // 只显示一次商店面板，避免多次调用导致异常
        if (hasCompletedTask)
        {
            FindObjectOfType<StoreController>()?.ShowStorePanel();
        }
    }

    /// <summary>
    /// 从ChanPin.csv读取产品价值（严格读取CSV）
    /// </summary>
    private int GetProductValueFromCSV(int productId)
    {
        TextAsset csvFile = Resources.Load<TextAsset>("Common/Csv/ChanPin/ChanPin");
        if (csvFile == null)
        {
            Debug.LogError("未找到ChanPin.csv文件");
            return 0;
        }

        string[] lines = csvFile.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        // 跳过标题行（第0行）
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = SplitCsvLine(lines[i]); // 处理含逗号的字段
            if (parts.Length < 8) continue;

            if (int.TryParse(parts[0], out int id) && id == productId)
            {
                // 第8列是Value（产品价值）
                int.TryParse(parts[7], out int value);
                return value;
            }
        }

        Debug.LogWarning($"产品ID {productId} 在ChanPin.csv中未找到");
        return 0;
    }

    /// <summary>
    /// 解析CSV行（支持引号包裹的逗号）
    /// </summary>
    private string[] SplitCsvLine(string line)
    {
        List<string> parts = new List<string>();
        bool inQuotes = false;
        string currentPart = "";

        foreach (char c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                parts.Add(currentPart);
                currentPart = "";
            }
            else
            {
                currentPart += c;
            }
        }

        parts.Add(currentPart);
        return parts.ToArray();
    }
}