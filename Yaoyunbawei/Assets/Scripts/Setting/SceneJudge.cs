using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneJudge : MonoBehaviour
{
    public Toggle playToggle;
    public Toggle saveToggle;
    public Toggle loadToggle;
    public Toggle settingToggle;

    private string menuSceneName = "Menu";
    private PanelController panelController;
    // 缓存PlayerPrefs的键，避免字符串重复创建
    private const string SelectedToggleKey = "SelectedToggle";

    void Awake()
    {
        // 提前获取PanelController（Awake比Start早执行）
        panelController = FindObjectOfType<PanelController>(true);

        // 提前设置Toggle交互性（无需等待帧）
        SetToggleInteractable(playToggle, true);
        SetToggleInteractable(saveToggle, true);
        SetToggleInteractable(loadToggle, true);
        SetToggleInteractable(settingToggle, true);
    }

    IEnumerator Start()
    {

        if (panelController == null)
        {
            Debug.LogError("未找到PanelController组件！");
            yield break;
        }

        // 减少字符串操作，直接获取所需数据
        string sourceScene = SettingController.GetPreviousScene();
        string selectedToggle = PlayerPrefs.GetString(SelectedToggleKey, "");

        // 简化场景判断逻辑
        if (sourceScene == menuSceneName)
        {
            if (playToggle != null) playToggle.interactable = false;
            if (saveToggle != null) saveToggle.interactable = false;
        }

        // 优化switch逻辑，减少分支判断
        if (selectedToggle == "Load")
        {
            SetToggleState(loadToggle, true);
        }
        else if (selectedToggle == "Setting")
        {
            SetToggleState(settingToggle, true);
        }
        else if (!string.IsNullOrEmpty(selectedToggle))
        {
            PlayerPrefs.DeleteKey(SelectedToggleKey);
        }
    }

    private void SetToggleState(Toggle toggle, bool state)
    {
        if (toggle == null)
        {
            Debug.LogWarning("Toggle引用为空，无法设置状态");
            return;
        }

        toggle.isOn = state;

        if (panelController == null) return; // 提前退出，减少判断层级

        if (toggle == saveToggle)
            panelController.ShowSavePanel(state);
        else if (toggle == settingToggle)
            panelController.ShowSettingPanel(state);
    }

    private void SetToggleInteractable(Toggle toggle, bool interactable)
    {
        if (toggle == null)
        {
            Debug.LogWarning("Toggle引用为空，无法设置交互性");
            return;
        }
        toggle.interactable = interactable;
    }
}