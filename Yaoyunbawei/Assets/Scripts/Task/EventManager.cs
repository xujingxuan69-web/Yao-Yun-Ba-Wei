using System;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance;

    private Dictionary<string, Action> eventDict = new Dictionary<string, Action>();

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void AddListener(string eventName, Action action)
    {
        if (eventDict.ContainsKey(eventName))
            eventDict[eventName] += action;
        else
            eventDict[eventName] = action;
    }

    public void RemoveListener(string eventName, Action action)
    {
        if (eventDict.ContainsKey(eventName))
        {
            eventDict[eventName] -= action;
            if (eventDict[eventName] == null)
                eventDict.Remove(eventName);
        }
    }

    public void TriggerEvent(string eventName)
    {
        if (eventDict.TryGetValue(eventName, out var action))
            action?.Invoke();
    }
}