using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

public class GlobalManager: MonoBehaviour
{
    public static GlobalManager Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 关键：场景切换时不销毁
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public IEnumerator LoadSceneAndRestore(GameData loadedData)
    {
        if (string.IsNullOrEmpty(loadedData.lastActiveScene))
        {
            Debug.LogError("存档中未找到有效的场景名称！");
            yield break;
        }

        Debug.Log("正在切换场景");
        AsyncOperation op = SceneManager.LoadSceneAsync(loadedData.lastActiveScene, LoadSceneMode.Single);
        while (!op.isDone) yield return null;

        // 场景加载完成后，原PanelController已销毁，但此协程在GlobalManager中继续执行
        Debug.Log("正在恢复全局数据");
        GameDataManager.Instance.OverwriteData(loadedData);

        // 等待一帧确保场景物体初始化完成
        yield return new WaitForEndOfFrame();

        // 恢复场景物体状态
        var allInteractive = FindObjectsOfType<InteractiveObject>();
        foreach (var obj in allInteractive)
        {
            var data = SaveManager.Instance.GetSceneObjectData(obj.uniqueId);
            if (data != null)
                obj.ApplySceneObjectData(data);
        }

        var dataShow = FindObjectOfType<DataShow>();
        if (dataShow != null)
        {
            dataShow.enabled = false;
            dataShow.enabled = true;
        }
    }
}