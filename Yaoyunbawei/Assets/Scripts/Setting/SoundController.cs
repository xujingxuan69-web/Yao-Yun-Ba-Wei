using UnityEngine;
using UnityEngine.UI;

public class SoundController : MonoBehaviour
{
    [SerializeField] private Scrollbar volumeScrollbar;  // 音量滑动条
    [SerializeField] private Text volumeText;           // 显示音量的文本

    public const string PLAYER_PREFS_VOLUME_KEY = "SoundVolume"; // 存储音量的键名

    private void Start()
    {
        // 初始化滑动条和文本
        InitializeVolumeControls();

        // 绑定滑动条值变化事件
        volumeScrollbar.onValueChanged.AddListener(OnVolumeChanged);
    }

    private void InitializeVolumeControls()
    {
        float savedVolume = PlayerPrefs.GetFloat(PLAYER_PREFS_VOLUME_KEY, 1f);
        volumeScrollbar.value = savedVolume;
        UpdateVolumeText((int)(savedVolume * 100));

        // 修改：通过MusicManager设置音量
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetVolume(savedVolume);
        }
    }

    private void OnVolumeChanged(float value)
    {
        int volumePercent = (int)(value * 100);
        UpdateVolumeText(volumePercent);

        // 修改：通过MusicManager设置音量
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetVolume(value);
        }

        // 移除：AudioListener.volume = value;
        SaveVolume(value);
    }

    private void UpdateVolumeText(int volumePercent)
    {
        if (volumeText != null)
        {
            volumeText.text = volumePercent.ToString();
        }
    }

    private void SaveVolume(float volume)
    {
        // 使用PlayerPrefs保存音量值
        PlayerPrefs.SetFloat(PLAYER_PREFS_VOLUME_KEY, volume);
        PlayerPrefs.Save(); // 立即保存，确保退出游戏前已保存
    }
}