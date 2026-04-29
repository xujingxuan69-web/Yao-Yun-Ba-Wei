using System.Collections.Generic;

[System.Serializable]
public class GameData
{
    // 基础数据
    public float playTime;
    public int playYear = 0;
    public int playMonth = 3;
    public int playDay = 1;
    public int money = 500;
    public int energy = 80;
    public int maxEnergy = 80;



    // 剧情列表
    public List<string> storyCurList = new List<string>();
    public List<string> storyDoneList = new List<string>();

    // 解锁列表
    public Dictionary<int, int> unlockResourceList = new Dictionary<int, int> { { 0, 0 } };
    public List<int> unlockProcessList = new List<int>();
    public Dictionary<int, int> unlockYaocaiList = new Dictionary<int, int>();
    public List<int> unlockQiMinList = new List<int>();
    public Dictionary<int, int> unlockChanpinList = new Dictionary<int, int>();
    public List<int> onChanpinList = new List<int>();
    public Dictionary<int, int> taskStates = new Dictionary<int, int>();

    public string lastActiveScene;

    //任务解锁条件
    public int maxSingleSale = 0;       // 单次最高销售额
    public int aiDialogCount = 0;       // AI对话次数
    public int soldProductCount = 0;    // 已售出产品数量
    public bool hasReachedZeroEnergy = false; // 是否达到过零体力
    public int energyRestCount = 0;     // 累计恢复体力值
    public int earningsFromTanbei = 0;  // 炭焙产品收益
    public int totalBuy = 0;            // 累计购买数量
    public int maxMoney = 0;           // 最大持有的金钱
}
