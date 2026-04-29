using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections; // 添加这一行，用于 IEnumerator

public class PlayController : MonoBehaviour // 确保继承 MonoBehaviour
{
    public Toggle playToggle;

    void Start()
    {
        if (playToggle != null)
        {
            playToggle.onValueChanged.AddListener(OnPlayToggleValueChanged);
        }
    }

    void OnPlayToggleValueChanged(bool isOn)
    {
        Debug.Log($"PlayToggle 值改变: {isOn}");
        if (isOn)
        {
            Debug.Log("开始返回源场景协程");
            StartCoroutine(SettingController.ReturnToPreviousScene());
        }
    }
}