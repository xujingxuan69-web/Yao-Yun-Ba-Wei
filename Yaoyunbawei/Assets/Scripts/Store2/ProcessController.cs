using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using System.Text;

public class ProcessController : MonoBehaviour
{
    [SerializeField] private Button processButton;
    [SerializeField] private GameObject processPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button processConfirmButton;

    [SerializeField] private Transform resourceGrid;
    [SerializeField] private Transform processGrid;
    [SerializeField] private GameObject resourcePrefab;
    [SerializeField] private GameObject processPrefab;

    [SerializeField] private BookController bookController;

    [SerializeField] private Scrollbar resourceScrollbar;
    [SerializeField] private Scrollbar processScrollbar;

    private int selectedResourceId = -1;
    private int selectedProcessId = -1;
    private List<GameObject> spawnedProcessButtons = new List<GameObject>();

    private void Start()
    {
        processPanel.SetActive(false);
        closeButton.onClick.AddListener(HideProcessPanel);
        processConfirmButton.onClick.AddListener(ConfirmProcess);

        if (processButton != null)
        {
            processButton.onClick.AddListener(ShowProcessPanel);
        }
        else
        {
            Debug.LogError("ProcessButton 未在 Inspector 中赋值，请检查！");
        }

        if (bookController == null)
        {
            bookController = FindObjectOfType<BookController>();
        }

        RefreshResourceList();
    }

    private void ShowProcessPanel()
    {
        processPanel.SetActive(true);
        selectedResourceId = -1;
        selectedProcessId = -1;
        RefreshResourceList();
        RefreshProcessList();

        if (resourceScrollbar != null)
            resourceScrollbar.value = 1;
        if (processScrollbar != null)
            processScrollbar.value = 1;
    }

    private void RefreshResourceList()
    {
        foreach (Transform child in resourceGrid) Destroy(child.gameObject);

        var data = GameDataManager.Instance.currentData;
        foreach (var kvp in data.unlockResourceList)
        {
            int id = kvp.Key;
            int count = kvp.Value;
            if (count <= 0) continue;

            GameObject resource = Instantiate(resourcePrefab, resourceGrid);
            var cardData = bookController.GetCardData("Resource", id);

            Image resourceImage = resource.transform.Find("Card Image/Image").GetComponent<Image>();
            if (resourceImage != null)
            {
                resourceImage.sprite = LoadResourceSprite(id);
            }

            SetText(resource, "Card Name", cardData.name);
            SetText(resource, "Card Short", cardData.shortDesc);
            SetText(resource, "Count Panel/Count", count.ToString());
            SetText(resource, "Cost Panel/Cost", $"{bookController.GetResourceBuyPrice(id)}");

            int resourceId = id;
            resource.GetComponent<Button>().onClick.AddListener(() =>
            {
                Debug.Log($"选中原料ID: {resourceId}");
                SelectResource(resourceId);
            });
        }
    }

    private void SelectResource(int id)
    {
        selectedResourceId = id;
        selectedProcessId = -1;
        RefreshProcessList();
        HighlightSelectedResourceCard(id);
    }

    private void RefreshProcessList()
    {

        foreach (var btn in spawnedProcessButtons)
        {
            Destroy(btn);
        }
        spawnedProcessButtons.Clear();

        if (processGrid == null)
        {
            Debug.LogError("processGrid为空，请检查Inspector赋值");
            return;
        }

        if (selectedResourceId == -1)
        {
            return;
        }

        List<(int id, string name, int cost, string processValue)> processes = LoadProcessesByResourceId(selectedResourceId);

        if (processes.Count == 0)
        {
            return;
        }

        foreach (var p in processes)
        {
            if (processPrefab == null)
            {
                Debug.LogError("processPrefab为空，请检查Inspector赋值");
                continue;
            }

            GameObject process = Instantiate(processPrefab, processGrid);
            if (process == null)
            {
                Debug.LogError("实例化processPrefab失败");
                continue;
            }

            spawnedProcessButtons.Add(process);

            // 设置文本
            SetText(process, "Button/Text (Legacy)", p.name);
            SetText(process, "Process Value", $"￥{p.processValue}");


            Button processButton = process.transform.Find("Button")?.GetComponent<Button>();
            if (processButton == null)
            {
                Debug.LogWarning("处理手段预制件的子节点Button中未找到Button组件");
                continue; 
            }

            // 绑定点击事件
            int processId = p.id;
            processButton.onClick.AddListener(() =>
            {
                Debug.Log($"选中处理手段ID: {processId}");
                selectedProcessId = processId;
                HighlightSelectedProcessButton(processId);
            });
        }
    }


    private void HighlightSelectedProcessButton(int selectedId)
    {
        for (int i = 0; i < spawnedProcessButtons.Count; i++)
        {
            var process = spawnedProcessButtons[i];
            if (process == null) continue; // 新增：跳过空对象

            var btn = process.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic.color = (i == selectedId) ? Color.gray : Color.white;
            }
        }
    }

    private void HighlightSelectedResourceCard(int selectedId)
    {
        foreach (Transform child in resourceGrid)
        {
            var btn = child.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic.color = child.name.Contains(selectedId.ToString()) ? Color.gray : Color.white;
            }
        }
    }

    private List<(int id, string name, int cost, string processValue)> LoadProcessesByResourceId(int resourceId)
    {
        List<(int id, string name, int cost, string processValue)> processes = new List<(int, string, int, string)>();
        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/Process/Process");

        if (csv == null)
        {
            Debug.LogError("没有发现Process.csv");
            return processes;
        }

        // 获取已解锁的工序列表
        var unlockedProcesses = GameDataManager.Instance.currentData.unlockProcessList;

        string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] parts = SplitCsvLine(lines[i]);

            if (parts.Length < 4)
            {
                continue;
            }

            if (!int.TryParse(parts[2], out int csvResourceId) || csvResourceId != resourceId)
                continue;

            if (int.TryParse(parts[0], out int id) && int.TryParse(parts[3], out int cost))
            {
                // 只添加已解锁的工序
                if (unlockedProcesses.Contains(id))
                {
                    processes.Add((id, parts[1], cost, parts[3]));
                }
            }
        }

        return processes;
    }

    private void ConfirmProcess()
    {
        if (selectedResourceId == -1 || selectedProcessId == -1)
        {
            return;
        }

        var data = GameDataManager.Instance.currentData;

        if (data.energy < 20)
        {
            Debug.LogWarning($"能量不足: {data.energy}");
            return;
        }

        if (!data.unlockResourceList.TryGetValue(selectedResourceId, out int count) || count <= 0)
        {
            Debug.LogWarning("原料数量不足");
            return;
        }

        var yaocaiData = GetYaocaiIdByResourceAndProcess(selectedResourceId, selectedProcessId);
        if (yaocaiData.id == -1)
        {
            Debug.LogWarning("未找到对应的药材数据");
            return;
        }

        
        
        if (!data.unlockYaocaiList.ContainsKey(yaocaiData.id))
            data.unlockYaocaiList[yaocaiData.id] = 0;
        data.unlockYaocaiList[yaocaiData.id] += data.unlockResourceList[selectedResourceId];
        data.unlockResourceList[selectedResourceId] = 0;

        var productionController = FindObjectOfType<ProductionController>();
        if (productionController != null)
        {
            productionController.LoadYaoCaiDataFromCsv(); // 直接调用缓存加载方法
        }
        Debug.Log($"解锁新药材,并且更新药材数量");


        data.energy -= 20;

        RefreshResourceList();
        RefreshProcessList();

        // 新增：处理完成后清空处理手段列表
        foreach (var btn in spawnedProcessButtons)
        {
            Destroy(btn);
        }
        spawnedProcessButtons.Clear();

        TaskManager.Instance.CheckAllTasks();
    }

    private void HideProcessPanel()
    {
        processPanel.SetActive(false);
        selectedResourceId = -1;
        selectedProcessId = -1;
        RefreshProcessList();
    }

    private Sprite LoadResourceSprite(int id)
    {
        Sprite sprite = Resources.Load<Sprite>($"Common/Csv/Resource/{id}");
        if (sprite == null)
            Debug.LogError($"未找到ID={id}的原料图片");
        return sprite;
    }

    private (int id, string name) GetYaocaiIdByResourceAndProcess(int resourceId, int processId)
    {
        TextAsset csv = Resources.Load<TextAsset>("Common/Csv/YaoCai/YaoCai");
        if (csv != null)
        {
            string[] lines = csv.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                string[] parts = SplitCsvLine(lines[i]);
                if (parts.Length >= 6
                    && int.TryParse(parts[4], out int csvResourceId) && csvResourceId == resourceId
                    && int.TryParse(parts[5], out int csvProcessId) && csvProcessId == processId)
                {
                    if (int.TryParse(parts[0], out int id))
                    {
                        return (id, parts[1]);
                    }
                }
            }
        }
        return (-1, "");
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

    private void SetText(GameObject parent, string path, string text)
    {
        if (parent == null) return; // 新增：父对象为空直接返回

        Text textComp = parent.transform.Find(path)?.GetComponent<Text>();
        if (textComp != null)
        {
            textComp.text = text;
        }
        else
        {
            Debug.LogWarning($"在{parent.name}中未找到路径为{path}的Text组件");
        }
    }
}