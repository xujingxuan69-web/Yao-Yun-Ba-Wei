using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.UI;

public class SettingController : MonoBehaviour
{
    public Button loadButton;
    public Button settingButton;

    private static string settingSceneName = "Setting";
    private static string previousScene = "";
    private static Scene originalSourceScene; // 记录最初的源场景实例
    private static EventSystem currentEventSystem;
    private static string originalSceneBeforeSetting = "";

    private static Texture2D _preSettingScreenshot;
    public static Texture2D PreSettingScreenshot => _preSettingScreenshot;

    void Start()
    {
        previousScene = SceneManager.GetActiveScene().name;
        originalSourceScene = SceneManager.GetActiveScene();
        CheckAndCreateEventSystem(originalSourceScene);

        if (loadButton != null)
        {
            loadButton.onClick.AddListener(OnLoadButtonClick);
        }
        if (settingButton != null)
        {
            settingButton.onClick.AddListener(OnSettingButtonClick);
        }
    }

    void OnLoadButtonClick()
    {
        PlayerPrefs.SetString("SelectedToggle", "Load");
        PlayerPrefs.Save();
        SceneManager.LoadScene(settingSceneName, LoadSceneMode.Single);
    }

    void OnSettingButtonClick()
    {
        Debug.Log("点击了设置按钮");
        originalSceneBeforeSetting = SceneManager.GetActiveScene().name;
        PlayerPrefs.SetString("SelectedToggle", "Setting");
        PlayerPrefs.Save();

        // 在切换到设置场景前截图
        _preSettingScreenshot = CaptureCurrentSceneScreenshot();

        // 统一使用添加场景模式加载设置界面
        StartCoroutine(LoadSceneAdditively(settingSceneName));
    }

    public static string GetOriginalSceneBeforeSetting()
    {
        // 如果没有记录则返回之前的场景变量
        return string.IsNullOrEmpty(originalSceneBeforeSetting) ? previousScene : originalSceneBeforeSetting;
    }

    private IEnumerator CaptureScreenshotCoroutine()
    {
        yield return new WaitForEndOfFrame();

        Texture2D screenCapture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        screenCapture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        screenCapture.Apply();

        _preSettingScreenshot = screenCapture;
    }

    private Texture2D CaptureCurrentSceneScreenshot()
    {
        // 等待一帧确保UI状态正确
        StartCoroutine(CaptureScreenshotCoroutine());
        return _preSettingScreenshot;
    }

    public static IEnumerator ReturnToPreviousScene()
    {
        Debug.Log("开始执行 ReturnToPreviousScene 方法");

        // 1. 先获取目标场景
        Scene targetScene = SceneManager.GetSceneByName(previousScene);

        // 2. 确保目标场景有EventSystem
        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            // 如果目标场景未加载，先加载并确保有EventSystem
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(previousScene, LoadSceneMode.Single);
            while (!loadOp.isDone)
                yield return null;

            targetScene = SceneManager.GetActiveScene();
            CheckAndCreateEventSystem(targetScene); // 先为目标场景创建EventSystem
        }
        else
        {
            // 如果目标场景已加载，先激活并创建EventSystem
            SceneManager.SetActiveScene(targetScene);
            CheckAndCreateEventSystem(targetScene); // 先为目标场景创建EventSystem
        }

        // 3. 再卸载叠加的设置场景
        Scene settingScene = SceneManager.GetSceneByName(settingSceneName);
        if (settingScene.IsValid() && settingScene.isLoaded)
        {
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(settingScene);
            while (!unloadOp.isDone)
                yield return null;
        }

        Debug.Log($"已返回场景: {previousScene} 并确保EventSystem可用");
    }

    private IEnumerator LoadSceneAdditively(string sceneName)
    {
        Debug.Log($"开始异步加载场景: {sceneName}");
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        loadOperation.allowSceneActivation = false;

        while (loadOperation.progress < 0.9f)
        {
            yield return null;
        }

        loadOperation.allowSceneActivation = true;
        while (!loadOperation.isDone)
        {
            yield return null;
        }

        Debug.Log($"场景 {sceneName} 加载完成");

        Scene newScene = SceneManager.GetSceneByName(sceneName);
        if (newScene.IsValid())
        {
            SceneManager.SetActiveScene(newScene);
            Debug.Log($"已将 {sceneName} 设置为活动场景");

            // 确保新场景有EventSystem
            yield return new WaitForEndOfFrame();
            CheckAndCreateEventSystem(newScene);

            // 销毁原场景的EventSystem
            currentEventSystem = FindEventSystemInScene(originalSourceScene);
            if (currentEventSystem != null)
            {
                Destroy(currentEventSystem.gameObject);
                Debug.Log("已销毁源场景的 EventSystem");
            }
        }
        else
        {
            Debug.LogError($"场景 {sceneName} 无效，无法设置为活动场景");
        }
    }

    public static string GetPreviousScene()
    {
        return previousScene;
    }

    public static void CheckAndCreateEventSystem(Scene scene)
    {
        EventSystem eventSystem = FindEventSystemInScene(scene);
        if (eventSystem == null)
        {
            Debug.Log($"场景 {scene.name} 中未找到 EventSystem，开始创建");
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystem = eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();
            SceneManager.MoveGameObjectToScene(eventSystemGO, scene);
            Debug.Log($"已为场景 {scene.name} 创建并添加 EventSystem");
        }
        else
        {
            if (!eventSystem.isActiveAndEnabled)
            {
                eventSystem.gameObject.SetActive(true);
                Debug.Log($"已激活场景 {scene.name} 的 EventSystem");
            }
            currentEventSystem = eventSystem;
        }
    }

    private static EventSystem FindEventSystemInScene(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject rootObject in rootObjects)
        {
            EventSystem eventSystem = rootObject.GetComponentInChildren<EventSystem>();
            if (eventSystem != null)
            {
                return eventSystem;
            }
        }
        return null;
    }

}