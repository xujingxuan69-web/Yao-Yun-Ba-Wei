using UnityEngine;
using System.Collections.Generic;
using System.IO;
using UnityEngine.SceneManagement;


public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;
    private Dictionary<string, SceneObjectData> sceneObjectDatas = new Dictionary<string, SceneObjectData>();

    private Dictionary<string, SceneObjectData> loadedSceneObjects = new Dictionary<string, SceneObjectData>();

    public string GetSaveFilePath(int slotIndex)
    {
        return Path.Combine(Application.persistentDataPath, $"save_slot_{slotIndex}");
    }


    public SceneObjectData GetSceneObjectData(string uniqueId)
    {
        // 从存档数据中查找对应实体的状态（需先加载存档到内存）
        if (loadedSceneObjects.TryGetValue(uniqueId, out var data))
            return data;
        return null;
    }


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public GameData GetCurrentGameData()
    {
        if (GameDataManager.Instance != null)
        {
            return GameDataManager.Instance.currentData;
        }
        return null;
    }

    public void RegisterInteractiveObject(InteractiveObject obj)
    {
        if (obj == null) return;
        var data = obj.GetSceneObjectData();
        if (!sceneObjectDatas.ContainsKey(data.uniqueId))
        {
            sceneObjectDatas.Add(data.uniqueId, data);
        }
    }

    public void UnregisterInteractiveObject(InteractiveObject obj)
    {
        if (obj == null) return;
        var data = obj.GetSceneObjectData();
        if (sceneObjectDatas.ContainsKey(data.uniqueId))
        {
            sceneObjectDatas.Remove(data.uniqueId);
        }
    }

    public PanelController.SaveInfo GetSaveInfo(int slotIndex)
    {
        var saveInfo = new PanelController.SaveInfo();
        string filePath = GetSaveFilePath(slotIndex);

        if (ES3.FileExists(filePath))
        {
            // 先加载完整的GameData对象
            var gameData = ES3.Load<GameData>("gameData", filePath);
            if (gameData != null)
            {
                saveInfo.exists = true;
                saveInfo.playTime = gameData.playTime;
                saveInfo.playMonth = gameData.playMonth;
                saveInfo.playDay = gameData.playDay;
                saveInfo.money = gameData.money;
            }
            else
            {
                saveInfo.exists = false;
            }
        }
        else
        {
            saveInfo.exists = false;
            saveInfo.playTime = 0;
            saveInfo.playMonth = 0;
            saveInfo.playDay = 0;
            saveInfo.money = 0;
        }
        return saveInfo;
    }

    public void Save(int slotIndex)
    {
        var saveData = new SaveData
        {
            sceneObjects = new List<SceneObjectData>(sceneObjectDatas.Values),
            saveTime = System.DateTime.Now.ToString()
        };

        string json = JsonUtility.ToJson(saveData);
        File.WriteAllText(GetSaveFilePath(slotIndex), json);
    }

    public bool Load(int slotIndex)
    {
        string filePath = GetSaveFilePath(slotIndex);
        if (!File.Exists(filePath)) return false;

        string json = File.ReadAllText(filePath);
        var saveData = JsonUtility.FromJson<SaveData>(json);

        // 获取场景中所有已注册的交互物体（通过SaveManager的字典缓存）
        foreach (var data in saveData.sceneObjects)
        {
            // 1. 优先从已注册的物体字典中查找（性能更优，适用于已加载的物体）
            if (sceneObjectDatas.TryGetValue(data.uniqueId, out var registeredData))
            {
                // 查找场景中实际存在的物体
                var interactiveObjects = FindObjectsOfType<InteractiveObject>();
                foreach (var obj in interactiveObjects)
                {
                    if (obj.uniqueId == data.uniqueId)
                    {
                        obj.ApplySceneObjectData(data);
                        break; // 找到匹配物体后退出内层循环
                    }
                }
            }
            else
            {
                // 2. 字典中未找到时，全局搜索场景中所有交互物体（适用于新加载的物体）
                var allInteractiveObjects = FindObjectsOfType<InteractiveObject>();
                foreach (var obj in allInteractiveObjects)
                {
                    if (obj.uniqueId == data.uniqueId)
                    {
                        obj.ApplySceneObjectData(data);
                        // 将未注册的物体补充注册到字典
                        RegisterInteractiveObject(obj);
                        break; // 找到匹配物体后退出内层循环
                    }
                }
            }
        }
        return true;
    }

    [System.Serializable]
    private class SaveData
    {
        public List<SceneObjectData> sceneObjects;
        public string saveTime;
        // 可补充全局数据字段（如游戏时间、金钱等）
        public float playTime;
        public int playMonth;
        public int playDay;
        public int money;
    }

    public void SaveGame(int slotIndex)
    {
        var data = GameDataManager.Instance.currentData;
        if (data == null) return;

        TaskManager.Instance.SaveTasksToGameData(data);
        data.lastActiveScene = SettingController.GetOriginalSceneBeforeSetting();
        data.playTime += Time.deltaTime;

        ES3.Save("gameData", data, GetSaveFilePath(slotIndex));
        Debug.Log($"ES3 保存成功: {GetSaveFilePath(slotIndex)}");
    }



    /// <summary>
    /// 从指定槽位加载游戏（补充文件读取逻辑）
    /// </summary>
    public bool LoadGame(int slotIndex)
    {
        string filePath = GetSaveFilePath(slotIndex);
        if (!ES3.FileExists(filePath)) return false;

        var loadedData = ES3.Load<GameData>("gameData", filePath);
        if (loadedData == null) return false;

        if (GlobalManager.Instance != null)
        {
            GlobalManager.Instance.StartCoroutine(
                GlobalManager.Instance.LoadSceneAndRestore(loadedData));
        }
        else
        {
            Debug.LogError("GlobalManager不存在，无法恢复存档");
            return false;
        }

        return true;
    }

    public void SaveSceneObjects(int slotIndex)
    {
        var interactiveObjects = FindObjectsOfType<InteractiveObject>();
        var sceneData = new Dictionary<string, SceneObjectData>();

        foreach (var obj in interactiveObjects)
        {
            sceneData[obj.uniqueId] = obj.GetSceneObjectData();
        }

        ES3.Save("sceneObjects", sceneData, GetSaveFilePath(slotIndex));
    }

    public bool LoadSceneObjects(int slotIndex)
    {
        string filePath = GetSaveFilePath(slotIndex);
        if (!ES3.FileExists(filePath)) return false;

        var sceneData = ES3.Load<Dictionary<string, SceneObjectData>>(
            "sceneObjects", filePath, new Dictionary<string, SceneObjectData>());

        var interactiveObjects = FindObjectsOfType<InteractiveObject>();
        foreach (var obj in interactiveObjects)
        {
            if (sceneData.TryGetValue(obj.uniqueId, out var data))
            {
                obj.ApplySceneObjectData(data);
            }
        }
        return true;
    }

    private void OnSceneLoadedAfterLoad(Scene scene, LoadSceneMode mode)
    {
        SettingController.CheckAndCreateEventSystem(scene);
        SceneManager.sceneLoaded -= OnSceneLoadedAfterLoad;
    }
}