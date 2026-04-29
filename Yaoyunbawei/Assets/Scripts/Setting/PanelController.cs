using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;


public class PanelController : MonoBehaviour
{
    [Header("模式切换")]
    [SerializeField] private Toggle saveToggle;      // 存档模式开关
    [SerializeField] private Toggle loadToggle;      // 读档模式开关
    [SerializeField] private Toggle settingToggle;   // 设置面板开关

    [Header("面板引用")]
    [SerializeField] private GameObject savePanel;   // 存档/读档共用面板
    [SerializeField] private GameObject settingPanel;// 设置面板

    [Header("存档槽")]
    [SerializeField] private Button[] slotButtons;   // 6个存档槽按钮
    [SerializeField] private Text modeInfoText;      // 模式提示文本（可选）
    [SerializeField] private Color textColor = Color.black; // 文本颜色（默认为黑色）

    [Header("存档按钮元素")]
    [SerializeField] private Image[] slotImages;  // 存档场景画面
    [SerializeField] private GameObject[] slotInformations;  // 信息面板
    [SerializeField] private Text[] playTimeTexts;  // 游戏时长文本
    [SerializeField] private Text[] playMonthTexts;  // 月份文本
    [SerializeField] private Text[] playDayTexts;  // 经营日文本
    [SerializeField] private Text[] moneyTexts;  // 金钱文本

    [Header("透明度设置")]
    [SerializeField] private float transparentAlpha = 122f / 255f; // 透明状态（122/255）
    [SerializeField] private float opaqueAlpha = 255f / 255f;      // 不透明状态（255/255）

    [Header("场景名称")]
    [SerializeField] private string menuSceneName = "Menu";
    private bool isSaveMode = true;                  // 当前模式：true=存档 false=读档

    // 新增：无存档时显示的图片
    private Sprite withoutSaveSprite;

    private void Start()
    {
        // 加载无存档图片资源
        withoutSaveSprite = Resources.Load<Sprite>("Setting/WithoutSave");
        if (withoutSaveSprite == null)
        {
            Debug.LogWarning("未找到WithoutSave图片，请检查路径是否为Assets/Resources/Setting/WithoutSave");
        }

        // 初始化面板状态
        savePanel.SetActive(false);
        settingPanel.SetActive(false);

        // 注册Toggle事件
        saveToggle.onValueChanged.AddListener(OnSaveToggleChanged);
        loadToggle.onValueChanged.AddListener(OnLoadToggleChanged);
        settingToggle.onValueChanged.AddListener(OnSettingToggleChanged);

        // 绑定存档槽按钮事件
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slotIndex = i + 1; // 存档槽从1开始（与SaveManager对应）
            slotButtons[i].onClick.AddListener(() => OnSlotButtonClicked(slotIndex));
        }

        if (slotButtons.Length != slotImages.Length ||
            slotButtons.Length != slotInformations.Length ||
            slotButtons.Length != playTimeTexts.Length ||
            slotButtons.Length != playMonthTexts.Length ||
            slotButtons.Length != playDayTexts.Length ||
            slotButtons.Length != moneyTexts.Length)
        {
            Debug.LogError("存档按钮相关数组长度不匹配");
        }

        // 初始化模式显示
        UpdateModeInfo();
    }

    #region 面板控制
    private void OnSaveToggleChanged(bool isOn)
    {
        if (isOn)
        {
            isSaveMode = true;
            savePanel.SetActive(true);
            loadToggle.isOn = false; // 互斥逻辑
            RefreshSlotButtons();    // 刷新按钮状态（包括透明度）
            UpdateModeInfo();
        }
    }

    private void OnLoadToggleChanged(bool isOn)
    {
        if (isOn)
        {
            isSaveMode = false;
            savePanel.SetActive(true);
            saveToggle.isOn = false; // 互斥逻辑
            RefreshSlotButtons();    // 刷新按钮状态（包括透明度）
            UpdateModeInfo();
        }
    }

    private void OnSettingToggleChanged(bool isOn)
    {
        settingPanel.SetActive(isOn);
        if (isOn)
        {
            // 打开设置面板时关闭存档面板
            savePanel.SetActive(false);
            saveToggle.isOn = false;
            loadToggle.isOn = false;
        }
    }

    private void UpdateModeInfo()
    {
        if (modeInfoText != null)
        {
            modeInfoText.text = isSaveMode ? "当前模式：保存游戏" : "当前模式：加载游戏";
            modeInfoText.color = textColor; // 确保模式提示文本也是黑色
        }
    }
    #endregion

    #region 存档槽操作
    private void OnSlotButtonClicked(int slotIndex)
    {
        if (isSaveMode)
        {
            SaveToSlot(slotIndex);
        }
        else
        {
            LoadFromSlot(slotIndex);
        }
    }

    /// <summary>
    /// 刷新存档槽显示（包含透明度和文本状态）
    /// </summary>
    private void RefreshSlotButtons()
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogError("SaveManager.Instance is null! 请确保正确创建了SaveManager实例");
            for (int i = 0; i < slotButtons.Length; i++)
            {
                UpdateButtonState(slotButtons[i], i + 1, false, null);
            }
            return;
        }

        // 刷新每个按钮状态
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slotIndex = i + 1;
            SaveInfo saveInfo = SaveManager.Instance.GetSaveInfo(slotIndex);
            bool hasSave = saveInfo != null && saveInfo.exists;

            UpdateButtonState(slotButtons[i], slotIndex, hasSave, saveInfo);
            LoadSlotPreview(slotIndex); // 加载存档预览图
        }
    }

    /// <summary>
    /// 更新单个按钮的状态（文本和透明度）
    /// </summary>
    private void UpdateButtonState(Button button, int slotIndex, bool hasSave, SaveInfo saveInfo)
    {
        int index = slotIndex - 1;  // 转换为数组索引
        if (index < 0 || index >= slotButtons.Length) return;

        if (button == null) return;

        Image buttonImage = button.GetComponent<Image>();
        Color imageColor = Color.white; // 按钮背景色（默认白色，只改透明度）

        // 加载模式下无存档的特殊处理
        if (!isSaveMode && !hasSave)
        {
            // 无存档且在加载模式：透明且不可点击
            imageColor.a = transparentAlpha;
            button.interactable = false;
        }
        else
        {
            // 其他情况：不透明且可点击
            imageColor.a = opaqueAlpha;
            button.interactable = true;
        }

        // 根据存档状态设置信息显示和图片
        if (hasSave && saveInfo != null)
        {
            // 显示信息面板
            slotInformations[index].SetActive(true);

            // 更新信息文本
            playTimeTexts[index].text = $"游戏时长 {FormatPlayTime(saveInfo.playTime)}";
            playMonthTexts[index].text = $"月份 {saveInfo.playMonth}月";
            playDayTexts[index].text = $"经营日 第{saveInfo.playDay}天";
            moneyTexts[index].text = $"金钱 {saveInfo.money:N0}";
        }
        else
        {
            // 隐藏信息面板，使用无存档图片
            slotInformations[index].SetActive(false);

            // 设置无存档图片
            if (slotImages[index] != null)
            {
                slotImages[index].sprite = withoutSaveSprite;
            }
        }

        // 应用按钮背景颜色
        if (buttonImage != null)
        {
            buttonImage.color = imageColor;
        }
    }

    /// <summary>
    /// 格式化游玩时间为 时:分:秒
    /// </summary>
    private string FormatPlayTime(float totalSeconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(totalSeconds);
        return $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}";
    }
    #endregion

    public class SaveInfo
    {
        public bool exists;
        public float playTime;     // 游玩总时间（秒）
        public int playMonth;      // 经营月份
        public int playDay;        // 经营天数
        public int money;          // 金钱数量
    }

    #region 存档/读档核心逻辑
    /// <summary>
    /// 保存到指定存档槽
    /// </summary>
    private void SaveToSlot(int slotIndex)
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogError("SaveManager未初始化");
            return;
        }

        StartCoroutine(CaptureSceneAndSave(slotIndex));
    }

    private IEnumerator CaptureSceneAndSave(int slotIndex)
    {
        // 直接使用进入设置前的截图，无需再次隐藏UI和切换场景
        if (SettingController.PreSettingScreenshot == null)
        {
            Debug.LogError("没有预存的场景截图，无法保存");
            yield break;
        }

        // 保存截图
        byte[] bytes = SettingController.PreSettingScreenshot.EncodeToPNG();
        string path = Path.Combine(Application.persistentDataPath, $"save_slot_{slotIndex}_preview.png");
        File.WriteAllBytes(path, bytes);

        // 执行保存
        SaveManager.Instance.SaveGame(slotIndex);
        RefreshSlotButtons();
    }

    private void LoadSlotPreview(int slotIndex)
    {
        int index = slotIndex - 1;
        if (index < 0 || index >= slotImages.Length) return;

        string path = Path.Combine(Application.persistentDataPath, $"save_slot_{slotIndex}_preview.png");
        if (File.Exists(path))
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);
            Rect rect = new Rect(0, 0, texture.width, texture.height);
            slotImages[index].sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f));
        }
        else
        {
            // 没有截图时使用无存档图片
            slotImages[index].sprite = withoutSaveSprite;
        }
    }

    /// <summary>
    /// 从指定存档槽加载
    /// </summary>
    private void LoadFromSlot(int slotIndex)
    {
        if (SaveManager.Instance == null) return;

        if (SaveManager.Instance.LoadGame(slotIndex))
        {
            CloseAllPanels();
            // 延迟一帧加载场景对象（等待场景加载完成）
            StartCoroutine(LoadSceneObjectsAfterDelay(slotIndex));
        }
    }

    private IEnumerator LoadSceneObjectsAfterDelay(int slotIndex)
    {
        yield return new WaitForEndOfFrame();
        SaveManager.Instance.LoadSceneObjects(slotIndex);
    }

    /// <summary>
    /// 关闭所有面板并安全卸载Setting场景
    /// </summary>
    private void CloseAllPanels()
    {
        // 先关闭面板UI
        if (savePanel != null) savePanel.SetActive(false);
        if (settingPanel != null) settingPanel.SetActive(false);

        if (saveToggle != null) saveToggle.isOn = false;
        if (loadToggle != null) loadToggle.isOn = false;
        if (settingToggle != null) settingToggle.isOn = false;

        // 安全卸载Setting场景的逻辑
        UnloadSettingSceneSafely();
    }

    /// <summary>
    /// 安全卸载Setting场景（确保不会卸载最后一个场景）
    /// </summary>
    private void UnloadSettingSceneSafely()
    {
        // 检查当前加载的场景数量
        if (SceneManager.sceneCount <= 1)
        {
            SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
        }
        else
        {
            SceneManager.UnloadSceneAsync("Setting");
        }
    }
    #endregion

    // 外部控制接口
    public void ShowSavePanel(bool show)
    {
        savePanel.SetActive(show);
        if (show)
        {
            saveToggle.isOn = true;
            loadToggle.isOn = false;
            isSaveMode = true;
            RefreshSlotButtons();
        }
    }

    public void ShowSettingPanel(bool show)
    {
        settingPanel.SetActive(show);
    }

    // 兼容旧代码的接口（如果其他脚本仍有调用）
    public void ShowLoadPanel(bool show)
    {
        savePanel.SetActive(show);
        if (show)
        {
            saveToggle.isOn = false;
            loadToggle.isOn = true;
            isSaveMode = false;
            RefreshSlotButtons();
        }
    }
}