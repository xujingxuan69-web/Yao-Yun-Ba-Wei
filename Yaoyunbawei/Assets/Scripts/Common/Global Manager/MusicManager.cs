using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// 可序列化的剧情音乐映射类（用于在Inspector中显示）
[System.Serializable]
public class StoryMusicPair
{
    [Tooltip("剧情ID（如\"0\"、\"1\"）")]
    public string storyId;
    [Tooltip("对应的音乐片段")]
    public AudioClip musicClip;
}

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("场景音乐配置")]
    public AudioClip menuMusic;
    public AudioClip storeMusic;

    [Header("剧情音乐配置")]
    [Tooltip("剧情ID与音乐的对应关系列表")]
    public List<StoryMusicPair> storyMusicPairs = new List<StoryMusicPair>();

    // 内部用字典存储，提高查找效率
    private Dictionary<string, AudioClip> storyMusicMap = new Dictionary<string, AudioClip>();
    private AudioSource audioSource;
    private string currentScene;
    private string currentStoryId;

    private float currentVolume = 1f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 确保不被场景切换销毁
            InitializeAudioSource();       // 初始化音频源
            InitializeStoryMusicMap();
            LoadSavedVolume();
        }
        else
        {
            Destroy(gameObject);
        }

        SceneManager.sceneLoaded -= OnSceneLoaded; // 避免重复注册
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void LoadSavedVolume()
    {
        // 使用ES3替代PlayerPrefs
        currentVolume = ES3.Load<float>(SoundController.PLAYER_PREFS_VOLUME_KEY, 1f);
        audioSource.volume = currentVolume;
    }

    public void SetVolume(float volume)
    {
        currentVolume = volume;
        audioSource.volume = volume;
        // 使用ES3保存
        ES3.Save(SoundController.PLAYER_PREFS_VOLUME_KEY, currentVolume);
    }

    // 从可编辑的列表构建字典
    private void InitializeStoryMusicMap()
    {
        storyMusicMap.Clear();
        foreach (var pair in storyMusicPairs)
        {
            if (!string.IsNullOrEmpty(pair.storyId) && pair.musicClip != null)
            {
                if (!storyMusicMap.ContainsKey(pair.storyId))
                {
                    storyMusicMap.Add(pair.storyId, pair.musicClip);
                }
                else
                {
                    Debug.LogWarning($"剧情ID {pair.storyId} 重复配置，已忽略后续条目");
                }
            }
        }
    }

    private void InitializeAudioSource()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.volume = currentVolume;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentScene = scene.name;
        currentStoryId = null;

        switch (currentScene)
        {
            case "Menu":
                PlaySceneMusic(menuMusic);
                break;
            case "Store1":
            case "Store2":
                PlaySceneMusic(storeMusic);
                break;
            case "Story":
                Invoke(nameof(TryPlayInitialStoryMusic), 0.1f);
                break;
            case "Setting":
                // 不切换音乐
                break;
        }
    }

    private void TryPlayInitialStoryMusic()
    {
        StoryManager storyManager = FindObjectOfType<StoryManager>();
        if (storyManager != null)
        {
            var storyIdField = storyManager.GetType().GetField("currentStoryId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (storyIdField != null)
            {
                string initialStoryId = storyIdField.GetValue(storyManager) as string;
                if (!string.IsNullOrEmpty(initialStoryId))
                {
                    PlayStoryMusic(initialStoryId);
                }
            }
        }
    }

    private void PlaySceneMusic(AudioClip targetClip)
    {
        if (audioSource == null || targetClip == null)
        {
            Debug.LogWarning("AudioSource未初始化或目标音频片段为空");
            return;
        }

        if (audioSource.clip != targetClip && targetClip != null)
        {
            audioSource.clip = targetClip;
            audioSource.Play();
        }
    }

    public void PlayStoryMusic(string storyId)
    {
        if (currentScene != "Story" || string.IsNullOrEmpty(storyId)) return;

        if (storyMusicMap.TryGetValue(storyId, out AudioClip targetClip))
        {
            currentStoryId = storyId;
            PlaySceneMusic(targetClip);
        }
        else
        {
            Debug.LogWarning($"剧情ID {storyId} 未配置对应的音乐");
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}