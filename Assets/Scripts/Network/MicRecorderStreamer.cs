using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NativeWebSocket;
using System.IO;

public class MicRecorderStreamer : MonoBehaviour
{
    [Header("Recording WS")]
    public string wsUrl = "ws://192.168.1.100:8080/audio";
    public int sampleRate = 16000;
    public int channels = 1;

    private WebSocket ws;
    private bool wsReady = false;

    private Queue<byte[]> audioQueue = new Queue<byte[]>();

    void Awake()
    {
        var mic = FindObjectOfType<MicToDeepgram>();
        if (mic == null)
        {
            Debug.LogError("MicRecorderStreamer requires MicToDeepgram on same object");
            enabled = false;
            return;
        }

        audioQueue = mic.GetAudioQueue();
    }

    async void Start()
    {
        ws = new WebSocket(wsUrl);

        ws.OnOpen += () =>
        {
            wsReady = true;
            Debug.Log("Audio recording WS connected");
            StartCoroutine(SendAudioLoop());
        };

        ws.OnError += (e) => Debug.LogError("Audio WS error: " + e);
        ws.OnClose += (c) =>
        {
            wsReady = false;
            Debug.Log("Audio WS closed: " + c);
        };

        await ws.Connect();
    }

    void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        ws?.DispatchMessageQueue();
#endif
    }

    IEnumerator SendAudioLoop()
    {
        while (wsReady)
        {
            while (audioQueue.Count > 0)
            {
                byte[] pcm = audioQueue.Dequeue();
                byte[] payload = BuildPacket(pcm);
                Debug.Log($"Sending audio chunk: {pcm.Length} bytes");
                ws.Send(payload);
            }

            yield return null;
        }
    }

    byte[] BuildPacket(byte[] pcm)
    {
        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            bw.Write(pcm.Length);
            bw.Write(pcm);
            return ms.ToArray();
        }
    }

    async void OnDestroy()
    {
        if (ws != null)
        {
            try { await ws.Close(); } catch { }
            ws = null;
        }
    }
}
