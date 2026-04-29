using System;
using System.Collections.Generic;
using UnityEngine;

// 任务状态枚举
public enum TaskState
{
    Uncompleted, // 未完成
    Completed,   // 已完成（可领取奖励）
    Claimed      // 已领取奖励
}

// 任务数据类
[Serializable]
public class TaskData
{
    public int taskId;
    public string description; // 任务描述
    public string rewardDesc;  // 奖励描述
    public TaskState state;
    public Action onComplete;  // 完成任务的回调（发放奖励）
    public Func<bool> checkCondition; // 检查任务条件的函数
    public bool isCompleted; // 新增：标记任务是否已完成
    public bool isRewarded;  // 新增：标记奖励是否已领取
}

// 任务管理器（挂载在Global Manager上）
public class TaskManager : MonoBehaviour
{
    public static TaskManager Instance;

    public List<TaskData> allTasks = new List<TaskData>();
    private GameDataManager gameData => GameDataManager.Instance;

    public List<TaskData> GetAllTasks() => allTasks;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        InitTasks();
        LoadTaskProgress();
    }



    // 初始化所有任务
    public void InitTasks()
    {
        allTasks.Clear();

        // 任务1：进购10朵杭白菊，奖励解锁ID为0的处理方法
        allTasks.Add(new TaskData
        {
            taskId = 1,
            description = "点击\"进购\"，进购10朵杭白菊",
            rewardDesc = "获得杭白菊的\"阴干\"处理方法",
            checkCondition = () =>
            {
                var resourceData = gameData.currentData.unlockResourceList;
                return resourceData.ContainsKey(0) && resourceData[0] >= 10;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockProcessList.Add(0);
            }
        });

        // 任务2：通过序章剧情，获得初始器皿——ID为0的"三才碗"
        allTasks.Add(new TaskData
        {
            taskId = 2,
            description = "通过\"序章\"",
            rewardDesc = "获得器皿\"三才碗\"",
            checkCondition = () =>
            {
                return 1==1;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(0);
            }
        });

        // 任务3：切换到加工区域，对杭白菊进行"阴干"处理，奖励体力上限增加10点
        allTasks.Add(new TaskData
        {
            taskId = 3,
            description = "点击\"切换\"，进入加工区域，对杭白菊进行\"阴干\"处理",
            rewardDesc = "提高20点体力上限",
            checkCondition = () =>
            {
                var yaocaiData = gameData.currentData.unlockYaocaiList;
                return yaocaiData.ContainsKey(0) && yaocaiData[0] >= 1;
            },
            onComplete = () =>
            {
                GameDataManager.Instance.SetMaxEnergy(20);
            }
        });

        // 任务4：将"阴干杭白菊"与"三才碗"结合，研发新产品，奖励解锁ID为1的处理方法
        allTasks.Add(new TaskData
        {
            taskId = 4,
            description = "将\"阴干杭白菊\"与\"三才碗\"结合，研发新产品",
            rewardDesc = "解锁杭白菊的\"炭焙\"方法",
            checkCondition = () =>
            {
                return gameData.currentData.unlockChanpinList.ContainsKey(0);
            },
            onComplete = () =>
            {
                gameData.currentData.unlockProcessList.Add(1);
            }
        });

        // 任务5：生产一件新产品，奖励200金钱
        allTasks.Add(new TaskData
        {
            taskId = 5,
            description = "生产一件新产品",
            rewardDesc = "获得200金钱",
            checkCondition = () =>
            {
                foreach (var kvp in gameData.currentData.unlockChanpinList)
                {
                    if (kvp.Value >= 1)
                        return true;
                }
                return false;
            },
            onComplete = () =>
            {
                gameData.currentData.money += 200;
            }
        });

        // 任务6：点击"休息"，奖励解锁ID为1的器皿
        allTasks.Add(new TaskData
        {
            taskId = 6,
            description = "点击\"休息\"，恢复一次体力",
            rewardDesc = "获得器皿\"竹制蒸笼\"",
            checkCondition = () =>
            {
                return GameDataManager.Instance.currentData.playDay > 1;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(1);
            }
        });


        // 任务7：money大于1000
        allTasks.Add(new TaskData
        {
            taskId = 7,
            description = "第一桶金：持有的金钱达到1000",
            rewardDesc = "解锁杭白菊的\"蒸制\"方法",
            checkCondition = () =>
            {
                return GameDataManager.Instance.currentData.money >= 1000;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockProcessList.Add(2);
            }
        });

        // 任务8：检测所有的茶产品(在ChanPin.csv中的ID分别是0、5、10)是否全都解锁
        allTasks.Add(new TaskData
        {
            taskId = 8,
            description = "菊艺初成：研发出三种不同的茶",
            rewardDesc = "获得器皿\"铜制药辗\"",
            checkCondition = () =>
            {
                var products = gameData.currentData.unlockChanpinList;
                return products.ContainsKey(0) &&  
                       products.ContainsKey(5) &&
                       products.ContainsKey(9);
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(2);
            }
        });

        // 任务9：出售5件已生产的产品，奖励解锁ID为5的器皿"紫铜锅"
        allTasks.Add(new TaskData
        {
            taskId = 9,
            description = "前往商店出售10件任意已生产的产品",
            rewardDesc = "获得器皿\"紫铜锅\"",
            checkCondition = () =>
            {
                return gameData.currentData.soldProductCount >= 10;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(5);
            }
        });

        // 任务10：体力达到一次0
        allTasks.Add(new TaskData
        {
            taskId = 10,
            description = "精疲力尽：体力达到过0",
            rewardDesc = "提高20点体力上限",
            checkCondition = () =>
            {
                return gameData.currentData.energy==0;
            },
            onComplete = () =>
            {
                GameDataManager.Instance.SetMaxEnergy(20);
            }
        });

        // 任务11：一次销售额大于1000，包括速售与休息结算都可以，只要有一次销售获得的金钱大于1000
        allTasks.Add(new TaskData
        {
            taskId = 11,
            description = "一次销售时获得的金钱大于1000",
            rewardDesc = "获得器皿\"桑皮纸\"",
            checkCondition = () =>
            {
                return gameData.currentData.maxSingleSale >= 1000;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(4);
            }
        });

        // 任务12：累计恢复的体力达到300点，奖励解锁ID为3的器皿"石臼与木杵"
        allTasks.Add(new TaskData
        {
            taskId = 12,
            description = "累计恢复的体力达到300点",
            rewardDesc = "获得器皿\"石臼与木杵\"",
            checkCondition = () =>
            {
                return gameData.currentData.energyRestCount >= 300;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(3);
            }
        });

        // 任务13：通过"炭焙杭白菊"相关产品("炭焙杭白菊"相关产品在ChanPin.csv中对应的ID为5、6、7、8)赚取500金钱，奖励解锁ID为5的器皿"紫铜锅"
        allTasks.Add(new TaskData
        {
            taskId = 13,
            description = "出售炭焙杭白菊制作的产品累计赚取金钱达到500",
            rewardDesc = "获得500金钱",
            checkCondition = () =>
            {
                return gameData.currentData.earningsFromTanbei >= 500;
            },
            onComplete = () =>
            {
                gameData.currentData.money += 500;
            }
        });

        // 任务14：点击AI Button，打开AI Panel的次数大于等于10
        allTasks.Add(new TaskData
        {
            taskId = 14,
            description = "点击柜台前的迷你朱老板，累计与朱老板对话次数达到10次",
            rewardDesc = "获得器皿\"素布囊\"",
            checkCondition = () =>
            {
                return gameData.currentData.aiDialogCount >= 10;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(6);
            }
        });


        // 任务15：累计进购100朵原料杭白菊，奖励获得青瓷罐
        allTasks.Add(new TaskData
        {
            taskId = 15,
            description = "累计进购100朵杭白菊",
            rewardDesc = "获得器皿\"青瓷罐\"",
            checkCondition = () =>
            {
                return gameData.currentData.totalBuy >= 100;
            },
            onComplete = () =>
            {
                gameData.currentData.unlockQiMinList.Add(7);
            }
        });

        //在下面按上面同样格式添加任务

        foreach (var task in allTasks)
        {
            task.state = TaskState.Uncompleted;
            task.isCompleted = false;
            task.isRewarded = false; // 确保所有状态标记一致
        }
    }


    public void CheckAllTasks()
    {
        foreach (var task in allTasks)
        {
            // 打印当前任务ID和状态
            Debug.Log($"----- 检查任务 [{task.taskId}]：{task.description} -----");
            Debug.Log($"当前状态：{task.state}");

            // 检查并更新任务状态
            bool conditionMet = task.checkCondition.Invoke();
            Debug.Log($"任务条件是否满足：{conditionMet}");
            if (task.state == TaskState.Uncompleted && conditionMet)
            {
                task.state = TaskState.Completed;
                Debug.Log($"任务 [{task.taskId}] 状态更新为：{task.state}");
            }
        }

        // 触发UI刷新
        Debug.Log("触发 OnTaskUpdated 事件，通知UI刷新");
        EventManager.Instance.TriggerEvent("OnTaskUpdated");

        if (StoryTrigger.Instance != null)
        {
            StoryTrigger.Instance.CheckTaskCompletedCountTrigger();
        }
    }

    public void ClaimReward(int taskId)
    {
        var task = allTasks.Find(t => t.taskId == taskId);
        if (task == null)
        {
            Debug.LogError($"未找到任务ID: {taskId}");
            return;
        }

        Debug.Log($"尝试领取任务 {taskId} 奖励 - 当前状态: {task.state}");
        if (task.state == TaskState.Completed)
        {
            task.onComplete.Invoke();
            task.state = TaskState.Claimed;
            Debug.Log($"任务 {taskId} 奖励已领取，状态更新为: {task.state}");
            EventManager.Instance.TriggerEvent("OnTaskUpdated");
            SaveTaskProgress();
        }
        else
        {
            Debug.LogWarning($"任务 {taskId} 无法领取奖励，当前状态: {task.state}");
        }
    }



    // 保存任务进度
    private void SaveTaskProgress()
    {
    }

    // 加载任务进度
    private void LoadTaskProgress()
    {
        // 从GameData加载任务进度
        if (GameDataManager.Instance?.currentData != null)
        {
            LoadTasksFromGameData(GameDataManager.Instance.currentData);
        }
    }

    // 在TaskManager.cs中添加
    public void SaveTasksToGameData(GameData data)
    {
        data.taskStates.Clear();
        foreach (var task in allTasks)
        {
            data.taskStates[task.taskId] = (int)task.state;
        }
    }

    public void LoadTasksFromGameData(GameData data)
    {
        foreach (var task in allTasks)
        {
            if (data.taskStates.TryGetValue(task.taskId, out int state))
            {
                task.state = (TaskState)state;
            }
        }
    }
}