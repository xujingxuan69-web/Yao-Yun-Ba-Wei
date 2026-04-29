using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayMenu : MonoBehaviour
{
    [SerializeField] private Button playButton;


    /// <summary>
    /// 点击Play按钮跳转至Store1场景并初始化数据
    /// </summary>
    public void OnPlayButtonClick()
    {
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.InitializeData();
        }
    }


    private void Start()
    {
        // 确保按钮已赋值并绑定点击事件
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayButtonClick);
        }
        else
        {
            Debug.LogError("请在Inspector中为PlayMenu组件设置PlayButton引用");
        }
    }
}
