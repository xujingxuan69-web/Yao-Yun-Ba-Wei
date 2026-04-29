using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // 添加UI命名空间引用

public class Switch : MonoBehaviour
{
    private void Start()
    {
        // 给按钮添加点击事件监听
        GetComponent<Button>().onClick.AddListener(SwitchScene);
    }

    private void SwitchScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        // 判断当前场景并切换
        if (currentScene == "Store1")
        {
            SceneManager.LoadScene("Store2");
        }
        else if (currentScene == "Store2")
        {
            SceneManager.LoadScene("Store1");
        }
    }
}