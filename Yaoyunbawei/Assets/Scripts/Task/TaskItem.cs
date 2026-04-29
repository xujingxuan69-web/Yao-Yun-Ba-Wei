using UnityEngine;
using UnityEngine.UI;

public class TaskItem : MonoBehaviour
{
    [SerializeField] private Text descriptionText;
    [SerializeField] private Text rewardText;
    [SerializeField] private Button claimButton;

    public int currentTaskId;

    public void Init(TaskData data, System.Action<int> onClaim)
    {
        currentTaskId = data.taskId;
        descriptionText.text = data.description;
        rewardText.text = $"奖励{data.rewardDesc}";

        UpdateButtonState(data.state);

        // 清除旧监听，避免重复绑定
        claimButton.onClick.RemoveAllListeners();
        claimButton.onClick.AddListener(() => onClaim?.Invoke(currentTaskId));
    }

    private void UpdateButtonState(TaskState state)
    {
        switch (state)
        {
            case TaskState.Uncompleted:
                claimButton.interactable = false;
                claimButton.image.color = Color.gray;
                claimButton.GetComponentInChildren<Text>().text = "未完成";
                break;
            case TaskState.Completed:
                claimButton.interactable = true;
                claimButton.image.color = Color.white;
                claimButton.GetComponentInChildren<Text>().text = "领取奖励";
                break;
            case TaskState.Claimed:
                claimButton.interactable = false;
                claimButton.image.color = Color.gray;
                claimButton.GetComponentInChildren<Text>().text = "已领取";
                break;
        }
    }
}