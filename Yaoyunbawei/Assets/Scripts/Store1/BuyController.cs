using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class BuyController : MonoBehaviour
{
    [SerializeField] private Button buyButton;
    [SerializeField] private GameObject buyPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button buyConfirmButton;

    [SerializeField] private Transform resourceGrid;
    [SerializeField] private GameObject resourcePrefab;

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

    [SerializeField] private Scrollbar resourceScrollbar;


    private int selectedResourceId = -1;
    private int buyCount = 0;
    private int currentResourcePrice = 0;

    // 长按相关变量
    private float addPressTime = 0f;
    private float reducePressTime = 0f;
    private const float longPressThreshold = 0.3f; // 长按触发阈值
    private int fastIncrementStep = 5;            // 默认步长（触屏）
    private float longPressInterval = 0.15f;      // 默认间隔（触屏）

    // 鼠标专用参数
    private const int mouseFastStep = 10;
    private const float mouseInterval = 0.1f;

    private float lastAddUpdateTime = 0f;
    private float lastReduceUpdateTime = 0f;

    // 触摸追踪
    private int addTouchId = -1;
    private int reduceTouchId = -1;
    private bool isUsingTouch = false;  // 是否正在使用触摸输入

    private void Start()
    {
        buyPanel.SetActive(false);
        cardPanel.SetActive(false);
        informationPanel?.SetActive(false);
        reducePanel?.SetActive(false);

        // 绑定事件
        closeButton.onClick.AddListener(HideBuyPanel);
        addButton.onClick.AddListener(() => UpdateCount(1));
        reduceButton.onClick.AddListener(() => UpdateCount(-1));
        buyConfirmButton.onClick.AddListener(ConfirmBuy);
        buyButton?.onClick.AddListener(ShowBuyPanel);

        // 初始禁用加减按钮
        addButton.interactable = false;
        reduceButton.interactable = false;

        // 自动查找BookController
        if (bookController == null)
        {
            bookController = FindObjectOfType<BookController>();
        }

        RefreshResourceList();
    }

    private void Update()
    {
        if (!buyPanel.activeSelf) return;

        // 检测输入类型并更新状态
        CheckInputType();

        // 处理触摸输入
        if (isUsingTouch)
        {
            HandleTouchInput();
        }
        // 处理鼠标输入
        else
        {
            HandleMouseInput();
        }
    }

    // 检测当前输入类型（触摸/鼠标）
    private void CheckInputType()
    {
        // 有触摸时优先判定为触摸输入
        if (Input.touchCount > 0)
        {
            isUsingTouch = true;
            // 使用触屏参数
            fastIncrementStep = 5;
            longPressInterval = 0.15f;
        }
        // 没有触摸但有鼠标按下时判定为鼠标输入
        else if (Input.GetMouseButton(0))
        {
            isUsingTouch = false;
            // 使用鼠标参数
            fastIncrementStep = mouseFastStep;
            longPressInterval = mouseInterval;
        }
        else
        {
            // 没有任何输入时重置状态
            isUsingTouch = false;
            addPressTime = 0;
            reducePressTime = 0;
            addTouchId = -1;
            reduceTouchId = -1;
        }
    }

    // 处理触摸输入
    private void HandleTouchInput()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            int touchId = touch.fingerId;

            // 处理Add按钮触摸
            if (IsTouchOverButton(touch, addButton))
            {
                HandleButtonTouch(touch, touchId, addButton, ref addPressTime,
                                 ref lastAddUpdateTime, ref addTouchId, fastIncrementStep);
            }
            // 处理Reduce按钮触摸
            else if (IsTouchOverButton(touch, reduceButton))
            {
                HandleButtonTouch(touch, touchId, reduceButton, ref reducePressTime,
                                 ref lastReduceUpdateTime, ref reduceTouchId, -fastIncrementStep);
            }
            // 触摸离开按钮区域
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

    // 处理按钮触摸逻辑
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

    // 处理鼠标输入
    private void HandleMouseInput()
    {
        // 处理Add按钮鼠标输入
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

        // 处理Reduce按钮鼠标输入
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

    // 更新长按状态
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

    // 检查触摸是否在按钮上
    private bool IsTouchOverButton(Touch touch, Button button)
    {
        return IsPositionOverButton(touch.position, button);
    }

    // 检查鼠标是否在按钮上
    private bool IsPointerOverButton(Button button)
    {
        return IsPositionOverButton(Input.mousePosition, button);
    }

    // 通用方法：检查位置是否在按钮上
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

    private void ShowBuyPanel()
    {
        buyPanel.SetActive(true);
        selectedResourceId = -1;
        buyCount = 0;
        currentResourcePrice = 0;
        UpdateCountDisplay();
        RefreshResourceList();
        
        if (resourceScrollbar != null)
            resourceScrollbar.value = 1;
    }

    private void RefreshResourceList()
    {
        foreach (Transform child in resourceGrid) Destroy(child.gameObject);

        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            Debug.LogError("GameDataManager或currentData为null");
            return;
        }

        if (bookController == null)
        {
            Debug.LogError("BookController引用无效");
            return;
        }

        foreach (var kvp in GameDataManager.Instance.currentData.unlockResourceList)
        {
            int id = kvp.Key;
            int count = kvp.Value;
            var cardData = bookController.GetCardData("Resource", id);

            if (string.IsNullOrEmpty(cardData.name))
            {
                Debug.LogWarning($"资源ID={id}数据缺失，跳过");
                continue;
            }

            int buyPrice = GetResourceBuyPrice(id);
            if (buyPrice <= 0)
            {
                Debug.LogWarning($"资源ID={id}价格无效，跳过");
                continue;
            }

            GameObject resource = Instantiate(resourcePrefab, resourceGrid);
            if (resource == null) continue;

            SetResourceUI(resource, id, cardData, count, buyPrice);

            Button resourceButton = resource.GetComponent<Button>();
            resourceButton?.onClick.AddListener(() => OnResourceClicked(id));
        }
    }

    private int GetResourceBuyPrice(int id)
    {
        if (bookController == null) return 0;

        string csvLine = bookController.GetCsvLineByTypeAndId("Resource", id);
        if (string.IsNullOrEmpty(csvLine)) return 0;

        string[] fields = bookController.SplitCsvLine(csvLine);
        return fields.Length >= 5 && int.TryParse(fields[4].Trim(), out int price) ? price : 0;
    }

    private void SetResourceUI(GameObject resource, int id,
        (string name, string shortDesc, string introduce) cardData, int count, int buyPrice)
    {
        // 设置图片
        Image img = resource.transform.Find("Card Image/Image")?.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = LoadSprite(id);
            img.enabled = img.sprite != null;
        }

        // 设置文本
        SetText(resource, "Card Name", cardData.name);
        SetText(resource, "Card Short", cardData.shortDesc);
        SetText(resource, "Cost Panel/Cost", $"{buyPrice}");
        SetText(resource, "Count Panel/Count", count.ToString());
    }

    private void SetText(GameObject parent, string path, string text)
    {
        Text textComp = parent.transform.Find(path)?.GetComponent<Text>();
        if (textComp != null)
            textComp.text = text;
    }

    private Sprite LoadSprite(int id)
    {
        return Resources.Load<Sprite>($"Common/Csv/Resource/{id}");
    }

    private void OnResourceClicked(int id)
    {
        selectedResourceId = id;
        buyCount = 0;
        currentResourcePrice = GetResourceBuyPrice(id);

        cardPanel.SetActive(true);
        informationPanel?.SetActive(true);
        ShowCardPanel(id);
        UpdateCountDisplay();
        UpdateButtonInteractivity();
    }

    private void ShowCardPanel(int id)
    {
        if (bookController == null) return;

        var cardData = bookController.GetCardData("Resource", id);
        cardNameText.text = cardData.name;
        cardShortText.text = cardData.shortDesc;
        cardIntroduceText.text = cardData.introduce;
        cardImage.sprite = LoadSprite(id);
    }

    private void UpdateCount(int change)
    {
        if (selectedResourceId == -1) return;

        int newCount = buyCount + change;
        int newCost = newCount * currentResourcePrice;

        // 金钱限制判断
        if (GameDataManager.Instance != null && GameDataManager.Instance.currentData != null)
        {
            if (newCost > GameDataManager.Instance.currentData.money)
                return; // 超过当前金钱，不允许购买
        }

        buyCount = Mathf.Clamp(newCount, 0, 999);
        UpdateCountDisplay();
        UpdateButtonInteractivity();
    }

    private void UpdateCountDisplay()
    {
        countText.text = buyCount.ToString();

        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
        {
            previousMoneyText.text = "0";
            reduceMoneyText.text = "0";
            currentMoneyText.text = "0";
            return;
        }

        var data = GameDataManager.Instance.currentData;
        previousMoneyText.text = $"{data.money}";

        if (selectedResourceId == -1)
        {
            reduceMoneyText.text = "0";
            currentMoneyText.text = $"{data.money}";
            reducePanel?.SetActive(false);
            return;
        }

        int cost = buyCount * currentResourcePrice;
        reduceMoneyText.text = $"{cost}";
        currentMoneyText.text = $"{Mathf.Max(data.money - cost, 0)}";
        reducePanel?.SetActive(buyCount > 0);
    }

    private void UpdateButtonInteractivity()
    {
        bool isResourceValid = selectedResourceId != -1 &&
            bookController != null &&
            !string.IsNullOrEmpty(bookController.GetCardData("Resource", selectedResourceId).name);

        bool canAdd = isResourceValid && buyCount < 999;
        if (canAdd && GameDataManager.Instance != null && GameDataManager.Instance.currentData != null)
        {
            int nextCost = (buyCount + 1) * currentResourcePrice;
            canAdd = nextCost <= GameDataManager.Instance.currentData.money;
        }

        addButton.interactable = canAdd;
        reduceButton.interactable = isResourceValid && buyCount > 0;
    }

    private void ConfirmBuy()
    {
        if (selectedResourceId == -1 || buyCount == 0) return;
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null) return;

        int cost = buyCount * currentResourcePrice;
        if (cost <= 0 || GameDataManager.Instance.currentData.money < cost) return;

        const int hangbaijuResourceId = 0;
        if (selectedResourceId == hangbaijuResourceId)
        {
            // 累计购买数量
            GameDataManager.Instance.currentData.totalBuy += buyCount;
        }

        // 更新数据
        GameDataManager.Instance.currentData.money -= cost;
        GameDataManager.Instance.AddUnlockResource(selectedResourceId, buyCount);

        // 重置状态
        buyCount = 0;
        selectedResourceId = -1;
        currentResourcePrice = 0;
        UpdateCountDisplay();
        UpdateButtonInteractivity();
        RefreshResourceList();
        TaskManager.Instance.CheckAllTasks();
    }

    private void HideBuyPanel()
    {
        buyPanel.SetActive(false);
        cardPanel.SetActive(false);
        informationPanel?.SetActive(false);
        reducePanel?.SetActive(false);

        selectedResourceId = -1;
        buyCount = 0;
        currentResourcePrice = 0;
        UpdateCountDisplay();
        UpdateButtonInteractivity();
    }
}
