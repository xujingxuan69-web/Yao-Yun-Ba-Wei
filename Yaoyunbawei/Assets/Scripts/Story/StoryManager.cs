using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[Serializable]
public class StoryLine
{
    public int Cur;              // 当前行索引
    public string Next;          // 下一行索引（支持null）
    public int Direction;        // 0-旁白/1-左角色/2-右角色
    public string Left;          // 左角色显示状态（0-隐藏/1-显示/null-不变）
    public string Right;         // 右角色显示状态（0-隐藏/1-显示/null-不变）
    public string LName;         // 左角色名称
    public string RName;         // 右角色名称
    public string Bg;            // 背景图名称
    public string Conversation;  // 对话内容
}

/// <summary>
/// 剧情场景管理器，负责剧情显示和流程控制
/// </summary>
public class StoryManager : MonoBehaviour
{
    

    [Header("UI组件引用")]
    public Image background;
    public Image leftCharacter;
    public Image rightCharacter;
    public Image namePanel;
    public Text nameText;
    public Button conversationButton; // 对话按钮（点击进入下一行）
    public Text conversationText;     // 对话文本
    public Button skipButton;         // 跳过按钮

    [Header("配置参数")]
    public float textSpeed = 0.05f;   // 打字速度
    private int maxConversationLength = 50; // 对话最大字数
    private bool isInteractable = true;    // 按钮交互冷却
    private const float interactCooldown = 0.1f; // 点击间隔

    [Header("剧情状态")]
    private List<StoryLine> currentStoryLines = new List<StoryLine>();
    private StoryLine currentLine;
    private string currentStoryId;    // 当前剧情ID
    private bool isTyping = false;

    // 角色显示状态颜色
    private Color normalColor = new Color(1f, 1f, 1f, 0.7f);   // 非说话状态
    private Color highlightColor = new Color(1f, 1f, 1f, 1f); // 说话状态

   

    private void Start()
    {
        // 初始化按钮事件
        conversationButton.onClick.AddListener(OnConversationClick);
        skipButton.onClick.AddListener(SkipCurrentStory);

        // 从剧情数据管理器获取第一个待触发剧情
        InitializeFirstStory();
    }

    /// <summary>
    /// 初始化第一个剧情
    /// </summary>
    private void InitializeFirstStory()
    {
        currentStoryId = StoryDataManager.Instance?.GetNextStory();
        if (string.IsNullOrEmpty(currentStoryId))
        {
            // 没有剧情可显示，返回主场景
            ReturnToStore();
            return;
        }

        // 加载并显示当前剧情
        StartCoroutine(LoadStoryFile(currentStoryId));
    }

    /// <summary>
    /// 加载剧情文件（CSV）
    /// </summary>
    private IEnumerator LoadStoryFile(string storyId)
    {
        // 从Resources加载剧情文件
        TextAsset csvFile = Resources.Load<TextAsset>($"Story/Story List/{storyId}");
        if (csvFile == null)
        {
            Debug.LogError($"未找到剧情文件：Story/Story List/{storyId}");
            LoadNextStory(); // 跳过错误剧情，加载下一个
            yield break;
        }

        // 解析CSV数据
        ParseCsvData(csvFile.text);

        // 查找起始行（Cur=0）
        currentLine = currentStoryLines.Find(line => line.Cur == 0);
        if (currentLine == null)
        {
            Debug.LogError($"剧情 [{storyId}] 缺少起始行（Cur=0）");
            LoadNextStory(); // 跳过错误剧情，加载下一个
            yield break;
        }

        // 显示第一行剧情
        ShowCurrentLine();
        yield return null;
    }

    /// <summary>
    /// 解析CSV数据为剧情行列表
    /// </summary>
    private void ParseCsvData(string csvText)
    {
        currentStoryLines.Clear();
        string[] lines = csvText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        // 跳过标题行（第0行），从第1行开始解析
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = ParseCsvLine(lines[i]); // 处理含逗号的字段
            if (parts.Length < 9) continue;

            StoryLine line = new StoryLine();
            int.TryParse(parts[0], out line.Cur);
            line.Next = parts[1].Trim().ToLower();
            int.TryParse(parts[2], out line.Direction);
            line.Left = parts[3].Trim().ToLower();
            line.Right = parts[4].Trim().ToLower();
            line.LName = parts[5].Trim();
            line.RName = parts[6].Trim();
            line.Bg = parts[7].Trim().ToLower();
            line.Conversation = parts[8].Trim();

            // 限制对话字数
            if (line.Conversation.Length > maxConversationLength)
                line.Conversation = line.Conversation.Substring(0, maxConversationLength);

            currentStoryLines.Add(line);
        }
    }

    /// <summary>
    /// 解析CSV行（支持引号包裹的逗号）
    /// </summary>
    private string[] ParseCsvLine(string line)
    {
        List<string> parts = new List<string>();
        bool inQuotes = false;
        string currentPart = "";

        foreach (char c in line)
        {
            if (c == '"')
                inQuotes = !inQuotes;
            else if (c == ',' && !inQuotes)
            {
                parts.Add(currentPart);
                currentPart = "";
            }
            else
                currentPart += c;
        }
        parts.Add(currentPart);
        return parts.ToArray();
    }

    /// <summary>
    /// 显示当前剧情行
    /// </summary>
    private void ShowCurrentLine()
    {
        if (currentLine == null) return;

        // 1. 更新背景图
        UpdateBackground(currentLine.Bg);

        // 2. 重置角色高亮
        SetCharacterHighlight(leftCharacter, false);
        SetCharacterHighlight(rightCharacter, false);

        // 3. 更新角色显示/隐藏
        UpdateCharacterVisibility(leftCharacter, currentLine.Left, currentLine.LName, isRight: false);
        UpdateCharacterVisibility(rightCharacter, currentLine.Right, currentLine.RName, isRight: true);

        // 4. 处理对话方向（显示名称和高亮）
        UpdateDialogDirection(currentLine.Direction);

        // 5. 显示对话内容（带打字机效果）
        StartCoroutine(TypeDialogText(currentLine.Conversation));
    }

    /// <summary>
    /// 更新背景图
    /// </summary>
    private void UpdateBackground(string bgName)
    {
        if (string.IsNullOrEmpty(bgName) || bgName == "null") return;

        string bgPath = $"Story/Character/{currentStoryId}_{bgName}";
        Sprite bgSprite = Resources.Load<Sprite>(bgPath);
        if (bgSprite != null)
        {
            background.sprite = bgSprite;
            background.preserveAspect = true;
        }
    }

    /// <summary>
    /// 更新角色显示状态
    /// </summary>
    private void UpdateCharacterVisibility(Image character, string visibility, string name, bool isRight)
    {
        if (string.IsNullOrEmpty(visibility) || visibility == "null") return;

        if (visibility == "1")
        {
            // 尝试加载角色图片
            string spritePath = $"Story/Character/{currentStoryId}_{name}";
            Sprite characterSprite = Resources.Load<Sprite>(spritePath);

            if (characterSprite != null)
            {
                character.sprite = characterSprite;
                character.gameObject.SetActive(true);
                // 右侧角色水平翻转
                character.rectTransform.localScale = isRight ? new Vector3(-1, 1, 1) : new Vector3(1, 1, 1);
            }
            else
            {
                character.gameObject.SetActive(false); // 图片不存在则隐藏
            }
        }
        else if (visibility == "0")
        {
            character.gameObject.SetActive(false); // 强制隐藏
        }
    }

    /// <summary>
    /// 处理对话方向（旁白/左角色/右角色）
    /// </summary>
    private void UpdateDialogDirection(int direction)
    {
        switch (direction)
        {
            case 0: // 旁白
                namePanel.gameObject.SetActive(false);
                break;
            case 1: // 左角色说话
                namePanel.gameObject.SetActive(true);
                nameText.text = currentLine.LName;
                SetCharacterHighlight(leftCharacter, true);
                break;
            case 2: // 右角色说话
                namePanel.gameObject.SetActive(true);
                nameText.text = currentLine.RName;
                SetCharacterHighlight(rightCharacter, true);
                break;
        }
    }

    /// <summary>
    /// 设置角色高亮状态
    /// </summary>
    private void SetCharacterHighlight(Image character, bool highlight)
    {
        if (character.gameObject.activeSelf)
            character.color = highlight ? highlightColor : normalColor;
    }

    /// <summary>
    /// 打字机效果显示对话
    /// </summary>
    private IEnumerator TypeDialogText(string text)
    {
        isTyping = true;
        conversationText.text = "";

        // 清除可能存在的旧协程，防止文本叠加
        StopCoroutine("TypeDialogText");

        foreach (char c in text.ToCharArray())
        {
            // 如果在打字过程中被中断（已设置为完全显示），则退出协程
            if (!isTyping)
            {
                conversationText.text = text;
                yield break;
            }
            conversationText.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
        isTyping = false;
    }

    /// <summary>
    /// 对话按钮点击事件（进入下一行）
    /// </summary>
    private void OnConversationClick()
    {
        if (!isInteractable) return;
        StartCoroutine(ButtonCooldown());

        if (isTyping)
        {
            // 快速显示全部文本
            isTyping = false; // 标记为已完成打字
            conversationText.text = "" + currentLine.Conversation;
            return;
        }

        // 检查当前行是否结束
        if (currentLine.Next == "null" || string.IsNullOrEmpty(currentLine.Next))
        {
            // 当前剧情结束，标记为完成并加载下一个
            StoryDataManager.Instance?.MarkAsCompleted(currentStoryId);
            LoadNextStory();
        }
        else
        {
            // 加载下一行剧情
            int nextCur;
            if (int.TryParse(currentLine.Next, out nextCur))
            {
                currentLine = currentStoryLines.Find(line => line.Cur == nextCur);
                if (currentLine != null)
                {
                    ShowCurrentLine();
                }
                else
                {
                    // 下一行不存在，视为剧情结束
                    StoryDataManager.Instance?.MarkAsCompleted(currentStoryId);
                    LoadNextStory();
                }
            }
            else
            {
                // Next格式错误，视为剧情结束
                StoryDataManager.Instance?.MarkAsCompleted(currentStoryId);
                LoadNextStory();
            }
        }
    }


    /// <summary>
    /// 按钮冷却（防止快速点击）
    /// </summary>
    private IEnumerator ButtonCooldown()
    {
        isInteractable = false;
        yield return new WaitForSeconds(interactCooldown);
        isInteractable = true;
    }

    /// <summary>
    /// 加载下一个剧情（在当前Story场景中）
    /// </summary>
    private void LoadNextStory()
    {
        // 重置当前剧情的UI状态
        ResetStoryUI();

        // 如果有当前剧情ID，先设置月份（针对自动完成的情况）
        if (!string.IsNullOrEmpty(currentStoryId))
        {
            SetPlayMonthByStoryId(currentStoryId);
        }

        // 获取下一个剧情ID
        string nextStoryId = StoryDataManager.Instance?.GetNextStory();
        if (!string.IsNullOrEmpty(nextStoryId))
        {
            // 加载下一个剧情，直接更新当前剧情ID
            currentStoryId = nextStoryId;
            StartCoroutine(LoadStoryFile(currentStoryId));
        }
        else
        {
            // 没有更多剧情，返回商店
            ReturnToStore();
        }
    }

    /// <summary>
    /// 跳过当前剧情
    /// </summary>
    private void SkipCurrentStory()
    {
        // 将当前剧情标记为已完成
        StoryDataManager.Instance?.MarkAsCompleted(currentStoryId);
        // 设置对应的月份
        SetPlayMonthByStoryId(currentStoryId);
        // 直接加载下一个剧情
        LoadNextStory();
    }

    private void SetPlayMonthByStoryId(string storyId)
    {
        if (GameDataManager.Instance == null || GameDataManager.Instance.currentData == null)
            return;

        // 根据剧情ID设置对应的月份
        switch (storyId)
        {
            case "1":
                GameDataManager.Instance.currentData.playMonth = 7;
                break;
            case "2":
                GameDataManager.Instance.currentData.playMonth = 8;
                break;
            case "3":
                GameDataManager.Instance.currentData.playMonth = 9;
                break;
            case "4":
                GameDataManager.Instance.currentData.playMonth = 11;
                break;
            case "5":
                GameDataManager.Instance.currentData.playMonth = 2;
                break;
                // 可以添加更多剧情ID对应的月份设置
        }
    }

    /// <summary>
    /// 重置剧情UI（为下一个剧情做准备）
    /// </summary>
    private void ResetStoryUI()
    {
        leftCharacter.gameObject.SetActive(false);
        rightCharacter.gameObject.SetActive(false);
        namePanel.gameObject.SetActive(false);
        conversationText.text = "";
        currentStoryLines.Clear();
        currentLine = null;
        isTyping = false;
    }

    /// <summary>
    /// 返回Store1场景
    /// </summary>
    private void ReturnToStore()
    {
        ResetStoryUI();

        if (currentStoryId == "0")
        {
            TriggerAIPanelAfterPrologue.Instance.OnPrologueFinished();
        }

        SceneManager.LoadScene("Store1");
        
    }



    

    private void OnDestroy()
    {
        // 移除按钮监听（防止内存泄漏）
        conversationButton.onClick.RemoveListener(OnConversationClick);
        skipButton.onClick.RemoveListener(SkipCurrentStory);
    }
}
