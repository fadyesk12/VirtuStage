using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NativeWebSocket;

public class MicToDeepgram : MonoBehaviour
{
    [Header("Deepgram Config")]
    [SerializeField] private string apiKey = "dg_your_api_key_here";
    [SerializeField] private string encoding = "linear16";
    [SerializeField] private int sampleRate = 16000;
    [SerializeField] private int channels = 1;
    [SerializeField] private float realtimeResolution = 0.02f;

    private WebSocket ws;
    private AudioClip micClip;
    private string micDevice;
    private int lastSamplePosition;
    private bool wsReady = false;

    private Queue<byte[]> audioQueue = new Queue<byte[]>();
    private Queue<byte[]> recordingQueue = new Queue<byte[]>();
    private void Start()
    {
        initializeDeepgramConnection();
    }
    private void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        ws?.DispatchMessageQueue();
#endif
    }

    public async void initializeDeepgramConnection()
    {
        Application.runInBackground = true;

        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("No microphone detected!");
            return;
        }
        micDevice = Microphone.devices[0];
        micClip = Microphone.Start(micDevice, true, 1, sampleRate);
        while (Microphone.GetPosition(micDevice) <= 0) await System.Threading.Tasks.Task.Yield();

        string url = $"wss://api.deepgram.com/v1/listen?encoding={encoding}&sample_rate={sampleRate}&channels={channels}&model=nova-3";
        var headers = new Dictionary<string, string>
        {
            { "Authorization", $"Token {apiKey}" },
            { "Content-Type", "application/octet-stream" }
        };

        ws = new WebSocket(url, headers);

        ws.OnOpen += () =>
        {
            wsReady = true;
            Debug.Log("Successfully opened streaming connection");
            StartCoroutine(SendAudioLoop());
        };

        ws.OnMessage += async (bytes) =>
        {
            string msg = Encoding.UTF8.GetString(bytes);
            string transcript = ExtractTranscript(msg);

            if (!string.IsNullOrEmpty(transcript))
            {
                Debug.Log("User said: " + transcript);
                OpenAIChatbot chatbot = FindObjectOfType<OpenAIChatbot>();
                string chatbotResponse = await chatbot.SendMessageToChatbot(transcript);
                Debug.Log($"{chatbotResponse}");
                await FindObjectOfType<ElevenLabsTTS>().Speak(chatbotResponse);
            }
        };

        ws.OnError += (err) => Debug.LogError("WS Error: " + err);
        ws.OnClose += (code) => { wsReady = false; Debug.Log("WS Closed: " + code); };

        await ws.Connect();
    }
    private string ExtractTranscript(string json)
    {
        if (json.Contains("\"transcript\""))
        {
            int idx = json.IndexOf("\"transcript\"");
            int start = json.IndexOf(":", idx) + 2;
            int end = json.IndexOf("\"", start);
            return json.Substring(start, end - start);
        }
        return null;
    }

    private IEnumerator SendAudioLoop()
    {
        Debug.Log("Ready to stream data");
        while (wsReady)
        {
            CaptureAudioChunk();
            while (audioQueue.Count > 0)
            {
                var chunk = audioQueue.Dequeue();
                ws.Send(chunk);
            }
            yield return new WaitForSeconds(realtimeResolution);
        }
    }

    private void CaptureAudioChunk()
    {
        if (!Microphone.IsRecording(micDevice)) return;

        int pos = Microphone.GetPosition(micDevice);
        if (pos < lastSamplePosition) lastSamplePosition = 0; // looped
        int sampleCount = pos - lastSamplePosition;
        if (sampleCount <= 0) return;

        float[] samples = new float[sampleCount * channels];
        micClip.GetData(samples, lastSamplePosition);
        lastSamplePosition = pos;

        byte[] pcm16 = FloatToPCM16(samples);
        audioQueue.Enqueue(pcm16);
        recordingQueue.Enqueue(pcm16);
    }

    private byte[] FloatToPCM16(float[] samples)
    {
        byte[] pcm16 = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float f = Mathf.Clamp(samples[i], -1.0f, 1.0f);
            short val = (short)(f * short.MaxValue);
            pcm16[i * 2] = (byte)(val & 0xFF);
            pcm16[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }
        return pcm16;
    }

    public Queue<byte[]> GetAudioQueue()
    {
        return recordingQueue;
    }


    private async void OnApplicationQuit()
    {
        await Cleanup();
    }

    private async void OnDestroy()
    {
        await Cleanup();
    }

    private async System.Threading.Tasks.Task Cleanup()
    {
        if (ws != null)
        {
            try
            {
                await ws.SendText("{\"type\": \"CloseStream\"}");
                await ws.Close();
            }
            catch { }
            ws = null;
        }
        if (Microphone.IsRecording(micDevice))
        {
            Microphone.End(micDevice);
        }
    }
    public void closeConnection()
    {
        ws?.Close();
    }
}