using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public class BookController : MonoBehaviour
{
    [SerializeField] private GameObject bookPanel;
    [SerializeField] private GameObject cardPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button bookButton; 

    [SerializeField] private Button yaocaiButton;
    [SerializeField] private Button qiminButton;
    [SerializeField] private Button chanpinButton;
    [SerializeField] private GameObject yaocaiPanel;
    [SerializeField] private GameObject qiminPanel;
    [SerializeField] private GameObject chanpinPanel;

    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform yaocaiGrid;
    [SerializeField] private Transform qiminGrid;
    [SerializeField] private Transform chanpinGrid;

    [SerializeField] private Text detailNameText;
    [SerializeField] private Image detailImage;
    [SerializeField] private Text detailShortText;
    [SerializeField] private Text detailIntroduceText;

    [SerializeField] private Scrollbar yaocaiScrollbar;
    [SerializeField] private Scrollbar qiminScrollbar;
    [SerializeField] private Scrollbar chanpinScrollbar;

    // 控制每行显示的最大数量
    [SerializeField] private int maxItemsPerRow = 3;

    // 缓存字典包含额外字段（如价格）
    private Dictionary<string, Dictionary<int, (string name, string shortDesc, string introduce, string extraData)>> cardDataCache =
        new Dictionary<string, Dictionary<int, (string, string, string, string)>>();

    private void Start()
    {
        // 初始化面板状态
        bookPanel.SetActive(false);
        cardPanel.SetActive(false);
        HideAllCategoryPanels();

        // 绑定按钮事件
        yaocaiButton.onClick.AddListener(() => ShowCategoryPanel(yaocaiPanel));
        qiminButton.onClick.AddListener(() => ShowCategoryPanel(qiminPanel));
        chanpinButton.onClick.AddListener(() => ShowCategoryPanel(chanpinPanel));
        closeButton.onClick.AddListener(HideBookPanel);

        // 绑定Book按钮事件
        if (bookButton != null)
        {
            bookButton.onClick.AddListener(ToggleBookPanel);
        }
        else
        {
            Debug.LogError("请在Inspector中为BookController的bookButton赋值");
        }

        PreloadAllCardData();
        RefreshAllCards();

    }

    /// <summary>
    /// 切换图鉴面板显示状态
    /// </summary>
    private void ToggleBookPanel()
    {
        if (bookPanel.activeSelf)
        {
            HideBookPanel();
        }
        else
        {
            ShowBookPanel();
        }
    }

    /// <summary>
    /// 显示图鉴面板
    /// </summary>
    private void ShowBookPanel()
    {
        bookPanel.SetActive(true);
        // 默认选中第一个分类
        ShowCategoryPanel(yaocaiPanel);
        // 刷新卡牌列表（确保显示最新解锁状态）
        RefreshAllCards();
    }


    private void PreloadAllCardData()
    {
        LoadCardDataToCache("YaoCai");
        LoadCardDataToCache("QiMin");
        LoadCardDataToCache("ChanPin");
        LoadCardDataToCache("Resource");
    }

    private void LoadCardDataToCache(string csvType)
    {
        if (cardDataCache.ContainsKey(csvType)) return;

        var dataDict = new Dictionary<int, (string name, string shortDesc, string introduce, string extraData)>();
        TextAsset csvFile = Resources.Load<TextAsset>($"Common/Csv/{csvType}/{csvType}");

        if (csvFile == null)
        {
            Debug.LogError($"未找到CSV文件: Common/Csv/{csvType}/{csvType}.csv");
            cardDataCache[csvType] = dataDict;
            return;
        }

        string[] lines = csvFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning($"CSV文件内容为空或格式错误: {csvType}.csv");
            cardDataCache[csvType] = dataDict;
            return;
        }

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] fields = SplitCsvLine(line);

            int minFields = csvType == "Resource" ? 5 : 4;
            if (fields.Length < minFields)
            {
                Debug.LogWarning($"CSV行格式错误，字段不足: {csvType}.csv 第{i}行（应有{minFields}个，实际{fields.Length}个）");
                continue;
            }

            if (!int.TryParse(fields[0], out int id))
            {
                Debug.LogWarning($"CSV ID解析失败: {csvType}.csv 第{i}行 ID={fields[0]}");
                continue;
            }

            string name = fields[1];
            string shortDesc = fields[2];
            string introduce = fields[3];
            string extraData = csvType == "Resource" && fields.Length >= 5 ? fields[4] : "";

            if (!string.IsNullOrEmpty(introduce) && !introduce.StartsWith("　　"))
            {
                introduce = "　　" + introduce;
            }

            dataDict[id] = (name, shortDesc, introduce, extraData);
        }

        cardDataCache[csvType] = dataDict;
    }

    public string[] SplitCsvLine(string line)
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

    private void ShowCategoryPanel(GameObject targetPanel)
    {
        HideAllCategoryPanels();
        cardPanel.SetActive(false);
        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
            // 重置对应分类的滚动条
            if (targetPanel == yaocaiPanel && yaocaiScrollbar != null)
                yaocaiScrollbar.value = 1;
            else if (targetPanel == qiminPanel && qiminScrollbar != null)
                qiminScrollbar.value = 1;
            else if (targetPanel == chanpinPanel && chanpinScrollbar != null)
                chanpinScrollbar.value = 1;
        }
    }

    private void HideAllCategoryPanels()
    {
        yaocaiPanel.SetActive(false);
        qiminPanel.SetActive(false);
        chanpinPanel.SetActive(false);
    }

    private void RefreshAllCards()
    {
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            Debug.LogError("GameDataManager或currentData为null，无法刷新卡牌列表");
            return;
        }

        RefreshCards(yaocaiGrid, GameDataManager.Instance.currentData.unlockYaocaiList.Keys, "YaoCai");
        RefreshCards(qiminGrid, GameDataManager.Instance.currentData.unlockQiMinList, "QiMin");
        RefreshCards(chanpinGrid, GameDataManager.Instance.currentData.unlockChanpinList.Keys, "ChanPin");
    }

    /// <summary>
    /// 刷新卡牌列表，按指定行数限制排列
    /// </summary>
    private void RefreshCards(Transform grid, IEnumerable<int> ids, string csvType)
    {
        // 清空现有卡牌
        foreach (Transform child in grid)
        {
            Destroy(child.gameObject);
        }

        List<int> sortedIds = new List<int>(ids);
        sortedIds.Sort();

        foreach (int id in sortedIds)
        {
            if (cardDataCache.TryGetValue(csvType, out var dataDict))
            {
                if (dataDict.TryGetValue(id, out var cardData))
                {
                    if (string.IsNullOrEmpty(cardData.name))
                    {
                        Debug.LogWarning($"ID为 {id} 的 {csvType} 数据名称为空，跳过");
                        continue;
                    }
                    GameObject card = Instantiate(cardPrefab, grid);
                    if (card == null)
                    {
                        Debug.LogError($"实例化 {csvType} 卡牌预制件失败，ID: {id}");
                        continue;
                    }

                    // 设置卡片名称
                    Text cardNameText = card.transform.Find("Card Name/text")?.GetComponent<Text>();
                    if (cardNameText != null)
                    {
                        cardNameText.text = cardData.name;
                    }

                    // 设置卡片图片
                    Image cardImage = card.transform.Find("Card Image/Image")?.GetComponent<Image>();
                    if (cardImage != null)
                    {
                        cardImage.sprite = LoadSprite(csvType, id);
                        cardImage.enabled = cardImage.sprite != null;
                    }

                    // 绑定点击事件
                    Button cardBtn = card.GetComponent<Button>();
                    if (cardBtn != null)
                    {
                        cardBtn.onClick.AddListener(() =>
                        {
                            ShowCardDetail(csvType, id);
                        });
                    }
                }
                else
                {
                    Debug.LogWarning($"在 {csvType} 数据字典中未找到ID为 {id} 的数据");
                }
            }
            else
            {
                Debug.LogError($"未找到 {csvType} 对应的数据字典");
            }
        }
        AdjustGridLayout(grid);
    }

    /// <summary>
    /// 调整网格布局，确保每行最多显示指定数量的卡牌
    /// </summary>
    private void AdjustGridLayout(Transform grid)
    {
        GridLayoutGroup gridLayout = grid.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = maxItemsPerRow;
        }
        else
        {
            Debug.LogWarning($"网格{grid.name}没有GridLayoutGroup组件，无法设置每行最大数量");
        }
    }

    private void ShowCardDetail(string csvType, int id)
    {
        if (cardDataCache.TryGetValue(csvType, out var dataDict) && dataDict.TryGetValue(id, out var data))
        {
            detailNameText.text = data.name;

            detailImage.sprite = LoadSprite(csvType, id);
            detailImage.enabled = detailImage.sprite != null;

            detailShortText.text = data.shortDesc;
            detailIntroduceText.text = data.introduce;

            cardPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"未找到ID为{id}的{csvType}卡牌数据");
        }
    }

    public (string name, string shortDesc, string introduce) GetCardData(string csvType, int id)
    {
        if (cardDataCache.TryGetValue(csvType, out var dataDict) && dataDict.TryGetValue(id, out var data))
        {
            return (data.name, data.shortDesc, data.introduce);
        }
        return ("", "", "");
    }

    public int GetResourceBuyPrice(int id)
    {
        if (cardDataCache.TryGetValue("Resource", out var dataDict) && dataDict.TryGetValue(id, out var data))
        {
            int.TryParse(data.extraData, out int price);
            return price;
        }
        return 0;
    }

    public string GetCsvLineByTypeAndId(string csvType, int id)
    {
        TextAsset csvFile = Resources.Load<TextAsset>($"Common/Csv/{csvType}/{csvType}");
        if (csvFile == null) return null;

        string[] lines = csvFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] fields = SplitCsvLine(line);
            if (fields.Length > 0 && int.TryParse(fields[0], out int csvId) && csvId == id)
            {
                return line;
            }
        }
        return null;
    }

    public string[] SplitCsvLinePublic(string line)
    {
        return SplitCsvLine(line);
    }

    private Sprite LoadSprite(string csvType, int id)
    {
        return Resources.Load<Sprite>($"Common/Csv/{csvType}/{id}");
    }

    private void HideBookPanel()
    {
        bookPanel.SetActive(false);
        cardPanel.SetActive(false);
        HideAllCategoryPanels();
    }
}