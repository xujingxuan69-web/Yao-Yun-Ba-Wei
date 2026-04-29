using UnityEngine;
using UnityEngine.UI;

public class QuitController : MonoBehaviour
{
    public Button quitButton; // 在Inspector中关联退出按钮

    void Start()
    {
        // 检查按钮是否已设置
        if (quitButton != null)
        {
            // 为按钮的点击事件添加监听器
            quitButton.onClick.AddListener(QuitGame);
        }
        else
        {
            Debug.LogError("未设置退出按钮！请在Inspector中关联quitButton。");
        }
    }

    // 退出游戏的方法
    void QuitGame()
    {
#if UNITY_EDITOR
            // 在编辑器中，使用UnityEditor.EditorApplication.isPlaying退出播放模式
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}