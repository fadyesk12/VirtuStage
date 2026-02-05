using System;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class ChatRequest
{
    public string model = "gpt-4o-mini"; // cheaper, fast model
    public List<Message> messages;
}

[Serializable]
public class Message
{
    public string role;
    public string content;
}

[Serializable]
public class Choice
{
    public Message message;
}

[Serializable]
public class ChatResponse
{
    public Choice[] choices;
}

public class OpenAIChatbot : MonoBehaviour
{
    [Header("OpenAI Settings")]
    [SerializeField] private string openAIKey = "sk-your_openai_key_here";
    private const string ChatEndpoint = "https://api.openai.com/v1/chat/completions";

    // Conversation history
    private List<Message> conversationHistory = new List<Message>();
    private string job;
    void Start()
    {
        job = VRMenuController.SelectedJob;
        Debug.Log("Selected job in loaded scene: " + job);
        

        // Add a system prompt at start
        conversationHistory.Add(new Message
        {
            role = "system",
            content = "You are holding an interview with the user who is applying for the role of " + job + ". Ask about their education and past work experience."
        });
        Debug.Log(conversationHistory[0].content);
    }

    public async Task<string> SendMessageToChatbot(string userText)
    {
        // Add user's message to conversation history
        conversationHistory.Add(new Message { role = "user", content = userText });

        ChatRequest requestData = new ChatRequest
        {
            model = "gpt-4o-mini",
            messages = conversationHistory
        };

        string jsonBody = JsonUtility.ToJson(requestData, true);
        using (UnityWebRequest www = new UnityWebRequest(ChatEndpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            openAIKey = openAIKey.Trim();
            www.SetRequestHeader("Authorization", "Bearer " + openAIKey);

            var operation = www.SendWebRequest();
            while (!operation.isDone)
                await Task.Yield();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("OpenAI Error: " + www.error);
                return null;
            }

            ChatResponse response = JsonUtility.FromJson<ChatResponse>(www.downloadHandler.text);

            if (response.choices != null && response.choices.Length > 0)
            {
                string assistantReply = response.choices[0].message.content;
                // Add assistant reply to conversation history
                conversationHistory.Add(new Message { role = "assistant", content = assistantReply });
                return assistantReply;
            }

            return null;
        }
    }
}