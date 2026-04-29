using System.Collections.Generic;

[System.Serializable]
public class DeepSeekRequest
{
    public List<Message> messages = new List<Message>();
    public string model = "deepseek-chat";
    public int frequency_penalty = 0;
    public int max_tokens = 2048;
    public int presence_penalty = 0;
    public float temperature = 1;
    public float top_p = 1;
    public bool stream = false;
}