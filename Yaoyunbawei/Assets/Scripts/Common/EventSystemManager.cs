using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class EventSystemManager : MonoBehaviour
{
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 通过比较判断当前加载的场景是否为激活场景
        if (scene.name == SceneManager.GetActiveScene().name)
        {
            // 查找当前激活场景中的 EventSystem 组件
            UnityEngine.EventSystems.EventSystem eventSystem = FindEventSystemInScene(scene);

            if (eventSystem == null)
            {
                GameObject eventSystemGO = new GameObject("EventSystem");

                // 添加真正的 Unity EventSystem 组件
                eventSystem = eventSystemGO.AddComponent<UnityEngine.EventSystems.EventSystem>();

                // 添加输入模块
                eventSystemGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

                // 将新创建的 EventSystem 移动到当前激活场景
                SceneManager.MoveGameObjectToScene(eventSystemGO, scene);
            }
        }
    }

    private UnityEngine.EventSystems.EventSystem FindEventSystemInScene(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();
        foreach (GameObject rootObject in rootObjects)
        {
            UnityEngine.EventSystems.EventSystem eventSystem = rootObject.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem != null)
            {
                return eventSystem;
            }
        }
        return null;
    }
}