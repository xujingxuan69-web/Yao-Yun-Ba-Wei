using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public class ChatManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private InputField userInputField;
    [SerializeField] private Button sendButton;

    [SerializeField] private ScrollRect chatScrollView;


    [SerializeField] private GameObject messagePrefab; // 新增：对话预制件
    [SerializeField] private RectTransform content; // 新增：Content的RectTransform

    [Header("API Settings")]
    [SerializeField] private string apiKey = "<DeepSeekApi>"; // 替换为你的API密钥
    [SerializeField] private string apiUrl = "https://api.deepseek.com/chat/completions";

    private readonly List<Message> conversationHistory = new List<Message>();

    private void Start()
    {
        // 添加系统消息初始化对话
        conversationHistory.Add(new Message { role = "system", content = "You are a helpful assistant" });

        // 绑定按钮点击事件
        sendButton.onClick.AddListener(OnSendButtonClicked);

        // 绑定输入框回车事件
        userInputField.onSubmit.AddListener(_ => OnSendButtonClicked());

        AppendToChatHistory("朱金伦", "你有什么想问的吗？");
    }

    public void OnSendButtonClicked()
    {
        string userMessage = userInputField.text.Trim();
        if (string.IsNullOrEmpty(userMessage)) return;

        // 添加用户消息到历史
        conversationHistory.Add(new Message { role = "user", content = userMessage });

        // 更新聊天显示
        AppendToChatHistory("你", userMessage);
        userInputField.text = "";
        userInputField.ActivateInputField(); // 保持输入框激活状态

        // 发送API请求
        StartCoroutine(SendChatRequest());
    }

    private IEnumerator SendChatRequest()
    {
        // 禁用UI防止多次发送
        userInputField.interactable = false;
        sendButton.interactable = false;

        // 创建请求数据
        DeepSeekRequest requestData = new DeepSeekRequest
        {
            messages = conversationHistory
        };

        string jsonData = JsonUtility.ToJson(requestData);
        byte[] rawData = Encoding.UTF8.GetBytes(jsonData);

        // 创建API请求
        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(rawData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            Debug.Log($"发送请求到: {apiUrl}");
            Debug.Log($"请求数据: {jsonData}");

            // 发送请求并等待
            yield return request.SendWebRequest();

            // 重新启用UI
            userInputField.interactable = true;
            sendButton.interactable = true;

            // 处理响应
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"API响应: {request.downloadHandler.text}");

                // 正确解析JSON响应
                DeepSeekResponse response = JsonUtility.FromJson<DeepSeekResponse>(request.downloadHandler.text);

                if (response.choices != null && response.choices.Count > 0)
                {
                    string assistantReply = response.choices[0].message.content;

                    // 添加AI回复到历史
                    conversationHistory.Add(new Message
                    {
                        role = "assistant",
                        content = assistantReply
                    });

                    // 更新聊天显示
                    AppendToChatHistory("朱金伦", assistantReply);
                }
                else
                {
                    Debug.LogError("响应中没有有效的选项");
                    AppendToChatHistory("朱金伦", "你问的问题真是稀奇，我没法解答。");
                }
            }
            else
            {
                Debug.LogError($"API请求失败: {request.error}\n{request.downloadHandler.text}");
                AppendToChatHistory("朱金伦", "今天真累啊，我的脑子也都转不动了。");
            }
        }
    }

    private void AppendToChatHistory(string displayName, string message)
    {
        // 实例化预制件
        GameObject msgObj = Instantiate(messagePrefab, content);

        // 获取Name和Words文本组件（假设预制件中存在名为"Name"和"Words"的Text组件）
        Text nameText = msgObj.transform.Find("Name").GetComponent<Text>();
        Text wordsText = msgObj.transform.Find("Words").GetComponent<Text>();

        // 设置内容
        nameText.text = displayName;
        wordsText.text = message;

        // 强制刷新布局
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        StartCoroutine(ScrollToBottom());
    }


    private IEnumerator ScrollToBottom()
    {
        // 等待一帧让UI更新
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();

        // 滚动到底部
        chatScrollView.verticalNormalizedPosition = 0f;
        LayoutRebuilder.ForceRebuildLayoutImmediate(chatScrollView.content);
    }
}