using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Vuplex.WebView;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;
using Vuplex.WebView.Demos;
using System.Collections;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System;

[System.Serializable]
public class WebInputData
{
    public string webValue;
    public string elementId;
    public string tagName;
}

[System.Serializable]
public class SyncResult
{
    public bool success;
    public string oldValue;
    public string newValue;
    public string tagName;
    public string id;
    public bool focused; // 标识同步时元素是否处于聚焦状态
}

public class ConversationController : MonoBehaviour
{
    public static ConversationController Instance;

    [Header("问候音频")]
    [SerializeField] private AudioClip[] greetingClips; // 按初始问候语顺序对应
    private AudioSource audioSource;

    [Header("UI 引用")]
    [SerializeField] private GameObject aiPanel;
    [SerializeField] private Button miniButton;
    [SerializeField] private GameObject choosePanel;
    [SerializeField] private GameObject chosenPanel;
    [SerializeField] private GameObject panelBackground;
    [SerializeField] private CanvasGroup panelBackgroundCanvas;
    [SerializeField] private GameObject askPanel;
    [SerializeField] private Button conversationButton;
    [SerializeField] private Text wordsText;
    [SerializeField] private Button missionButton;
    [SerializeField] private Button storyButton;
    [SerializeField] private Button aiButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private InputField inputField;
    [SerializeField] private Button buttonSend;
    [SerializeField] private Button buttonBack;
    [SerializeField] private Button buttonWebsite;
    [SerializeField] private ScrollRect chatScrollView;
    [SerializeField] private Transform content;
    [SerializeField] private GameObject messagePrefab;
    [SerializeField] private Button historyButton;
    [SerializeField] private Button returnButton;
    [SerializeField] private Button reloadWebButton;
    [SerializeField] private Button webCloseButton;
    [SerializeField] private Button conversationReturnButton;


    // 网页输入同步的InputField
    [Header("网页输入同步")]
    [SerializeField] private InputField webInputSyncField;
    [SerializeField] private Text messageText;  // 中间同步文本
    [SerializeField] private float inputFieldTransparency = 0.5f;
    [SerializeField] private float webButtonTransparency = 0.5f;

    [Header("AI")]
    [SerializeField] private EnhancedChatManager chatManager;
    private bool isWaitingForResponse = false;
    private const string waitingMessage = "我琢磨琢磨，你先等会儿...";
    [SerializeField] private Text historyText;

    [Header("内置网页 (3D WebView)")]
    [SerializeField] private Button websiteBackButton;
    [SerializeField] private string targetUrl = "https://example.com";
    [SerializeField] private GameObject webViewOverlay;
    [SerializeField] private RectTransform webViewContainer;
    private CanvasWebViewPrefab webView;

    [Header("侧边栏控制")]
    [SerializeField] private Button sidebarOpenButton;
    [SerializeField] private Button sidebarCloseButton;
    [SerializeField] private GameObject sidebarPanel;

    [Header("设置")]
    public int maxWordsPerDisplay = 100;

    private int state = 0;
    private int conversationTimes = 0;
    private List<string> initialGreetings = new List<string>
    {
        "怎么了，阿桂？",
        "有什么想问的吗？",
        "呵呵，有什么想问的就尽管问吧。"
    };
    private string currentFullResponse = "";
    private int currentDisplayPosition = 0;
    private bool isAwaitingResponseComplete = false;
    private Vector2 _lastWebViewSize = Vector2.zero;
    private HardwareKeyboardListener _hardwareKeyboardListener;
    private bool _isHandlingWebInput = false;
    private bool _isWebInputFocused = false;  // 跟踪网页输入框聚焦状态
    private float _lastInputTime = 0f;        // 用于输入节流
    private string _lastSyncedText = "";      // 记录最后同步的文本，避免重复同步
    private bool _useUnityInputField;         // 是否使用Unity输入框而非原生输入
    private bool _keepSynchronizing = false;  // 控制是否持续同步

    private void Awake()
    {
        // 确保单例唯一
        if (Instance == null)
        {
            Instance = this;
            // 添加音频源组件
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 根据平台决定是否使用Unity输入框
        _useUnityInputField = Application.platform == RuntimePlatform.WindowsPlayer ||
                             Application.platform == RuntimePlatform.WindowsEditor;

        aiPanel.SetActive(false);
        panelBackground.SetActive(true);
        panelBackgroundCanvas.alpha = 0;
        panelBackgroundCanvas.interactable = false;
        panelBackgroundCanvas.blocksRaycasts = false;

        askPanel.SetActive(false);
        choosePanel.SetActive(true);
        conversationButton.gameObject.SetActive(true);
        returnButton.gameObject.SetActive(false);
        websiteBackButton.gameObject.SetActive(false);
        if (reloadWebButton != null)
            reloadWebButton.gameObject.SetActive(false);

        if (conversationReturnButton != null)
        {
            conversationReturnButton.onClick.AddListener(OnConversationReturnClicked);
            conversationReturnButton.gameObject.SetActive(false); // 默认隐藏
        }

        if (messageText != null)
        {
            // 获取或添加CanvasGroup组件
            CanvasGroup canvasGroup = messageText.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = messageText.gameObject.AddComponent<CanvasGroup>();
            }

            // 通过CanvasGroup设置为全透明、不可交互、可穿透
            canvasGroup.alpha = 0;               // 透明度
            canvasGroup.interactable = false;    // 不可交互
            canvasGroup.blocksRaycasts = false;  // 可穿透

            // 确保文本自身不接收射线检测
            messageText.raycastTarget = false;
        }


        // 设置输入框和按钮的透明度
        SetInputFieldTransparency();
        SetWebButtonTransparency();

        // 初始化网页同步输入框
        if (webInputSyncField != null)
        {
            webInputSyncField.gameObject.SetActive(false);
            webInputSyncField.onValueChanged.AddListener(OnWebInputSyncChanged);
            webInputSyncField.onEndEdit.AddListener(OnWebInputSyncEndEdit);

            // 处理输入框失去焦点事件
            EventTrigger trigger = webInputSyncField.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = webInputSyncField.gameObject.AddComponent<EventTrigger>();
            }

            // 清除现有相同事件，避免重复添加
            trigger.triggers.RemoveAll(entry => entry.eventID == EventTriggerType.Deselect);

            // 添加Deselect事件监听，更可靠地检测输入框失去焦点
            EventTrigger.Entry deselectEntry = new EventTrigger.Entry();
            deselectEntry.eventID = EventTriggerType.Deselect;
            deselectEntry.callback.AddListener((data) => { OnWebInputSyncDeselected(); });
            trigger.triggers.Add(deselectEntry);
        }

        // 注册其他按钮事件
        miniButton.onClick.AddListener(OnMiniButtonClicked);
        closeButton.onClick.AddListener(OnCloseButtonClicked);
        missionButton.onClick.AddListener(OnMissionButtonClicked);
        storyButton.onClick.AddListener(OnStoryButtonClicked);
        aiButton.onClick.AddListener(OnAIButtonClicked);
        conversationButton.onClick.AddListener(OnConversationButtonClicked);
        buttonSend.onClick.AddListener(OnSendButtonClicked);
        buttonBack.onClick.AddListener(OnBackButtonClicked);
        inputField.onValueChanged.AddListener(OnInputFieldChanged);
        buttonWebsite.onClick.AddListener(OpenWebsite);
        websiteBackButton.onClick.AddListener(GoBackInWebView);
        historyButton.onClick.AddListener(OnHistoryButtonClicked);
        sidebarOpenButton.onClick.AddListener(OpenSidebar);
        sidebarCloseButton.onClick.AddListener(CloseSidebar);
        returnButton.onClick.AddListener(OnReturnButtonClicked);
        webCloseButton.onClick.AddListener(CloseWebsite);
        webCloseButton.gameObject.SetActive(false);
        if (reloadWebButton != null)
            reloadWebButton.onClick.AddListener(ReloadWebView);

        if (webViewOverlay != null)
            webViewOverlay.SetActive(false);

        UpdateSendButtonState();

        if (chatManager == null)
            chatManager = FindObjectOfType<EnhancedChatManager>();

        if (chatManager != null)
        {
            chatManager.OnNewResponseReceived += HandleNewAIResponse;
            chatManager.OnWaitingForResponse += HandleWaitingState;
        }

        if (webViewContainer != null)
        {
            var rectTransform = webViewContainer.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                var layoutElement = webViewContainer.gameObject.GetComponent<LayoutElement>();
                if (layoutElement == null)
                    layoutElement = webViewContainer.gameObject.AddComponent<LayoutElement>();
            }
        }

        _setupHardwareKeyboard();
        if (sidebarPanel != null)
            sidebarPanel.SetActive(false);  // 默认隐藏侧边栏
        if (sidebarOpenButton != null)
            sidebarOpenButton.gameObject.SetActive(false);  // 先隐藏，将在打开网页时显示
    }

    public void TriggerAIPanel()
    {
        OnMiniButtonClicked();

    }

    // 设置输入框透明度
    private void SetInputFieldTransparency()
    {
        if (webInputSyncField != null)
        {
            // 限制透明度值在0-1范围内
            float alpha = Mathf.Clamp01(inputFieldTransparency);

            // 设置输入框背景透明度
            Image background = webInputSyncField.GetComponent<Image>();
            if (background != null)
            {
                Color color = background.color;
                color.a = alpha;
                background.color = color;
            }

            // 设置输入框文本透明度（稍微高一点，确保可读性）
            if (webInputSyncField.textComponent != null)
            {
                Color textColor = webInputSyncField.textComponent.color;
                textColor.a = Mathf.Min(alpha + 0.3f, 1f); // 文本比背景稍明显
                webInputSyncField.textComponent.color = textColor;
            }
        }
    }

    // 设置网页按钮透明度
    private void SetWebButtonTransparency()
    {
        // 限制透明度值在0-1范围内
        float alpha = Mathf.Clamp01(webButtonTransparency);

        // 设置返回按钮
        if (websiteBackButton != null)
        {
            SetButtonTransparency(websiteBackButton, alpha);
        }

        // 设置重载按钮
        if (reloadWebButton != null)
        {
            SetButtonTransparency(reloadWebButton, alpha);
        }

        if (webCloseButton != null)
        {
            SetButtonTransparency(webCloseButton, alpha);
        }
    }

    // 辅助方法：设置单个按钮的透明度
    private void SetButtonTransparency(Button button, float alpha)
    {
        if (button.image != null)
        {
            Color color = button.image.color;
            color.a = alpha;
            button.image.color = color;
        }

        // 设置按钮文本
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            Color textColor = text.color;
            textColor.a = Mathf.Min(alpha + 0.3f, 1f); // 文本比背景稍明显
            text.color = textColor;
        }
    }

    private void Update()
    {
        if (webView != null)
        {
            if (Application.platform == RuntimePlatform.Android && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseWebsite();
            }
        }

        if (_useUnityInputField && _isWebInputFocused && Input.GetMouseButtonDown(0))
        {
            _lastInputTime = Time.time;

            if (webViewContainer != null && !RectTransformUtility.RectangleContainsScreenPoint(
                webViewContainer, Input.mousePosition, Camera.main))
            {
                if (!string.IsNullOrEmpty(webInputSyncField.text))
                {
                    messageText.text = webInputSyncField.text;
                    _lastSyncedText = webInputSyncField.text;
                    SyncToWebView();
                }

                if (webView != null && webView.WebView != null)
                {
                    webView.WebView.SetFocused(false);
                    _isWebInputFocused = false;
                    webInputSyncField.gameObject.SetActive(false);
                    BlockWebPageInput(false);
                }
            }
        }
    }

    private void _setupHardwareKeyboard()
    {
        _hardwareKeyboardListener = HardwareKeyboardListener.Instantiate();

        // 处理键盘按下事件
        _hardwareKeyboardListener.KeyDownReceived += (sender, eventArgs) => {
            if (_isWebInputFocused && webView != null && webView.WebView != null)
            {
                // 如果WebView实现了IWithKeyDownAndUp接口，使用该接口方法
                var webViewWithKeyEvents = webView.WebView as IWithKeyDownAndUp;
                if (webViewWithKeyEvents != null)
                {
                    webViewWithKeyEvents.KeyDown(eventArgs.Value, eventArgs.Modifiers);
                }
                else
                {
                    // 否则使用SendKey方法
                    webView.WebView.SendKey(eventArgs.Value);
                }
            }
        };

        // 处理键盘释放事件
        _hardwareKeyboardListener.KeyUpReceived += (sender, eventArgs) => {
            if (_isWebInputFocused && webView != null && webView.WebView != null)
            {
                // 如果WebView实现了IWithKeyDownAndUp接口，使用该接口方法
                var webViewWithKeyEvents = webView.WebView as IWithKeyDownAndUp;
                if (webViewWithKeyEvents != null)
                {
                    webViewWithKeyEvents.KeyUp(eventArgs.Value, eventArgs.Modifiers);
                }
            }
        };
    }

    private void ReloadWebView()
    {
        webView?.WebView?.Reload();
    }

    private void OnEnable()
    {
        if (webView != null && webView.WebView != null)
        {
            webView.WebView.FocusedInputFieldChanged += OnWebViewFocusedInputChanged;
        }
    }

    private void OnDisable()
    {
        if (webView != null && webView.WebView != null)
        {
            webView.WebView.FocusedInputFieldChanged -= OnWebViewFocusedInputChanged;
        }
    }

    // 转换网页换行符到Unity格式
    private string ConvertWebToUnityNewlines(string text)
    {
        // 网页使用\n，Unity的InputField通常使用\r\n
        return text.Replace("\n", "\r\n");
    }

    // 转换Unity换行符到网页格式
    private string ConvertUnityToWebNewlines(string text)
    {
        // 统一转换为网页使用的\n
        return text.Replace("\r\n", "\n").Replace("\r", "\n");
    }

    // 网页输入框焦点变化时的处理
    private void OnWebViewFocusedInputChanged(object sender, FocusedInputFieldChangedEventArgs e)
    {
        if (webView == null || webInputSyncField == null || messageText == null) return;

        webView.NativeOnScreenKeyboardEnabled = !_useUnityInputField;

        if (e.Type == FocusedInputFieldType.Text)
        {
            _isWebInputFocused = true;
            _keepSynchronizing = true; // 聚焦时开启持续同步

            if (_useUnityInputField)
            {
                webInputSyncField.gameObject.SetActive(true);

                // 聚焦时：从网页获取值，优先使用全局保存的值
                _isHandlingWebInput = true;
                webView.WebView.ExecuteJavaScript(@"
    var active = document.activeElement;
    try {
        if (active.tagName === 'INPUT' || active.tagName === 'TEXTAREA') {
            // 返回网页输入框当前值用于调试
            JSON.stringify({
                webValue: window.savedWebInputValue || active.dataset.savedValue || active.value,
                elementId: active.id || '无ID',
                tagName: active.tagName
            });
        } else {
            JSON.stringify({webValue: '', elementId: '', tagName: ''});
        }
    } catch (e) {
        JSON.stringify({webValue: '', elementId: '', tagName: '', error: e.message});
    }", (value) => {
                    try
                    {
                        string jsonValue = value?.ToString() ?? "{}";
                        if (jsonValue.Trim() == "") jsonValue = "{}";

                        var webData = JsonUtility.FromJson<WebInputData>(jsonValue);
                        string currentWebValue = webData.webValue ?? "";

                        // 转换网页换行符为Unity格式
                        string convertedValue = ConvertWebToUnityNewlines(currentWebValue);

                        string oldMessageText = messageText.text;
                        messageText.text = convertedValue;
                        webInputSyncField.text = messageText.text;
                        _lastSyncedText = messageText.text;

                        Debug.Log($"[输入框聚焦] 网页输入框内容更新 - 元素: {webData.tagName} (ID: {webData.elementId}) " +
                                  $"| 网页值: '{currentWebValue}' " +
                                  $"| 转换后值: '{convertedValue}' " +
                                  $"| MessageText旧值: '{oldMessageText}' " +
                                  $"| MessageText新值: '{messageText.text}'");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"解析网页输入数据失败: {ex.Message}\n原始JSON: {value}");
                    }

                    webInputSyncField.ActivateInputField();
                    _isHandlingWebInput = false;

                    // 强制同步一次确保值正确
                    SyncToWebView();
                    StartCoroutine(KeepWebInputSynced());
                });

                BlockWebPageInput(false);
            }
        }
        else
        {
            // 失去焦点时：不停止同步，继续保持同步状态
            _isWebInputFocused = false;
            // 保留_keepSynchronizing为true，继续同步

            if (_useUnityInputField)
            {
                string oldMessageText = messageText.text;
                messageText.text = webInputSyncField.text;
                _lastSyncedText = webInputSyncField.text;

                Debug.Log($"[输入框失去焦点] MessageText更新 - 旧值: '{oldMessageText}' 新值: '{messageText.text}'");
                SyncToWebView(); // 立即同步一次

                // 失去焦点后隐藏输入框，但继续同步
                webInputSyncField.gameObject.SetActive(false);
                BlockWebPageInput(false);
            }
        }
    }

    private IEnumerator DelayedSyncToWebView(float delay)
    {
        yield return new WaitForSeconds(delay);
        SyncToWebView();
    }

    private IEnumerator KeepWebInputSynced()
    {
        // 持续同步直到手动停止（下一次点击网页输入框会重置此状态）
        while (_keepSynchronizing && webView != null && webView.WebView != null)
        {
            if (messageText.text != _lastSyncedText)
            {
                _lastSyncedText = messageText.text;
                SyncToWebView();
            }
            // 调整同步频率，平衡性能和实时性
            yield return new WaitForSeconds(0.1f);
        }
    }

    private void SyncToWebView()
    {
        if (webView == null || webView.WebView == null)
            return;

        try
        {
            // 转换Unity换行符为网页格式，并进行转义
            string webFriendlyText = ConvertUnityToWebNewlines(messageText.text);
            string escapedText = webFriendlyText
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")  // 确保换行符正确转义
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");

            // 先获取当前网页输入框的值用于调试
            webView.WebView.ExecuteJavaScript(@"
        var active = document.activeElement;
        if (active.tagName === 'INPUT' || active.tagName === 'TEXTAREA') {
            active.value;
        } else {
            // 即使没有焦点，也尝试找到最后一个活动的输入元素
            window.lastActiveInput ? window.lastActiveInput.value : '';
        }", (currentWebValue) => {
                string webValueBeforeSync = currentWebValue?.ToString() ?? "";
                // 修复：用括号包裹条件表达式
                Debug.Log($"[同步到网页前] 输入框焦点状态: {(_isWebInputFocused ? "聚焦" : "未聚焦")} " +
                          $"| 网页当前值: '{webValueBeforeSync}' " +
                          $"| 准备同步的值(原始): '{messageText.text}' " +
                          $"| 准备同步的值(转换后): '{webFriendlyText}'");

                // 执行同步操作，记录最后一个活动的输入元素
                string jsScript = $@"
            (function() {{
                try {{
                    // 尝试获取当前活动元素或最后一个已知的输入元素
                    var activeElement = document.activeElement;
                    if (!(activeElement && (activeElement.tagName === 'INPUT' || activeElement.tagName === 'TEXTAREA'))) {{
                        activeElement = window.lastActiveInput;
                    }}
                    
                    if (activeElement && (activeElement.tagName === 'INPUT' || activeElement.tagName === 'TEXTAREA')) {{
                        // 记录此元素作为最后一个活动输入元素
                        window.lastActiveInput = activeElement;
                        
                        var oldValue = activeElement.value;
                        activeElement.value = ""{escapedText}"";
                        
                        // 触发必要事件
                        var events = ['input', 'change'];
                        events.forEach(function(eventName) {{
                            var event = new Event(eventName, {{
                                bubbles: true,
                                cancelable: true,
                                view: window
                            }});
                            activeElement.dispatchEvent(event);
                        }});
                        
                        activeElement.dataset.savedValue = ""{escapedText}"";
                        window.savedWebInputValue = ""{escapedText}"";
                        
                        return JSON.stringify({{
                            success: true,
                            oldValue: oldValue,
                            newValue: activeElement.value,
                            tagName: activeElement.tagName,
                            id: activeElement.id || '无ID',
                            focused: document.activeElement === activeElement
                        }});
                    }}
                    return JSON.stringify({{
                        success: false,
                        reason: '未找到有效的输入元素'
                    }});
                }} catch (e) {{
                    return JSON.stringify({{
                        success: false,
                        error: e.message
                    }});
                }}
            }})();";

                webView.WebView.ExecuteJavaScript(jsScript, (result) => {
                    try
                    {
                        if (string.IsNullOrEmpty(result?.ToString()))
                        {
                            Debug.LogWarning("[同步结果] 同步失败，返回结果为空");
                            return;
                        }

                        var syncResult = JsonUtility.FromJson<SyncResult>(result.ToString());
                        if (syncResult.success)
                        {
                            // 修复：用括号包裹条件表达式
                            Debug.Log($"[同步成功] 焦点状态: {(syncResult.focused ? "聚焦" : "未聚焦")} " +
                                      $"| 元素: {syncResult.tagName} (ID: {syncResult.id}) " +
                                      $"| 旧值: '{syncResult.oldValue}' " +
                                      $"| 新值: '{syncResult.newValue}'");
                        }
                        else
                        {
                            Debug.LogWarning($"[同步失败] 原因: {syncResult.id ?? "未知错误"}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[解析同步结果失败] {ex.Message}\n原始返回值: {result}");
                    }
                });
            });
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[同步到网页时出错] {ex.Message} | MessageText值: '{messageText.text}'");
        }
    }

    // 阻止网页输入框接收输入
    private void BlockWebPageInput(bool block)
    {
        if (webView == null || webView.WebView == null) return;

        // 注入JavaScript禁用/启用所有输入元素
        string script = block ?
            @"var inputs = document.getElementsByTagName('input');
              var textareas = document.getElementsByTagName('textarea');
              for(var i = 0; i < inputs.length; i++) {
                  inputs[i].setAttribute('readonly', 'true');
                  inputs[i].style.pointerEvents = 'none';
              }
              for(var i = 0; i < textareas.length; i++) {
                  textareas[i].setAttribute('readonly', 'true');
                  textareas[i].style.pointerEvents = 'none';
              }" :
            @"var inputs = document.getElementsByTagName('input');
              var textareas = document.getElementsByTagName('textarea');
              for(var i = 0; i < inputs.length; i++) {
                  inputs[i].removeAttribute('readonly');
                  inputs[i].style.pointerEvents = 'auto';
              }
              for(var i = 0; i < textareas.length; i++) {
                  textareas[i].removeAttribute('readonly');
                  textareas[i].style.pointerEvents = 'auto';
              }";

        webView.WebView.ExecuteJavaScript(script);
    }

    // 同步输入框内容变化时更新到网页
    private void OnWebInputSyncChanged(string text)
    {
        // 仅在Windows平台且使用Unity输入框时处理同步
        if (!_useUnityInputField || _isHandlingWebInput || webView == null || webView.WebView == null || messageText == null)
        {
            return;
        }

        // 实时更新中间文本并添加调试日志
        string oldMessageText = messageText.text;
        messageText.text = text;

        Debug.Log($"[Unity输入框变化] MessageText更新 - 旧值: '{oldMessageText}' 新值: '{messageText.text}'");

        // 立即同步到网页，不等待协程
        if (_isWebInputFocused && text != _lastSyncedText)
        {
            _lastSyncedText = text;
            SyncToWebView();
        }
    }

    // 同步输入框结束编辑时
    private void OnWebInputSyncEndEdit(string text)
    {
        if (!_useUnityInputField || _isHandlingWebInput || webView == null || webView.WebView == null || messageText == null)
        {
            return;
        }

        messageText.text = text;
        string currentText = messageText.text;

        if (currentText != _lastSyncedText)
        {
            _lastSyncedText = currentText;
            SyncToWebView();
        }

        // 模拟网页输入框回车事件
        if (webView != null && webView.WebView != null)
        {
            var webViewWithKeyEvents = webView.WebView as IWithKeyDownAndUp;
            if (webViewWithKeyEvents != null)
            {
                webViewWithKeyEvents.KeyDown("Enter", KeyModifier.None);
                webViewWithKeyEvents.KeyUp("Enter", KeyModifier.None);
            }
        }

        // 不立即隐藏输入框，给同步留时间
        StartCoroutine(HideInputFieldAfterDelay(0.2f));
    }

    private IEnumerator HideInputFieldAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (webInputSyncField != null)
        {
            webInputSyncField.gameObject.SetActive(false);
        }
        _isWebInputFocused = false;
        BlockWebPageInput(false);
    }

    // 当Unity输入框失去焦点时
    private void OnWebInputSyncDeselected()
    {
        // 仅在Windows平台处理
        if (!_useUnityInputField || webInputSyncField == null || webInputSyncField.isFocused)
        {
            return;
        }

        // 在隐藏输入框前强制同步内容到网页
        if (_isWebInputFocused)
        {
            messageText.text = webInputSyncField.text;
            _lastSyncedText = webInputSyncField.text;
            SyncToWebView();
        }

        // 隐藏输入框但保留内容
        webInputSyncField.gameObject.SetActive(false);
        _isWebInputFocused = false;

        // 不模糊网页输入框，让网页自己管理焦点状态
        if (webView != null && webView.WebView != null)
        {
            BlockWebPageInput(false);
        }
    }


    private void OnDestroy()
    {
        CloseWebsite();

        // 清理键盘监听器
        if (_hardwareKeyboardListener != null)
        {
            _hardwareKeyboardListener.KeyDownReceived -= null;
            _hardwareKeyboardListener.KeyUpReceived -= null;
            Destroy(_hardwareKeyboardListener.gameObject);
            _hardwareKeyboardListener = null;
        }
    }

    // 以下为保持不变的原有方法...
    private void OnHistoryButtonClicked()
    {
        returnButton.gameObject.SetActive(true);
        panelBackgroundCanvas.alpha = 1;
        panelBackgroundCanvas.interactable = true;
        panelBackgroundCanvas.blocksRaycasts = true;
        askPanel.SetActive(false);
    }

    private void OnReturnButtonClicked()
    {
        returnButton.gameObject.SetActive(false);
        panelBackgroundCanvas.alpha = 0;
        panelBackgroundCanvas.interactable = false;
        panelBackgroundCanvas.blocksRaycasts = false;
        askPanel.SetActive(true);
    }

    private void OnMiniButtonClicked()
    {
        aiPanel.SetActive(true);
        ResetState();
    }

    private void OnCloseButtonClicked()
    {
        aiPanel.SetActive(false);
        ResetState();
    }

    private void OnMissionButtonClicked()
    {
        state = 1;
        conversationTimes++;
        UpdateUIState();
        wordsText.text = "点击右下角的\"目标\"按钮，你要做的事我为你列了个清单。";
    }

    private void OnStoryButtonClicked()
    {
        state = 2;
        conversationTimes++;
        UpdateUIState();
        wordsText.text = "剧情会随着完成任务目标的数量而展开，阿桂啊，多多加油吧！";
    }

    private void OnAIButtonClicked()
    {
        state = 3;
        conversationTimes++;
        
        isAwaitingResponseComplete = false;
        UpdateUIState();
        inputField.text = "";
        UpdateSendButtonState();

        if (chatManager != null)
        {
            chatManager.InitializeChat();
        }
    }

    private void HandleWaitingState(string message)
    {
        isWaitingForResponse = true;
        currentFullResponse = message;
        currentDisplayPosition = 0;
        isAwaitingResponseComplete = false;
        DisplayNextPartOfResponse();

        conversationButton.interactable = false;
        conversationButton.gameObject.SetActive(true);
        askPanel.SetActive(false);

        // 显示返回按钮
        if (conversationReturnButton != null)
            conversationReturnButton.gameObject.SetActive(true);
    }

    private void OnConversationButtonClicked()
    {
        if (state == 1 || state == 2)
        {
            state = 0;
            UpdateUIState();
            UpdateConversationText();
        }
        else if (state == 3)
        {
            if (isAwaitingResponseComplete)
            {
                isAwaitingResponseComplete = false;
                askPanel.SetActive(true);
                conversationButton.gameObject.SetActive(false);
                inputField.ActivateInputField();
            }
            else
            {
                // 修改：使用新的分段显示方法
                DisplayNextPartFromHistory();
            }
        }
        else if (state == 4)
        {
            // 新增：处理历史文本截断逻辑
            string remainingText = historyText.text.Substring(currentDisplayPosition);
            if (remainingText.Length > 0)
            {
                // 更新历史文本为剩余内容
                historyText.text = remainingText;
                currentDisplayPosition = 0;
                DisplayNextPartFromHistory();
            }
            else
            {
                state = 3;
                isAwaitingResponseComplete = true;
                UpdateUIState();
            }
        }
    }

    private void OnConversationReturnClicked()
    {
        // 隐藏AI面板
        aiPanel.SetActive(false);

        // 初始化所有状态
        FullResetState();
    }

    private void FullResetState()
    {
        // 关闭网页
        CloseWebsite();

        // 重置对话状态
        state = 0;
        conversationTimes = 0;
        currentFullResponse = "";
        currentDisplayPosition = 0;
        isAwaitingResponseComplete = false;
        isWaitingForResponse = false;

        // 清空输入框
        inputField.text = "";

        // 重置聊天管理器
        if (chatManager != null)
            chatManager.ClearConversation();

        // 重置UI状态
        UpdateUIState();
        UpdateSendButtonState();

        // 隐藏返回按钮
        if (conversationReturnButton != null)
            conversationReturnButton.gameObject.SetActive(false);
    }

    private void DisplayNextPartFromHistory()
    {
        string fullText = historyText.text;
        if (currentDisplayPosition >= fullText.Length)
        {
            isAwaitingResponseComplete = true;
            SetButtonState(buttonBack, true);
            SetButtonState(buttonWebsite, true);
            conversationButton.interactable = !isWaitingForResponse;
            return;
        }

        int endIndex = Mathf.Min(currentDisplayPosition + maxWordsPerDisplay, fullText.Length);
        wordsText.text = fullText.Substring(0, endIndex);
        currentDisplayPosition = endIndex;

        if (currentDisplayPosition < fullText.Length && !isWaitingForResponse)
        {
            conversationButton.interactable = true;
        }
        else if (currentDisplayPosition >= fullText.Length)
        {
            isAwaitingResponseComplete = true;
            SetButtonState(buttonBack, true);
            SetButtonState(buttonWebsite, true);
            conversationButton.interactable = !isWaitingForResponse;

            if (isWaitingForResponse)
            {
                conversationButton.gameObject.SetActive(false);
            }
        }
    }

    private void HandleNewAIResponse(string response)
    {
        isWaitingForResponse = false;
        currentFullResponse = response;
        // 新增：将完整回复存入historyText
        historyText.text = response;
        currentDisplayPosition = 0;
        isAwaitingResponseComplete = false;
        state = 4;
        UpdateUIState();
        // 修改：从historyText读取内容显示
        DisplayNextPartFromHistory();

        if (conversationReturnButton != null)
            conversationReturnButton.gameObject.SetActive(false);
    }

    private void OnSendButtonClicked()
    {
        if (!string.IsNullOrEmpty(inputField.text.Trim()) && chatManager != null)
        {
            askPanel.SetActive(false);
            conversationButton.gameObject.SetActive(true);
            state = 4;
            conversationButton.interactable = false;

            SetButtonState(buttonBack, false);
            SetButtonState(buttonWebsite, false);

            string userInput = inputField.text.Trim();
            inputField.text = "";
            UpdateSendButtonState();

            chatManager.userInputField.text = userInput;
            chatManager.OnSendButtonClicked();

            UpdateUIState();
        }
    }

    private void OnBackButtonClicked()
    {
        state = 0;
        isAwaitingResponseComplete = false;
        UpdateUIState();

        if (chatManager != null)
        {
            chatManager.ClearConversation();
        }
    }

    private void OnInputFieldChanged(string input)
    {
        UpdateSendButtonState();
    }

    private void UpdateUIState()
    {
        choosePanel.SetActive(true);

        switch (state)
        {
            case 0:
                GameDataManager.Instance.currentData.aiDialogCount++;

                conversationButton.interactable = false;
                chosenPanel.SetActive(true);
                conversationButton.gameObject.SetActive(true);
                askPanel.SetActive(false);
                SetPanelBackgroundVisible(false);
                UpdateConversationText();

                TaskManager.Instance.CheckAllTasks();
                break;
            case 1:
                chosenPanel.SetActive(false);
                conversationButton.interactable = true;
                conversationButton.gameObject.SetActive(true);
                askPanel.SetActive(false);
                SetPanelBackgroundVisible(false);
                break;
            case 2:
                chosenPanel.SetActive(false);
                conversationButton.interactable = true;
                conversationButton.gameObject.SetActive(true);
                askPanel.SetActive(false);
                SetPanelBackgroundVisible(false);
                break;
            case 3:
                chosenPanel.SetActive(false);
                conversationButton.gameObject.SetActive(isAwaitingResponseComplete);
                askPanel.SetActive(!isAwaitingResponseComplete);
                SetPanelBackgroundVisible(false);
                break;
            case 4:
                chosenPanel.SetActive(false);
                conversationButton.gameObject.SetActive(true);
                conversationButton.interactable = isAwaitingResponseComplete;
                askPanel.SetActive(false);
                SetPanelBackgroundVisible(false);
                break;
        }
    }

    private void SetPanelBackgroundVisible(bool visible)
    {
        panelBackgroundCanvas.alpha = visible ? 1 : 0;
        panelBackgroundCanvas.interactable = visible;
        panelBackgroundCanvas.blocksRaycasts = visible;
    }

    private void UpdateConversationText()
    {
        if (state == 0)
        {
            if (conversationTimes == 0)
            {
                // 明确指定使用UnityEngine命名空间下的Random类
                int randomIndex = UnityEngine.Random.Range(0, initialGreetings.Count);
                wordsText.text = initialGreetings[randomIndex];

                // 只在AI面板激活状态下播放音频（关闭时不播放）
                if (aiPanel.activeSelf && greetingClips != null && randomIndex < greetingClips.Length && greetingClips[randomIndex] != null)
                {
                    audioSource.PlayOneShot(greetingClips[randomIndex]);
                }
            }
            else
            {
                wordsText.text = "还有什么想问的吗？";
            }
        }
    }


    private void UpdateSendButtonState()
    {
        bool hasInput = !string.IsNullOrEmpty(inputField.text.Trim());
        buttonSend.interactable = hasInput;

        Color color = buttonSend.image.color;
        color.a = hasInput ? 255f / 255f : 122f / 255f;
        buttonSend.image.color = color;
    }

    private void SetButtonState(Button button, bool active)
    {
        button.interactable = active;

        // 只对非网页相关按钮修改透明度
        if (button != websiteBackButton && button != reloadWebButton)
        {
            Color color = button.image.color;
            color.a = active ? 255f / 255f : 122f / 255f;
            button.image.color = color;
        }
    }


    private void ResetState()
    {
        state = 0;
        conversationTimes = 0;
        currentFullResponse = "";
        currentDisplayPosition = 0;
        isAwaitingResponseComplete = false;
        UpdateUIState();

        // 确保返回按钮隐藏
        if (conversationReturnButton != null)
            conversationReturnButton.gameObject.SetActive(false);
    }


    private void DisplayNextPartOfResponse()
    {
        if (currentDisplayPosition >= currentFullResponse.Length)
        {
            isAwaitingResponseComplete = true;
            SetButtonState(buttonBack, true);
            SetButtonState(buttonWebsite, true);
            conversationButton.interactable = !isWaitingForResponse;
            return;
        }

        int endIndex = Mathf.Min(currentDisplayPosition + maxWordsPerDisplay, currentFullResponse.Length);
        wordsText.text = currentFullResponse.Substring(0, endIndex);
        currentDisplayPosition = endIndex;

        if (currentDisplayPosition < currentFullResponse.Length && !isWaitingForResponse)
        {
            conversationButton.interactable = true;
        }
        else if (currentDisplayPosition >= currentFullResponse.Length)
        {
            isAwaitingResponseComplete = true;
            SetButtonState(buttonBack, true);
            SetButtonState(buttonWebsite, true);
            conversationButton.interactable = !isWaitingForResponse;

            if (isWaitingForResponse)
            {
                conversationButton.gameObject.SetActive(false);
            }
        }
    }

    private void SimulateAIResponse()
    {
        string fullResponse = "朱金伦的回复示例：这里是模拟的AI回复内容。在实际应用中，这里会显示从DeepSeek API获取的最新回复。" +
                             "这段文字会被分段落显示，当内容超过设定的最大长度时，会被截断，" +
                             "点击对话按钮可以继续显示剩余内容，直到全部显示完毕。";
        // 存入historyText
        historyText.text = fullResponse;
        currentDisplayPosition = 0;
        isAwaitingResponseComplete = false;
        DisplayNextPartFromHistory();
    }

    private string GetLatestZhuJinlunMessage()
    {
        return currentFullResponse;
    }

    private void OpenWebsite()
    {
        if (webView != null) CloseWebsite();

        // WebGL平台下设置Unity容器ID（匹配你的模板中实际的容器ID）
#if UNITY_WEBGL && !UNITY_EDITOR
    Vuplex.WebView.WebGLWebView.SetUnityContainerElementId("tuanjie-container");
#endif

        if (webViewOverlay != null)
            webViewOverlay.SetActive(true);

        if (sidebarOpenButton != null)
            sidebarOpenButton.gameObject.SetActive(true);



        // 实例化 WebView
        webView = CanvasWebViewPrefab.Instantiate();
        webView.transform.SetParent(webViewContainer, false);
        webView.transform.localScale = Vector3.one;



        // 根据平台决定是否启用原生键盘
        webView.NativeOnScreenKeyboardEnabled = !_useUnityInputField;

        // 等待初始化完成后配置更多属性
        var initTask = webView.WaitUntilInitialized();
        initTask.ContinueWith(_ => {
            if (webView != null && webView.WebView != null)
            {
                webView.WebView.LoadUrl(targetUrl);
                webView.WebView.SetFocused(true);
                ConfigureChineseInputSupport();

                // 初始化跟踪最后一个活动输入元素的变量
                webView.WebView.ExecuteJavaScript("window.lastActiveInput = null;");

                // 监听输入元素聚焦事件，更新最后活动元素
                webView.WebView.ExecuteJavaScript(@"
                document.addEventListener('focusin', function(e) {
                    if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') {
                        window.lastActiveInput = e.target;
                    }
                });
            ");

                webView.WebView.FocusedInputFieldChanged += OnWebViewFocusedInputChanged;
            }
        }, TaskScheduler.FromCurrentSynchronizationContext());

        // 锁定 RectTransform 尺寸
        var rectTransform = webView.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = new Vector2(1334, 750);
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.pivot = Vector2.zero;
        }

        // 显示返回按钮和重载按钮
        websiteBackButton.gameObject.SetActive(true);
        if (reloadWebButton != null)
        {
            reloadWebButton.gameObject.SetActive(true);
        }
        webCloseButton.gameObject.SetActive(true);
    }

    private void ConfigureChineseInputSupport()
    {
        // 确保网页使用UTF-8编码
        webView.WebView.ExecuteJavaScript(@"
        document.characterSet = 'UTF-8';
        // 确保输入框支持中文输入
        var inputs = document.getElementsByTagName('input');
        for(var i = 0; i < inputs.length; i++) {
            inputs[i].setAttribute('lang', 'zh-CN');
            inputs[i].setAttribute('inputmode', 'text');
        }
        var textareas = document.getElementsByTagName('textarea');
        for(var i = 0; i < textareas.length; i++) {
            textareas[i].setAttribute('lang', 'zh-CN');
            textareas[i].setAttribute('inputmode', 'text');
        }
    ");

        webView.WebView.SetFocused(true);
    }

    private void ConfigureWebViewForPlatform()
    {
        if (webView == null) return;

        var rect = webViewContainer.rect;
        if (Application.platform == RuntimePlatform.Android)
        {
            var safeArea = Screen.safeArea;
            webView.Resolution = 1;
            webView.WebView.Resize((int)(safeArea.width), (int)(Screen.height - safeArea.y));
        }
        else if (Application.platform == RuntimePlatform.IPhonePlayer)
        {
            var safeArea = Screen.safeArea;
            webView.Resolution = 1;
            webView.WebView.Resize((int)safeArea.width, (int)safeArea.height);
        }
        else
        {
            float margin = 50;
            webView.WebView.Resize((int)(rect.width - margin * 2), (int)(rect.height - margin * 2));
        }
    }

    private async void GoBackInWebView()
    {
        if (webView?.WebView != null)
        {
            bool canGoBack = await webView.WebView.CanGoBack();
            if (canGoBack)
            {
                webView.WebView.GoBack();
            }
            else
            {
                CloseWebsite();
            }
        }
    }

    private void CloseWebsite()
    {

        if (webView != null)
        {
            webView.WebView.StopLoad();
            webView.WebView.FocusedInputFieldChanged -= OnWebViewFocusedInputChanged;
            Destroy(webView.gameObject);
            webView = null;
        }

        if (sidebarOpenButton != null)
            sidebarOpenButton.gameObject.SetActive(false);
        if (sidebarPanel != null)
            sidebarPanel.SetActive(false);

        // 隐藏网页输入同步框
        if (webInputSyncField != null)
        {
            webInputSyncField.gameObject.SetActive(false);
        }

        websiteBackButton.gameObject.SetActive(false);
        if (reloadWebButton != null)
            reloadWebButton.gameObject.SetActive(false);
        webCloseButton.gameObject.SetActive(false);
        if (webViewOverlay != null)
            webViewOverlay.SetActive(false);

    }

    private void OpenSidebar()
    {
        // 显示侧边栏面板，隐藏打开按钮
        if (sidebarPanel != null)
            sidebarPanel.SetActive(true);
        if (sidebarOpenButton != null)
            sidebarOpenButton.gameObject.SetActive(false);
    }

    private void CloseSidebar()
    {
        // 隐藏侧边栏面板，显示打开按钮
        if (sidebarPanel != null)
            sidebarPanel.SetActive(false);
        if (sidebarOpenButton != null)
            sidebarOpenButton.gameObject.SetActive(true);
    }

    public bool IsPanelBackgroundVisible()
    {
        // 通过CanvasGroup的alpha值判断是否可见（alpha=1表示可见，0表示不可见）
        return panelBackgroundCanvas != null && panelBackgroundCanvas.alpha >= 1f;
    }
}
