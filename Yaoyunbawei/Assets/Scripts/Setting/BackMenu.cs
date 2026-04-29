using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class BackMenu : MonoBehaviour
{
    // 在Inspector中分配Menu Toggle按钮
    public Toggle menuToggle;
    // 菜单场景名称
    public string menuSceneName = "Menu";

    void Start()
    {
        if (menuToggle != null)
        {
            menuToggle.onValueChanged.AddListener(OnMenuToggleValueChanged);
        }
        else
        {
            Debug.LogError("未分配Menu Toggle按钮，请在Inspector中设置menuToggle");
        }
    }

    private void OnMenuToggleValueChanged(bool isOn)
    {
        if (isOn && SceneManager.GetActiveScene().name == "Setting")
        {
            // 清理临时截图
            if (SettingController.PreSettingScreenshot != null)
            {
                Destroy(SettingController.PreSettingScreenshot);
            }

            // 只在选中菜单切换时执行
            DestroyGlobalManagers();
            SceneManager.LoadScene(menuSceneName);
        }
    }

    /// <summary>
    /// 销毁所有全局管理类实例
    /// </summary>
    private void DestroyGlobalManagers()
    {
        // 销毁GlobalManager
        GlobalManager[] globalManagers = FindObjectsOfType<GlobalManager>();
        foreach (var manager in globalManagers)
        {
            Destroy(manager.gameObject);
        }

        // 销毁GameDataManager
        GameDataManager[] dataManagers = FindObjectsOfType<GameDataManager>();
        foreach (var manager in dataManagers)
        {
            Destroy(manager.gameObject);
        }

        // 销毁StoryDataManager
        StoryDataManager[] storyManagers = FindObjectsOfType<StoryDataManager>();
        foreach (var manager in storyManagers)
        {
            Destroy(manager.gameObject);
        }

        // 销毁SaveManager
        SaveManager[] saveManagers = FindObjectsOfType<SaveManager>();
        foreach (var manager in saveManagers)
        {
            Destroy(manager.gameObject);
        }

        Debug.Log("全局管理器已销毁，准备返回菜单");
    }
}