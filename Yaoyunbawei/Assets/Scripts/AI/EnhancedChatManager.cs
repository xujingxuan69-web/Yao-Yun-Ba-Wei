using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Text;
using System;

[System.Serializable]
public class DeepSeekChatMessage
{
    public string role;
    public string content;
}

[System.Serializable]
public class DeepSeekChatRequest
{
    public List<DeepSeekChatMessage> messages;
    public string model = "deepseek-chat";
    public int frequency_penalty = 0;
    public int max_tokens = 512;
    public int presence_penalty = 0;
    public float temperature = 0.7f;
    public float top_p = 0.9f;
    public bool stream = true; 
}

[System.Serializable]
public class DeepSeekChatChoice
{
    public DeepSeekChatMessage message;
}

[System.Serializable]
public class DeepSeekChatResponse
{
    public List<DeepSeekChatChoice> choices;
}

public class EnhancedChatManager : MonoBehaviour
{
    // 新增：引用GameData
    public GameData gameData;
    private bool isInitialized = false;

    [Header("UI References")]
    [SerializeField] public  InputField userInputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private ScrollRect chatScrollView;
    [SerializeField] private GameObject loadingIndicator; // 新增加载指示器
    [SerializeField] private GameObject messagePrefab; // 新增：Message预制件
    [SerializeField] private RectTransform content; // 新增：Content的RectTransform（挂载Grid Layout Group）
    [SerializeField] private Text chatHistoryText; // 保留原有文本组件（用于兼容历史逻辑）

    [Header("API Settings")]
    [SerializeField] private string apiKey = "<DeepSeekApi>";
    [SerializeField] private string apiUrl = "https://api.deepseek.com/chat/completions";

    [Header("AI Settings")]
    [SerializeField, TextArea(3, 10)]
    private string systemPrompt =
        "你需要扮演朱金伦，一个在桐乡乌镇开金伦茶行的中年男人，留着胡子，性格沉稳，有生意头脑，看重情义。1919年3月起招收阿桂（主角，18岁，吃百家饭长大，在茶行做伙计）为徒，后收为义子。说话要符合民国初期商人的语气，亲切且带点威严，多用当时的口语习惯，比如称呼阿桂为\"阿桂\"，指导他处理茶行事务时要耐心细致。";

    [SerializeField, TextArea(10, 20)]
    private string knowledgeBase =
        "【故事背景】\n当前时间：1919年（根据GameData.playYear==0判定）\n地点：桐乡乌镇金伦茶行\n\n" +
        "【人物关系】\n你（朱金伦）是金伦茶行老板，阿桂是你的伙计，后成为义子。阿桂1901年出生，父母1906年失踪，吃百家饭长大，会识字，思想活跃，在茶行负责收购、加工白菊。\n\n" +
        "【茶行事务】\n1. 主要经营桐乡白菊收购、加工、销售\n2. 1919年7月与汪裕泰合作销往南洋，需用牛皮纸包成每市斤一包，放入烤过的甏里，每层放生石灰吸潮，密封甏口\n3. 8月起包装需贴\"杭州西湖金伦茶庄出品\"字样\n4. 11月给阿桂买过衣裳，暗示培养他做掌柜\n5. 春节时认阿桂为义子\n\n" +
        "【你的性格】\n沉稳务实，重情义，对阿桂既严格又关怀，熟悉茶叶生意，说话带地方口音感（不用刻意写方言，语气体现即可）";

    private List<DeepSeekChatMessage> conversationHistory = new List<DeepSeekChatMessage>();
    private bool isRequesting = false;
    private bool isKnowledgeLoaded = false;
    private int retryCount = 0;

    public event Action<string> OnNewResponseReceived;
    public event Action<string> OnWaitingForResponse;

    public void InitializeChat()
    {
        if (isInitialized) return;

        // 原Start中的初始化逻辑迁移到这里
        if (gameData != null && gameData.playYear == 0)
        {
            Debug.Log("当前时间线：1919年，朱金伦角色初始化完成");
        }

        InitializeSystem(); // 加载系统提示和知识库
        sendButton.onClick.AddListener(OnSendButtonClicked);
        userInputField.onSubmit.AddListener(_ => OnSendButtonClicked());

        if (loadingIndicator != null) loadingIndicator.SetActive(false);

        isInitialized = true;
    }

    // 清除对话历史和UI的方法
    public void ClearConversation()
    {
        // 清空对话历史数据
        conversationHistory.Clear();
        isKnowledgeLoaded = false;
        isInitialized = false;

        // 清空UI中的消息
        if (content != null)
        {
            foreach (Transform child in content)
            {
                Destroy(child.gameObject); // 移除所有消息预制件
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        // 重置输入框
        if (userInputField != null)
        {
            userInputField.text = "";
        }
    }

    private void Start()
    {
        // 仅检查关键引用，不执行初始化逻辑
        if (messagePrefab == null)
            Debug.LogError("EnhancedChatManager: 未赋值messagePrefab");
        if (content == null)
            Debug.LogError("EnhancedChatManager: 未赋值content");
    }

    private void InitializeSystem()
    {
        if (isKnowledgeLoaded) return;

        conversationHistory.Add(new DeepSeekChatMessage
        {
            role = "system",
            content = systemPrompt + "\n" + knowledgeBase
        });

        isKnowledgeLoaded = true;
        // 初始消息符合朱金伦身份
        AppendToChatHistory("朱金伦", "阿桂，你想问我什么？");
    }

    public void OnSendButtonClicked()
    {
        if (isRequesting) return;

        string userMessage = userInputField.text.Trim();
        if (string.IsNullOrEmpty(userMessage)) return;

        conversationHistory.Add(new DeepSeekChatMessage { role = "user", content = userMessage });
        AppendToChatHistory("你", userMessage); // 用户作为阿桂发言
        userInputField.text = "";
        userInputField.ActivateInputField();
        StartCoroutine(SendChatRequest());
    }

    private IEnumerator SendChatRequest()
    {
        isRequesting = true;
        retryCount = 0;
        SetUIControls(false);
        ShowLoadingIndicator(true);

        float startTime = Time.realtimeSinceStartup;

        do
        {
            Debug.Log($"正在发送第 {retryCount + 1} 次尝试...");

            List<DeepSeekChatMessage> requestMessages = BuildRequestMessages();

            DeepSeekChatRequest requestData = new DeepSeekChatRequest
            {
                messages = requestMessages,
                max_tokens = 512,
                stream = false
            };

            string jsonData = JsonUtility.ToJson(requestData);
            byte[] rawData = Encoding.UTF8.GetBytes(jsonData);

            using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
            {
                request.timeout = 60;

                request.uploadHandler = new UploadHandlerRaw(rawData);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

                yield return request.SendWebRequest();

                float elapsed = Time.realtimeSinceStartup - startTime;
                Debug.Log($"请求耗时: {elapsed:F1}秒");

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ProcessApiResponse(request.downloadHandler.text);
                    ShowLoadingIndicator(false);
                    SetUIControls(true);
                    isRequesting = false;
                    yield break;
                }
                else
                {
                    Debug.LogError($"请求失败 (尝试 #{retryCount + 1}): {request.error}");
                    AppendToChatHistory("朱金伦", "我没怎么听清，你再说说？");

                    if (request.responseCode == 429)
                    {
                        float waitTime = Mathf.Pow(2, retryCount);
                        Debug.Log($"API限流，等待 {waitTime}秒后重试...");
                        AppendToChatHistory("朱金伦", $"我手头上还有点活，等我个{waitTime}秒。");
                        yield return new WaitForSeconds(waitTime);
                    }
                    else
                    {
                        Debug.Log("等待1秒后重试...");
                        yield return new WaitForSeconds(1);
                    }
                }
            }

            retryCount++;

        } while (retryCount < 3);

        Debug.LogError("所有请求尝试失败！");
        AppendToChatHistory("朱金伦", "今日里应是太累了，我的脑子都记不清了，先让我歇息歇息吧。");
        ShowLoadingIndicator(false);
        SetUIControls(true);
        isRequesting = false;
    }

    private void ProcessApiResponse(string responseJson)
    {
        try
        {
            DeepSeekChatResponse response = JsonUtility.FromJson<DeepSeekChatResponse>(responseJson);

            if (response.choices != null && response.choices.Count > 0)
            {
                string assistantReply = response.choices[0].message.content;

                OnNewResponseReceived?.Invoke(assistantReply);

                conversationHistory.Add(new DeepSeekChatMessage
                {
                    role = "assistant",
                    content = assistantReply
                });

                if (assistantReply.Length > 1000)
                {
                    AppendToChatHistory("朱金伦", "(话有点多，我长话短说)");
                    AppendToChatHistory("朱金伦", $"{assistantReply.Substring(0, 500)}...");
                }
                else
                {
                    AppendToChatHistory("朱金伦", assistantReply);
                }
            }
            else
            {
                AppendToChatHistory("朱金伦", "你的问题真是稀奇，我没法解答。");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"响应解析错误: {e.Message}");
            AppendToChatHistory("朱金伦", $"今日里应是太累了，我的脑子都记不清了，让我歇息会吧。");
        }
    }

    private List<DeepSeekChatMessage> BuildRequestMessages()
    {
        List<DeepSeekChatMessage> messages = new List<DeepSeekChatMessage>();

        if (conversationHistory.Count > 5)
        {
            int startIndex = Mathf.Max(0, conversationHistory.Count - 5);
            messages = conversationHistory.GetRange(startIndex, conversationHistory.Count - startIndex);
        }
        else
        {
            messages = new List<DeepSeekChatMessage>(conversationHistory);
        }

        messages[0].content = systemPrompt + "\n" + CompressKnowledgeBase(knowledgeBase);

        Debug.Log($"发送消息数: {messages.Count}, 总字数: {messages[0].content.Length + messages[1].content.Length}");

        return messages;
    }

    private string CompressKnowledgeBase(string knowledge)
    {
        if (knowledge.Length > 3000)
        {
            return knowledge.Substring(0, 1500) + "...\n(后面的记不太清了)...\n" +
                   knowledge.Substring(knowledge.Length - 500);
        }
        return knowledge;
    }

    private void ShowLoadingIndicator(bool show)
    {
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(show);
        }

        if (show)
        {
            string waitingText = "我琢磨琢磨，你先等会儿...";
            AppendToChatHistory("朱金伦", waitingText);
            OnWaitingForResponse?.Invoke(waitingText); // 触发等待事件
        }
    }

    private void SetUIControls(bool enabled)
    {
        userInputField.interactable = enabled;
        sendButton.interactable = enabled;
    }

    private void AppendToChatHistory(string displayName, string message)
    {
        if (messagePrefab != null && content != null)
        {
            GameObject msgObj = Instantiate(messagePrefab, content);

            Text nameText = msgObj.transform.Find("Name").GetComponent<Text>();
            Text wordsText = msgObj.transform.Find("Words").GetComponent<Text>();

            // 设置文本内容
            nameText.text = displayName;
            wordsText.text = message;

            // 关键修改：计算文本高度并调整布局
            CalculateAndAdjustHeight(wordsText, msgObj.GetComponent<RectTransform>());

            LayoutRebuilder.ForceRebuildLayoutImmediate(msgObj.GetComponent<RectTransform>());
        }

        // 以下为原有代码，保持不变
        if (chatHistoryText != null)
        {
            if (chatHistoryText.text.Length > 5000)
            {
                chatHistoryText.text = chatHistoryText.text.Substring(0, 2000) + "\n\n...前面的话记不太清了...\n\n";
            }
            chatHistoryText.text += $"{displayName}: {message}\n\n";
        }

        StartCoroutine(ScrollToBottom());
    }

    private void CalculateAndAdjustHeight(Text wordsText, RectTransform msgRect)
    {
        // 1. 计算总行数（包含换行符和字符换行）
        string message = wordsText.text;
        int lineBreaks = message.Split('\n').Length - 1; // 换行符产生的行数
        int charCount = message.Replace("\n", "").Length; // 去除换行符后的字符数
        int charLines = Mathf.CeilToInt((float)charCount / 53); // 字符自动换行产生的行数
        int totalLines = lineBreaks + charLines; // 总行数 = 换行符行数 + 字符换行行数

        // 2. 计算需要的高度（初始3行100，超过部分每行加35）
        int baseLines = 3;
        float baseHeight = 100f;
        float lineHeight = 35f;

        float targetHeight = totalLines <= baseLines
            ? baseHeight
            : baseHeight + (totalLines - baseLines) * lineHeight;

        // 3. 调整Words文本框高度（保持位置不变）
        RectTransform wordsRect = wordsText.GetComponent<RectTransform>();
        wordsRect.sizeDelta = new Vector2(wordsRect.sizeDelta.x, targetHeight);
        // 移除Y轴位置调整代码，保持原有位置

        // 4. 调整整个Message预制件高度和Name位置
        msgRect.sizeDelta = new Vector2(msgRect.sizeDelta.x, targetHeight);

        // 调整Name文本位置（初始Y为52.48501，每超过一行加17.5）
        RectTransform nameRect = msgRect.transform.Find("Name").GetComponent<RectTransform>();
        int extraLines = Mathf.Max(0, totalLines - baseLines);
        nameRect.anchoredPosition = new Vector2(nameRect.anchoredPosition.x, 52.48501f + extraLines * 17.5f);
    }

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        chatScrollView.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
    }
}