using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SellController : MonoBehaviour
{
    [SerializeField] private Button showSellPanelButton;

    [SerializeField] private GameObject sellPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button fastSellButton;
    [SerializeField] private Button sellButton; // 上架按钮

    [SerializeField] private Transform leftGrid;  // 已上架产品区域
    [SerializeField] private Transform rightGrid; // 可上架产品区域
    [SerializeField] private GameObject cardbarPrefab;       // 右侧可上架预制件
    [SerializeField] private GameObject cardbarSellPrefab;   // 左侧已上架预制件

    // 缓存CSV数据
    private Dictionary<int, (string name, string shortDesc, int productionCost, int value)> chanpinDataCache;
    // 记录当前选中的待上架产品ID
    private int selectedProductId = -1;
    // 存储左右侧产品按钮的引用，用于控制交互状态
    private Dictionary<int, Button> rightProductButtons = new Dictionary<int, Button>();
    private Dictionary<int, GameObject> leftProductMap = new Dictionary<int, GameObject>();

    private void Start()
    {
        sellPanel.SetActive(false);
        closeButton.onClick.AddListener(HideSellPanel);
        fastSellButton.onClick.AddListener(FastSell);
        sellButton.onClick.AddListener(ConfirmSell);
        showSellPanelButton.onClick.AddListener(ShowSellPanel);

        chanpinDataCache = new Dictionary<int, (string, string, int, int)>();
        LoadChanpinCsvData();

        RefreshProductLists();
    }

    private void LoadChanpinCsvData()
    {
        chanpinDataCache.Clear();
        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/ChanPin/ChanPin");
        if (csv == null)
        {
            Debug.LogError("未找到ChanPin.csv文件，请检查路径是否正确");
            return;
        }

        string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning("ChanPin.csv内容为空或格式不正确");
            return;
        }

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] fields = line.Split(',');
            if (fields.Length < 8)
            {
                Debug.LogWarning($"ChanPin.csv第{i + 1}行格式错误，字段数量不足");
                continue;
            }

            if (!int.TryParse(fields[0], out int id) || !int.TryParse(fields[7], out int value))
            {
                Debug.LogWarning($"ChanPin.csv第{i + 1}行ID或Value解析失败");
                continue;
            }

            chanpinDataCache[id] = (
                name: fields[1],
                shortDesc: fields[2],
                productionCost: int.Parse(fields[6]),
                value: value
            );
        }
    }

    private void RefreshProductLists()
    {
        var data = GameDataManager.Instance.currentData;

        // 1. 处理右侧可上架产品
        foreach (var kvp in data.unlockChanpinList)
        {
            int id = kvp.Key;
            int count = kvp.Value;
            if (count <= 0) continue;

            bool isOnShelf = data.onChanpinList.Contains(id);

            if (!rightProductButtons.ContainsKey(id))
            {
                GameObject product = Instantiate(cardbarPrefab, rightGrid);
                SetProductUI(product, id, count, isSellPrefab: false);

                Button productButton = product.GetComponent<Button>();
                int productId = id;
                productButton.onClick.AddListener(() => SelectProduct(productId));
                rightProductButtons[id] = productButton;
            }
            else
            {
                GameObject product = rightProductButtons[id].gameObject;
                Text countText = product.transform.Find("Count Panel/Count").GetComponent<Text>();
                countText.text = count.ToString();
            }

            if (rightProductButtons.TryGetValue(id, out Button btn))
            {
                bool isSelected = selectedProductId == id;
                SetProductTransparency(btn.gameObject, isOnShelf, isSelected);

                btn.interactable = !isOnShelf;
            }
        }

        // 移除右侧已售罄的产品
        List<int> emptyProducts = new List<int>();
        foreach (var kvp in rightProductButtons)
        {
            int id = kvp.Key;
            if (!data.unlockChanpinList.TryGetValue(id, out int count) || count <= 0)
            {
                emptyProducts.Add(id);
            }
        }
        foreach (int id in emptyProducts)
        {
            Destroy(rightProductButtons[id].gameObject);
            rightProductButtons.Remove(id);
            if (selectedProductId == id)
            {
                selectedProductId = -1;
            }
        }

        // 2. 处理左侧已上架产品
        List<int> currentOnShelf = new List<int>(data.onChanpinList);
        foreach (int id in currentOnShelf)
        {
            if (!leftProductMap.ContainsKey(id))
            {
                if (data.unlockChanpinList.TryGetValue(id, out int count) && count > 0)
                {
                    GameObject product = Instantiate(cardbarSellPrefab, leftGrid);
                    SetProductUI(product, id, count, isSellPrefab: true);
                    product.GetComponent<Button>().onClick.AddListener(() => TakeOffShelf(id));
                    leftProductMap.Add(id, product);
                }
            }
            else
            {
                GameObject product = leftProductMap[id];
                Text countText = product.transform.Find("Count Panel/Count").GetComponent<Text>();
                countText.text = data.unlockChanpinList[id].ToString();
            }
        }

        // 3. 移除左侧已下架的产品
        List<int> toRemove = new List<int>();
        foreach (var kvp in leftProductMap)
        {
            if (!data.onChanpinList.Contains(kvp.Key))
                toRemove.Add(kvp.Key);
        }
        foreach (int id in toRemove)
        {
            Destroy(leftProductMap[id]);
            leftProductMap.Remove(id);
        }
    }

    private void SelectProduct(int id)
    {
        if (selectedProductId != -1 && rightProductButtons.TryGetValue(selectedProductId, out var prevButton))
        {
            bool wasOnShelf = GameDataManager.Instance.currentData.onChanpinList.Contains(selectedProductId);
            SetProductTransparency(prevButton.gameObject, wasOnShelf, false);
        }

        selectedProductId = id;
        if (rightProductButtons.TryGetValue(id, out var currButton))
        {
            bool isOnShelf = GameDataManager.Instance.currentData.onChanpinList.Contains(id);
            SetProductTransparency(currButton.gameObject, isOnShelf, true);
        }
    }

    private void ConfirmSell()
    {
        if (selectedProductId == -1) return;

        var data = GameDataManager.Instance.currentData;
        if (!data.onChanpinList.Contains(selectedProductId))
        {
            data.onChanpinList.Add(selectedProductId);
            selectedProductId = -1;
            RefreshProductLists();
        }
    }

    private void TakeOffShelf(int id)
    {
        var data = GameDataManager.Instance.currentData;
        if (data.onChanpinList.Contains(id))
        {
            data.onChanpinList.Remove(id);
            RefreshProductLists();
        }
    }

    private void SetProductUI(GameObject product, int id, int count, bool isSellPrefab)
    {
        if (!chanpinDataCache.TryGetValue(id, out var productData))
        {
            Debug.LogWarning($"未找到产品ID[{id}]的数据，无法设置UI");
            return;
        }

        Image image = product.transform.Find("Card Image/Image").GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>($"Common/Csv/ChanPin/{id}");
        image.enabled = image.sprite != null;

        Text cardName = product.transform.Find("Card Name").GetComponent<Text>();
        cardName.text = productData.name;

        if (!isSellPrefab)
        {
            Text cardShort = product.transform.Find("Card Short").GetComponent<Text>();
            cardShort.text = productData.shortDesc;
        }

        Text countText = product.transform.Find("Count Panel/Count").GetComponent<Text>();
        countText.text = count.ToString();

        Text valueText = product.transform.Find("Cost Panel/Cost").GetComponent<Text>();
        valueText.text = $"{productData.value}";
    }

    // 修复方法参数数量错误，添加isOnShelf和isSelected参数
    private void SetProductTransparency(GameObject product, bool isOnShelf, bool isSelected)
    {
        float alpha;
        if (isOnShelf)
        {
            // 上架状态的透明度（第二次变暗）
            alpha = 122f / 255f;
        }
        else if (isSelected)
        {
            // 选中状态的透明度（第一次变暗）
            alpha = 180f / 255f;
        }
        else
        {
            // 正常状态（不透明）
            alpha = 1f;
        }

        Image[] images = product.GetComponentsInChildren<Image>();
        foreach (Image img in images)
        {
            Color color = img.color;
            color.a = alpha;
            img.color = color;
        }
    }

    private bool IsTanbeiProduct(int productId)
    {
        return productId >= 5 && productId <= 8;
    }

    private void FastSell()
    {
        var data = GameDataManager.Instance.currentData;
        if (data.energy < 40) return;

        int totalMoney = 0;
        int totalSold = 0;
        int tanbeiRevenue = 0;
        List<int> soldIds = new List<int>();

        foreach (int id in data.onChanpinList)
        {
            if (data.unlockChanpinList.TryGetValue(id, out int count) && count > 0)
            {
                int value = chanpinDataCache[id].value;
                int revenue = count * value;
                totalMoney += revenue;
                totalSold += count;

                if (IsTanbeiProduct(id))
                {
                    tanbeiRevenue += revenue;
                }

                data.unlockChanpinList[id] = 0;
                soldIds.Add(id);
            }
        }

        data.earningsFromTanbei += tanbeiRevenue;

        if (totalMoney > data.maxSingleSale)
        {
            data.maxSingleSale = totalMoney;
        }

        foreach (int id in soldIds)
        {
            data.onChanpinList.Remove(id);
        }

        data.soldProductCount += totalSold;
        data.money += totalMoney;
        data.energy -= 40;

        ClearRightProducts();
        RefreshProductLists();
        TaskManager.Instance.CheckAllTasks();
    }

    private void ClearRightProducts()
    {
        foreach (var btn in rightProductButtons.Values)
        {
            Destroy(btn.gameObject);
        }
        rightProductButtons.Clear();
        selectedProductId = -1;
    }

    private void HideSellPanel()
    {
        if (selectedProductId != -1 && rightProductButtons.TryGetValue(selectedProductId, out var selectedBtn))
        {
            bool isOnShelf = GameDataManager.Instance.currentData.onChanpinList.Contains(selectedProductId);
            SetProductTransparency(selectedBtn.gameObject, isOnShelf, false);
        }

        selectedProductId = -1; 
        sellPanel.SetActive(false);
    }

    private void ShowSellPanel()
    {
        sellPanel.SetActive(true);
        RefreshProductLists();
    }
}