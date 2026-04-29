using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DeepSeekChoice
{
    public Message message;
}

[System.Serializable]
public class DeepSeekUsage
{
    public int prompt_tokens;
    public int completion_tokens;
    public int total_tokens;
}

[System.Serializable]
public class DeepSeekResponse
{
    public string id;
    public string @object;
    public int created;
    public string model;
    public List<DeepSeekChoice> choices;
    public DeepSeekUsage usage;
}