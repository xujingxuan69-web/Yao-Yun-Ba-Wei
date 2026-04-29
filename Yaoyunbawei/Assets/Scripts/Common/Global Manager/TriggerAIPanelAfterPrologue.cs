using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TriggerAIPanelAfterPrologue : MonoBehaviour
{
    public static TriggerAIPanelAfterPrologue Instance;

    // 最大等待帧数（约10秒，按60帧/秒计算）
    private const int MAX_WAIT_FRAMES = 1000;
    // 检查间隔（每帧检查）
    private const int CHECK_INTERVAL_FRAMES = 1;

    private void Awake()
    {
        // 确保单例唯一
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 确保对象在场景切换后依然存在
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void OnPrologueFinished()
    {
        // 启动协程等待ConversationController实例和Panel_Background激活
        StartCoroutine(WaitForRequiredComponents());
    }

    private IEnumerator WaitForRequiredComponents()
    {
        int waitFrames = 0;
        bool isConversationReady = false;

        // 循环等待直到两个条件都满足或超时
        while (!(isConversationReady))
        {
            // 检查ConversationController实例
            if (ConversationController.Instance != null)
            {
                isConversationReady = true;
            }

            // 每隔指定帧数检查一次
            for (int i = 0; i < CHECK_INTERVAL_FRAMES; i++)
            {
                yield return null; // 等待一帧
            }
        }

        // 所有条件满足后触发AI面板
        if (ConversationController.Instance != null)
        {
            Debug.Log("按下");
            ConversationController.Instance.TriggerAIPanel();
        }
    }
}