using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Text;

public class ProductionController : MonoBehaviour
{
    [SerializeField] private Button productionButton;
    [SerializeField] private GameObject productionPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button produceButton;

    [SerializeField] private Transform productGrid;
    [SerializeField] private GameObject productPrefab;

    [SerializeField] private Button addButton;
    [SerializeField] private Button reduceButton;
    [SerializeField] private Text countText;
    [SerializeField] private Text previousMoneyText;
    [SerializeField] private Text reduceMoneyText;
    [SerializeField] private Text currentMoneyText;
    [SerializeField] private GameObject reducePanel;

    [SerializeField] private GameObject cardPanel;
    [SerializeField] private Text cardNameText;
    [SerializeField] private Image cardImage;
    [SerializeField] private Text cardShortText;
    [SerializeField] private Text cardIntroduceText;

    [SerializeField] private GameObject informationPanel;
    [SerializeField] private BookController bookController;

    [SerializeField] private Scrollbar productScrollbar;

    // 手动绑定的药材信息文本组件
    [SerializeField] private Text yaoCaiNameText;    // 绑定Yaocai Name文本
    [SerializeField] private Text productionCountText; // 绑定Production Count文本
    [SerializeField] private GameObject yaoCaiInfoRoot; // 药材信息UI的主实体

    private int selectedProductId = -1;
    private int produceCount = 0;
    private int currentProductProductionCost = 0;

    // 长按相关变量
    private float addPressTime = 0f;
    private float reducePressTime = 0f;
    private const float longPressThreshold = 0.3f;
    private int fastIncrementStep = 5;
    private float longPressInterval = 0.15f;

    private bool isAddPressed = false;
    private bool isReducePressed = false;

    // 鼠标特定设置
    private const int mouseFastStep = 10;
    private const float mouseInterval = 0.1f;

    private float lastAddUpdateTime = 0f;
    private float lastReduceUpdateTime = 0f;

    // 触摸相关
    private int addTouchId = -1;
    private int reduceTouchId = -1;
    private bool isUsingTouch = false;

    // 产品数据缓存
    private Dictionary<int, (string name, string shortDesc, string introduce, int productionCost, int value, int yaoCaiId, int qiMinId)> productDataCache =
        new Dictionary<int, (string, string, string, int, int, int, int)>();

    // 药材数据缓存
    private Dictionary<int, (string name, string shortDesc, string introduce, int resourceId, int processId, int count)> yaoCaiDataCache =
        new Dictionary<int, (string, string, string, int, int, int)>();

    private int requiredYaoCaiId = -1;
    private int singleProductYaoCaiCost = 1;



    private void Start()
    {
        productionPanel.SetActive(false);
        cardPanel.SetActive(false);
        informationPanel?.SetActive(false);
        reducePanel?.SetActive(false);
        HideYaoCaiInfo();

        closeButton.onClick.AddListener(HideProductionPanel);
        addButton.onClick.AddListener(() => UpdateCount(1));
        reduceButton.onClick.AddListener(() => UpdateCount(-1));
        produceButton.onClick.AddListener(ConfirmProduce);

        if (productionPanel != null)
        {
            productionButton.onClick.AddListener(ShowProductionPanel);
        }
        else
        {
            Debug.LogError("请在Inspector中为ProductionController的productionButton赋值");
        }

        addButton.interactable = false;
        reduceButton.interactable = false;

        if (bookController == null)
        {
            bookController = FindObjectOfType<BookController>();
        }

        LoadAllProductDataFromCsv();
        LoadYaoCaiDataFromCsv();
        RefreshProductList();
    }

    private void Update()
    {
        if (!productionPanel.activeSelf) return;

        CheckInputType();

        if (isUsingTouch)
        {
            HandleTouchInput();
        }
        else
        {
            HandleMouseInput();
        }

        if (isAddPressed && addButton.interactable)
        {
            addPressTime += Time.deltaTime;
            UpdateLongPressState(ref addPressTime, ref lastAddUpdateTime, fastIncrementStep);
        }
        if (isReducePressed && reduceButton.interactable)
        {
            reducePressTime += Time.deltaTime;
            UpdateLongPressState(ref reducePressTime, ref lastReduceUpdateTime, -fastIncrementStep);
        }
    }

    private void CheckInputType()
    {
        if (Input.touchCount > 0)
        {
            isUsingTouch = true;
            fastIncrementStep = 5;
            longPressInterval = 0.15f;
        }
        else if (Input.GetMouseButton(0))
        {
            isUsingTouch = false;
            fastIncrementStep = mouseFastStep;
            longPressInterval = mouseInterval;
        }
        else
        {
            isUsingTouch = false;
            addPressTime = 0;
            reducePressTime = 0;
            addTouchId = -1;
            reduceTouchId = -1;
        }
    }

    private void HandleTouchInput()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            int touchId = touch.fingerId;

            if (IsTouchOverButton(touch, addButton))
            {
                HandleButtonTouch(touch, touchId, addButton, ref addPressTime,
                                 ref lastAddUpdateTime, ref addTouchId, fastIncrementStep);
            }
            else if (IsTouchOverButton(touch, reduceButton))
            {
                HandleButtonTouch(touch, touchId, reduceButton, ref reducePressTime,
                                 ref lastReduceUpdateTime, ref reduceTouchId, -fastIncrementStep);
            }
            else
            {
                if (touchId == addTouchId)
                {
                    addPressTime = 0;
                    addTouchId = -1;
                }
                else if (touchId == reduceTouchId)
                {
                    reducePressTime = 0;
                    reduceTouchId = -1;
                }
            }
        }
    }

    private void HandleButtonTouch(Touch touch, int touchId, Button targetButton,
                                 ref float pressTime, ref float lastUpdateTime,
                                 ref int trackingTouchId, int step)
    {
        if (!targetButton.interactable)
        {
            pressTime = 0;
            trackingTouchId = -1;
            return;
        }

        switch (touch.phase)
        {
            case TouchPhase.Began:
                trackingTouchId = touchId;
                pressTime = 0;
                lastUpdateTime = 0;
                break;

            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                if (trackingTouchId == touchId)
                {
                    pressTime += Time.deltaTime;
                    UpdateLongPressState(ref pressTime, ref lastUpdateTime, step);
                }
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                if (trackingTouchId == touchId)
                {
                    pressTime = 0;
                    trackingTouchId = -1;
                }
                break;
        }
    }

    private void HandleMouseInput()
    {
        if (IsPointerOverButton(addButton))
        {
            if (Input.GetMouseButton(0))
            {
                addPressTime += Time.deltaTime;
                UpdateLongPressState(ref addPressTime, ref lastAddUpdateTime, fastIncrementStep);
            }
            else
            {
                addPressTime = 0;
            }
        }
        else
        {
            addPressTime = 0;
        }

        if (IsPointerOverButton(reduceButton))
        {
            if (Input.GetMouseButton(0))
            {
                reducePressTime += Time.deltaTime;
                UpdateLongPressState(ref reducePressTime, ref lastReduceUpdateTime, -fastIncrementStep);
            }
            else
            {
                reducePressTime = 0;
            }
        }
        else
        {
            reducePressTime = 0;
        }
    }

    private void UpdateLongPressState(ref float pressTime, ref float lastUpdateTime, int step)
    {
        if (pressTime >= longPressThreshold)
        {
            if (Time.time - lastUpdateTime >= longPressInterval)
            {
                UpdateCount(step);
                lastUpdateTime = Time.time;
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.pointerCurrentRaycast.gameObject == addButton.gameObject)
            isAddPressed = true;
        else if (eventData.pointerCurrentRaycast.gameObject == reduceButton.gameObject)
            isReducePressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerCurrentRaycast.gameObject == addButton.gameObject)
            isAddPressed = false;
        else if (eventData.pointerCurrentRaycast.gameObject == reduceButton.gameObject)
            isReducePressed = false;
    }

    private bool IsTouchOverButton(Touch touch, Button button)
    {
        return IsPositionOverButton(touch.position, button);
    }

    private bool IsPointerOverButton(Button button)
    {
        return IsPositionOverButton(Input.mousePosition, button);
    }

    private bool IsPositionOverButton(Vector2 position, Button button)
    {
        if (EventSystem.current == null || button == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = position;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            if (result.gameObject == button.gameObject)
            {
                return true;
            }
        }
        return false;
    }

    private void LoadAllProductDataFromCsv()
    {
        productDataCache.Clear();
        // 修正CSV文件路径
        TextAsset csvFile = Resources.Load<TextAsset>("Common/Csv/ChanPin/ChanPin");

        if (csvFile == null)
        {
            Debug.LogError("未找到产品CSV文件: Common/Csv/ChanPin/ChanPin.csv");
            return;
        }

        string[] lines = csvFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning("产品CSV文件内容为空或格式不正确");
            return;
        }

        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = SplitCsvLine(lines[i]);
            // 产品CSV格式: ID,名称,简短介绍,详细介绍,YaoCai ID,QiMin ID,Production,Value
            if (fields.Length >= 8)
            {
                if (int.TryParse(fields[0], out int id) &&
                    int.TryParse(fields[4], out int yaoCaiId) &&  // 读取药材ID
                    int.TryParse(fields[5], out int qiMinId) &&   // 读取器皿ID
                    int.TryParse(fields[6], out int productionCost) &&
                    int.TryParse(fields[7], out int value))
                {
                    string name = fields[1];
                    string shortDesc = fields[2];
                    string introduce = fields[3];

                    if (!productDataCache.ContainsKey(id))
                    {
                        productDataCache.Add(id, (name, shortDesc, introduce, productionCost, value, yaoCaiId, qiMinId));
                    }
                }
                else
                {
                    Debug.LogWarning($"产品CSV第{i + 1}行数据格式错误: {lines[i]}");
                }
            }
            else
            {
                Debug.LogWarning($"产品CSV第{i + 1}行列数不足: {lines[i]}");
            }
        }
    }

    public void LoadYaoCaiDataFromCsv()
    {
        yaoCaiDataCache.Clear();
        // 修正CSV文件路径
        TextAsset csvFile = Resources.Load<TextAsset>("Common/Csv/YaoCai/YaoCai");
        if (csvFile == null)
        {
            Debug.LogError("未找到药材CSV文件: Common/Csv/YaoCai/YaoCai.csv");
            return;
        }

        string[] lines = csvFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1)
        {
            Debug.LogWarning("药材CSV文件内容为空或格式不正确");
            return;
        }

        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = SplitCsvLine(lines[i]);
            // 药材CSV格式: ID,名称,简短介绍,详细介绍,Resource ID,Process ID
            if (fields.Length >= 6 && int.TryParse(fields[0], out int id))
            {
                string name = fields[1];
                string shortDesc = fields[2];
                string introduce = fields[3];
                int resourceId = int.TryParse(fields[4], out int rid) ? rid : -1;
                int processId = int.TryParse(fields[5], out int pid) ? pid : -1;

                // 获取玩家拥有的药材数量
                int count = 0;
                if (GameDataManager.Instance != null && GameDataManager.Instance.currentData != null)
                {
                    GameDataManager.Instance.currentData.unlockYaocaiList.TryGetValue(id, out count);
                }

                if (!yaoCaiDataCache.ContainsKey(id))
                {
                    yaoCaiDataCache.Add(id, (name, shortDesc, introduce, resourceId, processId, count));
                }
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

    private void RefreshProductList()
    {
        foreach (Transform child in productGrid) Destroy(child.gameObject);

        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            Debug.LogError("GameDataManager或currentData为null");
            return;
        }

        foreach (var kvp in GameDataManager.Instance.currentData.unlockChanpinList)
        {
            int id = kvp.Key;
            int count = kvp.Value;

            if (!productDataCache.TryGetValue(id, out var productData))
            {
                Debug.LogWarning($"产品ID={id}数据缺失，跳过显示");
                continue;
            }

            GameObject product = Instantiate(productPrefab, productGrid);
            if (product == null) continue;

            SetProductUI(product, id, productData, count);

            Button productButton = product.GetComponent<Button>();
            productButton?.onClick.AddListener(() => OnProductClicked(id));
        }
    }

    private void SetProductUI(GameObject product, int id,
     (string name, string shortDesc, string introduce, int productionCost, int value, int yaoCaiId, int qiMinId) productData, int count)
    {
        Image img = product.transform.Find("Card Image/Image")?.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = LoadProductSprite(id);
            img.enabled = img.sprite != null;
        }

        SetText(product, "Card Name", productData.name);
        SetText(product, "Card Short", productData.shortDesc);
        SetText(product, "Cost Panel/Cost", productData.productionCost.ToString());
        SetText(product, "Count Panel/Count", count.ToString());
    }

    private void SetText(GameObject parent, string path, string text)
    {
        Text textComp = parent.transform.Find(path)?.GetComponent<Text>();
        if (textComp != null)
            textComp.text = text;
    }

    private void ShowProductionPanel()
    {
        productionPanel.SetActive(true);
        selectedProductId = -1;
        produceCount = 0;
        currentProductProductionCost = 0;
        UpdateCountDisplay();
        RefreshProductList();
        HideYaoCaiInfo(); // 显示面板时默认隐藏药材信息

        if (productScrollbar != null)
            productScrollbar.value = 1;
    }

    private void OnProductClicked(int id)
    {
        if (!productDataCache.TryGetValue(id, out var productData))
        {
            Debug.LogWarning($"未找到产品ID={id}的数据");
            return;
        }

        selectedProductId = id;
        produceCount = 0;
        currentProductProductionCost = productData.productionCost;
        requiredYaoCaiId = productData.yaoCaiId; // 直接从缓存获取药材ID，无需再次读取CSV

        cardPanel.SetActive(true);
        informationPanel?.SetActive(true);
        ShowCardPanel(id, productData);
        UpdateCountDisplay();
        UpdateButtonInteractivity();
        ShowYaoCaiInfo(); // 选中产品时显示药材信息UI

        UpdateYaoCaiInfoUI();
    }

    private void ShowCardPanel(int id, (string name, string shortDesc, string introduce, int productionCost, int value, int yaoCaiId, int qiMinId) productData)
    {
        cardNameText.text = productData.name;
        cardShortText.text = productData.shortDesc;
        cardIntroduceText.text = productData.introduce;
        cardImage.sprite = LoadProductSprite(id);
    }

    private void UpdateCount(int change)
    {
        if (selectedProductId == -1) return;

        int newCount = produceCount + change;
        int newCost = newCount * currentProductProductionCost;

        // 检查药材数量是否足够
        bool isYaoCaiEnough = true;
        int maxPossibleCount = 999; // 默认最大数量

        if (requiredYaoCaiId != -1 && yaoCaiDataCache.TryGetValue(requiredYaoCaiId, out var yaoCaiData))
        {
            // 计算基于药材数量的最大可能制作数量
            maxPossibleCount = yaoCaiData.count;
            int needYaoCaiCount = newCount * singleProductYaoCaiCost;
            isYaoCaiEnough = needYaoCaiCount <= yaoCaiData.count;
        }

        // 检查金钱是否足够
        bool isMoneyEnough = true;
        if (GameDataManager.Instance != null && GameDataManager.Instance.currentData != null)
        {
            isMoneyEnough = newCost <= GameDataManager.Instance.currentData.money;
        }

        // 应用限制
        if (isYaoCaiEnough && isMoneyEnough)
        {
            produceCount = Mathf.Clamp(newCount, 0, maxPossibleCount);
            UpdateCountDisplay();
            UpdateButtonInteractivity();
            UpdateYaoCaiInfoUI();
        }
    }

    private void UpdateCountDisplay()
    {
        countText.text = produceCount.ToString();

        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            previousMoneyText.text = "0";
            reduceMoneyText.text = "0";
            currentMoneyText.text = "0";
            return;
        }

        var data = GameDataManager.Instance.currentData;
        previousMoneyText.text = $"{data.money}";

        if (selectedProductId == -1)
        {
            reduceMoneyText.text = "0";
            currentMoneyText.text = $"{data.money}";
            reducePanel?.SetActive(false);
            return;
        }

        int cost = produceCount * currentProductProductionCost;
        reduceMoneyText.text = $"{cost}";
        currentMoneyText.text = $"{Mathf.Max(data.money - cost, 0)}";
        reducePanel?.SetActive(produceCount > 0);
    }

    /// <summary>
    /// 更新药材信息UI（包含显示控制）
    /// </summary>
    private void UpdateYaoCaiInfoUI()
    {
        if (yaoCaiInfoRoot == null) return;

        // 根据选中状态更新显示
        if (selectedProductId == -1 || requiredYaoCaiId == -1)
        {
            HideYaoCaiInfo();
            return;
        }

        ShowYaoCaiInfo(); // 确保UI可见

        // 更新文本内容
        if (yaoCaiDataCache.TryGetValue(requiredYaoCaiId, out var yaoCaiData))
        {
            // 显示药材名称
            yaoCaiNameText.text = yaoCaiData.name;

            // 显示制作所需数量(拥有数量)
            int needCount = produceCount * singleProductYaoCaiCost;
            productionCountText.text = $"{needCount}({yaoCaiData.count})";
        }
        else
        {
            yaoCaiNameText.text = "未知药材";
            productionCountText.text = "0(0)";
        }
    }

    private void UpdateButtonInteractivity()
    {
        bool isProductValid = selectedProductId != -1 && productDataCache.ContainsKey(selectedProductId);
        bool canAdd = isProductValid && produceCount < 999;

        if (canAdd && GameDataManager.Instance != null && GameDataManager.Instance.currentData != null)
        {
            int nextCost = (produceCount + 1) * currentProductProductionCost;
            canAdd = nextCost <= GameDataManager.Instance.currentData.money;

            // 检查药材是否足够
            if (requiredYaoCaiId != -1 && yaoCaiDataCache.TryGetValue(requiredYaoCaiId, out var yaoCaiData))
            {
                int needYaoCaiCount = (produceCount + 1) * singleProductYaoCaiCost;
                canAdd = canAdd && needYaoCaiCount <= yaoCaiData.count;
            }
        }

        addButton.interactable = canAdd;
        reduceButton.interactable = isProductValid && produceCount > 0;
    }

    private void ConfirmProduce()
    {
        if (selectedProductId == -1 || produceCount == 0) return;
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null) return;

        int cost = produceCount * currentProductProductionCost;
        if (cost <= 0 || GameDataManager.Instance.currentData.money < cost) return;

        // 扣除药材
        if (requiredYaoCaiId != -1 && yaoCaiDataCache.TryGetValue(requiredYaoCaiId, out var yaoCaiData))
        {
            int needYaoCaiCount = produceCount * singleProductYaoCaiCost;
            if (yaoCaiData.count >= needYaoCaiCount)
            {
                GameDataManager.Instance.currentData.unlockYaocaiList[requiredYaoCaiId] -= needYaoCaiCount;
                LoadYaoCaiDataFromCsv();
            }
            else
            {
                Debug.LogWarning("药材数量不足，无法制作");
                return;
            }
        }

        // 更新数据
        GameDataManager.Instance.currentData.money -= cost;
        GameDataManager.Instance.currentData.unlockChanpinList[selectedProductId] += produceCount;

        // 重置状态
        produceCount = 0;
        selectedProductId = -1;
        currentProductProductionCost = 0;
        requiredYaoCaiId = -1;
        UpdateCountDisplay();
        UpdateButtonInteractivity();
        RefreshProductList();
        HideYaoCaiInfo(); // 制作完成后隐藏药材信息

        TaskManager.Instance.CheckAllTasks();
    }

    private void HideProductionPanel()
    {
        productionPanel.SetActive(false);
        cardPanel.SetActive(false);
        informationPanel?.SetActive(false);
        reducePanel?.SetActive(false);
        HideYaoCaiInfo(); // 关闭面板时隐藏药材信息

        selectedProductId = -1;
        produceCount = 0;
        currentProductProductionCost = 0;
        UpdateCountDisplay();
        UpdateButtonInteractivity();
    }

    // 新增：显示药材信息UI
    private void ShowYaoCaiInfo()
    {
        if (yaoCaiInfoRoot != null)
            yaoCaiInfoRoot.SetActive(true);
    }

    // 新增：隐藏药材信息UI
    private void HideYaoCaiInfo()
    {
        if (yaoCaiInfoRoot != null)
            yaoCaiInfoRoot.SetActive(false);
    }

    private Sprite LoadProductSprite(int id)
    {
        return Resources.Load<Sprite>($"Common/Csv/ChanPin/{id}");
    }
}
