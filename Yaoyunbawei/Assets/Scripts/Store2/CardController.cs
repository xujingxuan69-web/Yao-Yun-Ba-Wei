using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System.Text;

public class CardController : MonoBehaviour
{
    [SerializeField] private GameObject rndPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button productButton;
    [SerializeField] private Text moneyText;
    [SerializeField] private Button rndButton;

    [SerializeField] private GameObject slot1;
    [SerializeField] private GameObject slot2;
    [SerializeField] private GameObject yaocaiPanel;
    [SerializeField] private GameObject qiminPanel;
    [SerializeField] private Button yaocaiButton;
    [SerializeField] private Button qiminButton;

    [SerializeField] private Transform yaocaiGrid;
    [SerializeField] private Transform qiminGrid;
    [SerializeField] private GameObject cardPrefab;

    [SerializeField] private Scrollbar yaocaiScrollbar;
    [SerializeField] private Scrollbar qiminScrollbar;


    private int selectedYaocaiId = -1;
    private int selectedQiminId = -1;

    private Dictionary<int, string> yaocaiNameMap = new Dictionary<int, string>(); // 药材ID -> 名称
    private Dictionary<int, string> qiminNameMap = new Dictionary<int, string>();  // 器皿ID -> 名称
    private Dictionary<int, List<int>> qiminYaocaiMap = new Dictionary<int, List<int>>();     // 器皿ID -> 对应药材ID
    private Dictionary<int, int> qiminProductCost = new Dictionary<int, int>();   // 器皿ID -> 研发价格
    private Dictionary<(int yaocaiId, int qiminId), int> productIdMap = new Dictionary<(int, int), int>();

    private void Start()
    {
        rndPanel.SetActive(false);
        yaocaiPanel.SetActive(false);
        qiminPanel.SetActive(false);

        closeButton.onClick.AddListener(HideRndPanel);
        productButton.onClick.AddListener(CreateProduct);
        yaocaiButton.onClick.AddListener(() => ShowCategoryPanel(yaocaiPanel, qiminPanel));
        qiminButton.onClick.AddListener(() => ShowCategoryPanel(qiminPanel, yaocaiPanel));

        if (rndButton != null)
        {
            rndButton.onClick.AddListener(ShowRndPanel);
        }
        else
        {
            Debug.LogError("请在Inspector中为rndButton赋值");
        }

        moneyText.text = "???";

        LoadYaocaiCsvData(); 
        LoadQiMinCsvData();
        LoadChanPinCsvData();

        Debug.Log($"器皿数据加载完成 - 名称映射数量: {qiminNameMap.Count}, 关联药材映射数量: {qiminYaocaiMap.Count}");
        if (qiminNameMap.ContainsKey(0))
        {
            Debug.Log($"ID为0的器皿名称: {qiminNameMap[0]}");
        }
        else
        {
            Debug.LogWarning("qiminNameMap中未找到ID为0的器皿数据");
        }


        productButton.interactable = false;

        if (slot1 != null)
        {
            slot1.GetComponent<Button>()?.onClick.AddListener(() =>
            {
                ResetYaocai();
                RefreshCardLists();
            });
        }
        if (slot2 != null)
        {
            slot2.GetComponent<Button>()?.onClick.AddListener(() =>
            {
                ResetQimin();
                RefreshCardLists();
            });
        }
    }

    // 加载药材 CSV 数据
    private void LoadYaocaiCsvData()
    {
        yaocaiNameMap.Clear();

        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/YaoCai/YaoCai");
        if (csv == null)
        {
            Debug.LogError("未找到 YaoCai.csv，请检查路径：Common/Csv/YaoCai/YaoCai");
            return;
        }

        string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning("YaoCai.csv 内容为空或格式错误");
            return;
        }

        // 跳过标题行，从第 2 行开始读取
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] fields = SplitCsvLine(line);
            if (fields.Length < 2) // 假设第 0 列是 ID，第 1 列是名称
            {
                Debug.LogWarning($"YaoCai.csv 第 {i + 1} 行格式错误，至少需要 2 个字段");
                continue;
            }

            if (!int.TryParse(fields[0], out int yaocaiId))
            {
                Debug.LogWarning($"YaoCai.csv 第 {i + 1} 行 ID 解析失败: {fields[0]}");
                continue;
            }

            string name = fields[1]; // 读取名称字段
            yaocaiNameMap[yaocaiId] = name;
        }
    }

    private void ShowRndPanel()
    {
        rndPanel.SetActive(true);
        yaocaiPanel.SetActive(false);
        qiminPanel.SetActive(false);
        RefreshCardLists();
    }

    // 加载器皿 CSV 数据
    private void LoadQiMinCsvData()
    {
        qiminNameMap.Clear();
        qiminYaocaiMap.Clear();
        qiminProductCost.Clear();

        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/QiMin/QiMin");
        if (csv == null)
        {
            Debug.LogError("未找到 QiMin.csv，请检查路径：Common/Csv/QiMin/QiMin");
            return;
        }

        string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning("QiMin.csv 内容为空或格式错误");
            return;
        }

        Debug.Log($"开始解析QiMin.csv，共{lines.Length - 1}行数据（排除标题行）");

        // 跳过标题行，从第 2 行开始读取
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
            {
                Debug.LogWarning($"QiMin.csv 第{i + 1}行为空，已跳过");
                continue;
            }

            string[] fields = SplitCsvLine(line);
            if (fields.Length < 6) // 假设至少 6 个字段（ID、...、药材ID、成本）
            {
                Debug.LogWarning($"QiMin.csv 第 {i + 1} 行格式错误，至少需要 6 个字段，实际有{fields.Length}个");
                continue;
            }

            if (!int.TryParse(fields[0], out int qiminId))
            {
                Debug.LogWarning($"QiMin.csv 第 {i + 1} 行ID解析失败，字段值: {fields[0]}");
                continue;
            }

            if (!int.TryParse(fields[5], out int productValue))
            {
                Debug.LogWarning($"QiMin.csv 第 {i + 1} 行成本解析失败，字段值: {fields[5]}");
                continue;
            }

            // 读取器皿名称（假设第 1 列是名称）
            if (fields.Length > 1)
            {
                string qiminName = fields[1];
                qiminNameMap[qiminId] = qiminName;
                Debug.Log($"解析到器皿 - ID: {qiminId}, 名称: {qiminName}");
            }
            else
            {
                Debug.LogWarning($"QiMin.csv 第 {i + 1} 行未找到名称字段，ID: {qiminId}");
            }

            // 处理关联药材ID（支持多ID格式）
            List<int> yaocaiIds = new List<int>();
            if (!string.IsNullOrEmpty(fields[4]))
            {
                foreach (string yaocaiStr in fields[4].Split(','))
                {
                    if (int.TryParse(yaocaiStr.Trim(), out int ycId))
                    {
                        yaocaiIds.Add(ycId);
                    }
                    else
                    {
                        Debug.LogWarning($"QiMin.csv 第 {i + 1} 行药材ID解析失败，值: {yaocaiStr}");
                    }
                }
            }
            else
            {
                Debug.LogWarning($"QiMin.csv 第 {i + 1} 行未找到药材ID字段，ID: {qiminId}");
            }
            qiminYaocaiMap[qiminId] = yaocaiIds;
            Debug.Log($"器皿ID: {qiminId} 关联的药材ID列表: {string.Join(",", yaocaiIds)}");

            qiminProductCost[qiminId] = productValue;
        }
    }

    private void LoadChanPinCsvData()
    {
        productIdMap.Clear();
        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/ChanPin/ChanPin");
        if (csv == null)
        {
            Debug.LogError("未找到 ChanPin.csv，请检查路径：Common/Csv/ChanPin/ChanPin");
            return;
        }

        string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1) return;

        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = SplitCsvLine(lines[i].Trim());
            if (fields.Length < 6) continue;

            if (int.TryParse(fields[0], out int productId) &&
                int.TryParse(fields[4], out int yaocaiId) &&
                int.TryParse(fields[5], out int qiminId))
            {
                // 存储“药材ID+器皿ID”到“产品ID”的映射
                productIdMap[(yaocaiId, qiminId)] = productId;
            }
        }
    }

    private string[] SplitCsvLine(string line)
    {
        List<string> fields = new List<string>();
        StringBuilder currentField = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (i < line.Length - 1 && line[i + 1] == '"')
                {
                    currentField.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(currentField.ToString());
                currentField.Clear();
            }
            else
            {
                currentField.Append(c);
            }
        }

        fields.Add(currentField.ToString());
        return fields.ToArray();
    }

    private void ShowCategoryPanel(GameObject showPanel, GameObject hidePanel)
    {
        showPanel.SetActive(true);
        hidePanel.SetActive(false);

        if (showPanel == yaocaiPanel && yaocaiScrollbar != null)
            yaocaiScrollbar.value = 1;
        else if (showPanel == qiminPanel && qiminScrollbar != null)
            qiminScrollbar.value = 1;
    }

    private void RefreshCardLists()
    {
        RefreshGrid(yaocaiGrid, GameDataManager.Instance.currentData.unlockYaocaiList.Keys, "YaoCai", true);
        RefreshGrid(qiminGrid, GameDataManager.Instance.currentData.unlockQiMinList, "QiMin", false);
    }

    private void RefreshGrid(Transform grid, IEnumerable<int> ids, string csvType, bool isYaocai)
    {
        if (grid == null || cardPrefab == null) return;

        int selectedId = isYaocai ? selectedYaocaiId : selectedQiminId;
        // 只检查当前类型是否有选中项，不影响另一类型
        bool isCurrentTypeSelected = isYaocai ? selectedYaocaiId != -1 : selectedQiminId != -1;

        foreach (Transform child in grid) Destroy(child.gameObject);

        foreach (int id in ids)
        {
            GameObject card = Instantiate(cardPrefab, grid);

            // 加载名称和图片
            Text nameText = card.transform.Find("Card Name/text")?.GetComponent<Text>();
            if (nameText != null)
                nameText.text = LoadCardName(csvType, id);
            Image image = card.transform.Find("Card Image/Image")?.GetComponent<Image>();
            if (image != null)
                image.sprite = LoadSprite(csvType, id);

            Button btn = card.GetComponent<Button>();
            if (btn != null)
            {
                // 若当前类型有选中项，所有同类型预制件禁用并变暗
                if (isCurrentTypeSelected)
                {
                    btn.interactable = false;
                    card.GetComponent<Image>().color = new Color(1, 1, 1, 125f / 255f);
                }
                else
                {
                    // 无选中时，仅当前选中的预制件禁用
                    if (id == selectedId)
                    {
                        btn.interactable = false;
                        card.GetComponent<Image>().color = new Color(1, 1, 1, 125f / 255f);
                    }
                    else
                    {
                        // 绑定点击事件（仅无选中时可交互）
                        int cardId = id;
                        btn.onClick.AddListener(() =>
                        {
                            if (isYaocai)
                            {
                                if (selectedYaocaiId == -1) SelectYaocai(cardId);
                                else if (selectedYaocaiId == cardId) ResetYaocai();
                            }
                            else
                            {
                                if (selectedQiminId == -1) SelectQimin(cardId);
                                else if (selectedQiminId == cardId) ResetQimin();
                            }
                            RefreshCardLists();
                        });
                    }
                }
            }
        }
    }

    private void UpdateSlotDisplay(GameObject slot, string csvType, int id)
    {
        if (slot == null) return;

        Text nameText = slot.transform.Find("Card Name/text")?.GetComponent<Text>();
        if (nameText != null)
            nameText.text = LoadCardName(csvType, id);

        Image image = slot.transform.Find("Card Image/Image")?.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = LoadSprite(csvType, id);
            image.enabled = image.sprite != null;
        }

        slot.SetActive(true);
    }

    private void SelectYaocai(int id)
    {
        if (slot1 == null)
        {
            Debug.LogError("slot1（药材卡槽）未赋值，请在Inspector中设置");
            return;
        }
        selectedYaocaiId = id;
        UpdateSlotDisplay(slot1, "YaoCai", id);
        slot1.SetActive(true);
        CheckMatch();
    }

    private void SelectQimin(int id)
    {
        if (slot2 == null)
        {
            Debug.LogError("slot2（器皿卡槽）未赋值，请在Inspector中设置");
            return;
        }

        // 新增：选中器皿时的调试信息
        Debug.Log($"选中器皿ID: {id}");
        if (qiminNameMap.TryGetValue(id, out string name))
        {
            Debug.Log($"选中的器皿名称: {name}");
        }
        else
        {
            Debug.LogError($"选中的器皿ID: {id} 在qiminNameMap中不存在");
        }

        selectedQiminId = id;
        UpdateSlotDisplay(slot2, "QiMin", id);
        slot2.SetActive(true);
        CheckMatch();
    }

    private void CheckMatch()
    {
        // 原有逻辑：任一卡槽未选中
        if (selectedYaocaiId == -1 || selectedQiminId == -1)
        {
            moneyText.text = "???";
            productButton.interactable = false;
            return;
        }

        // 原有逻辑：计算产品ID并检查是否已研发
        int productId = GetProductIdByMaterials(selectedYaocaiId, selectedQiminId);
        var data = GameDataManager.Instance.currentData;
        if (data.unlockChanpinList.ContainsKey(productId))
        {
            moneyText.text = "已研发";
            productButton.interactable = false;
            return;
        }

        // 原有逻辑：判断是否匹配
        if (IsQiminMatchYaocai(selectedQiminId, selectedYaocaiId))
        {
            int cost = GetProductUnlockCost(selectedYaocaiId, selectedQiminId);
            if (cost == -1)
            {
                moneyText.text = "无研发数据";
                productButton.interactable = false;
            }
            else
            {
                // 新增：体力判定（研发消耗40体力）
                bool hasEnoughEnergy = data.energy >= 40;
                // 金钱判定
                bool canAfford = data.money >= cost;

                // 优先提示体力不足
                if (!hasEnoughEnergy)
                {
                    moneyText.text = "体力不足";
                    productButton.interactable = false;
                }
                // 体力充足时检查金钱
                else if (!canAfford)
                {
                    moneyText.text = $"￥{cost}（不足）";
                    productButton.interactable = false;
                }
                // 两者都充足
                else
                {
                    moneyText.text = $"￥{cost}";
                    productButton.interactable = true;
                }
            }
        }
        else
        {
            moneyText.text = "???";
            productButton.interactable = false;
        }
    }

    private void CreateProduct()
    {
        int productId = GetProductIdByMaterials(selectedYaocaiId, selectedQiminId);
        if (productId == -1)
        {
            Debug.LogWarning("无效的产品ID，无法研发");
            return;
        }

        int cost = GetProductUnlockCost(selectedYaocaiId, selectedQiminId);
        var data = GameDataManager.Instance.currentData;
        
        // 新增：体力不足时直接返回
        if (data.energy < 40)
        {
            moneyText.text = "体力不足";
            return;
        }

        // 原有：金钱不足时返回
        if (data.money < cost)
        {
            moneyText.text = $"￥{cost}（不足）";
            return;
        }

        // 正常扣除逻辑（体力+金钱）
        if (!data.unlockChanpinList.ContainsKey(productId))
            data.unlockChanpinList[productId] = 0;

        data.money -= cost;
        data.energy -= 40; // 消耗40体力

        ResetSlots();
        RefreshCardLists();
        TaskManager.Instance.CheckAllTasks();
    }

    private void ResetSlots()
    {
        selectedYaocaiId = -1;
        selectedQiminId = -1;
        slot1.SetActive(false);
        slot2.SetActive(false);
        moneyText.text = "???";
        productButton.interactable = false;
    }

    private void HideRndPanel()
    {
        rndPanel.SetActive(false);
        ResetSlots();
    }

    private string LoadCardName(string csvType, int id)
    {
        // 新增：获取名称时的调试信息
        Debug.Log($"加载{csvType}名称 - ID: {id}");

        if (csvType == "YaoCai")
        {
            if (yaocaiNameMap.TryGetValue(id, out string name))
                return name;
            else
                Debug.LogWarning($"yaocaiNameMap中未找到ID: {id}");
        }
        else if (csvType == "QiMin")
        {
            if (qiminNameMap.TryGetValue(id, out string name))
                return name;
            else
                Debug.LogWarning($"qiminNameMap中未找到ID: {id}");
        }

        return $"{csvType}_{id}";
    }


    private Sprite LoadSprite(string csvType, int id) { return Resources.Load<Sprite>($"Common/Csv/{csvType}/{id}"); }

    private bool IsQiminMatchYaocai(int qiminId, int yaocaiId)
    {
        if (qiminYaocaiMap.TryGetValue(qiminId, out List<int> targetYaocaiIds))
            return targetYaocaiIds.Contains(yaocaiId);

        return false;
    }

    private int GetProductUnlockCost(int yaocaiId, int qiminId)
    {
        if (qiminProductCost.TryGetValue(qiminId, out int cost))
            return cost;

        return -1;
    }

    private void ResetYaocai()
    {
        selectedYaocaiId = -1;
        slot1.SetActive(false);
        CheckMatch();
    }

    private void ResetQimin()
    {
        selectedQiminId = -1;
        slot2.SetActive(false);
        CheckMatch(); 
    }

    private int GetProductIdByMaterials(int yaocaiId, int qiminId)
    {
        // 从映射表中获取产品ID，未找到则返回-1（避免无效ID）
        if (productIdMap.TryGetValue((yaocaiId, qiminId), out int productId))
        {
            return productId;
        }
        return -1;
    }


}
