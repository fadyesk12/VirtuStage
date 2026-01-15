using System;
using System.Text;
using UnityEngine;
using NativeWebSocket;
using System.Collections.Generic;
using System.Threading.Tasks;

public class ElevenLabsTTS : MonoBehaviour
{
    [Header("ElevenLabs")]
    [SerializeField] private string apiKey = "YOUR_ELEVENLABS_API_KEY";
    [SerializeField] private string voiceId = "21m00Tcm4TlvDq8ikWAM";

    private WebSocket ws;
    private AudioSource audioSource;

    private const int sampleRate = 16000;
    private const int channels = 1;

    private readonly Queue<float> sampleQueue = new Queue<float>();
    private readonly object queueLock = new object();

    private AudioClip streamingClip;
    private bool clipInitialized;

    [SerializeField] private bool verboseLogs = false;

    private const int minBufferedForStart = sampleRate / 5; // ~200ms

    // EOS & main-thread marshaling
    private volatile bool gotFinal = false;
    private volatile bool requestPlay = false;
    private volatile bool requestStop = false;

    // tiny grace so tails don’t get cut if there’s a zero chunk at the very end
    private volatile int tailSilenceFrames = 0;
    private const int tailSilenceFramesThreshold = 2; // ~2 audio callbacks

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;          // <-- do NOT loop; we stop explicitly
        audioSource.spatialBlend = 0f;     // 2D
        audioSource.volume = 1f;

        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
        System.Net.ServicePointManager.ServerCertificateValidationCallback = (_, __, ___, ____) => true;
    }

    private void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        ws?.DispatchMessageQueue();
#endif
        // act on flags ONLY on main thread
        if (requestPlay)
        {
            requestPlay = false;
            if (!audioSource.isPlaying) audioSource.Play();
        }
        if (requestStop)
        {
            requestStop = false;
            if (audioSource.isPlaying) audioSource.Stop();
        }
    }

    private void OnDestroy()
    {
        if (ws != null) { ws.Close(); ws = null; }
    }

    public async Task Speak(string message)
    {
        lock (queueLock) sampleQueue.Clear();
        gotFinal = false;
        tailSilenceFrames = 0;
        requestPlay = false;
        requestStop = false;

        EnsureStreamingClip();

        string url = $"wss://api.elevenlabs.io/v1/text-to-speech/{voiceId}/stream-input?output_format=pcm_16000&model_id=eleven_turbo_v2_5";
        var headers = new Dictionary<string, string> { { "xi-api-key", apiKey } };
        ws = new WebSocket(url, headers);

        ws.OnOpen += async () =>
        {
            if (verboseLogs) Debug.Log("WebSocket Open");

            await ws.SendText(JsonUtility.ToJson(new StartMessage
            {
                text = " ",
                voice_settings = new VoiceSettings { speed = 1f, stability = 0.5f, similarity_boost = 0.8f },
                xi_api_key = apiKey
            }));

            await ws.SendText(JsonUtility.ToJson(new ChunkMessage
            {
                text = message,
                try_trigger_generation = true
            }));

            await ws.SendText(JsonUtility.ToJson(new EndMessage { text = "" }));
        };

        ws.OnMessage += (bytes) =>
        {
            var msg = Encoding.UTF8.GetString(bytes);
            if (!msg.StartsWith("{")) return;
            if (verboseLogs) Debug.Log(msg);

            var resp = JsonUtility.FromJson<AudioResponse>(msg);

            if (!string.IsNullOrEmpty(resp.audio))
            {
                var payload = Convert.FromBase64String(resp.audio);
                var samples = DecodeBest(payload);
                lock (queueLock) { for (int i = 0; i < samples.Length; i++) sampleQueue.Enqueue(samples[i]); }

                // Only ask main thread to start once buffer is ready
                if (GetBufferedCount() >= minBufferedForStart) requestPlay = true;
            }

            if (resp.isFinal) gotFinal = true;
        };

        ws.OnError += (e) => Debug.LogError("WS Error: " + e);
        ws.OnClose += (c) => { if (verboseLogs) Debug.Log($"WS Closed: {c}"); };

        await ws.Connect();
    }

    private int GetBufferedCount()
    {
        lock (queueLock) return sampleQueue.Count;
    }

    private void EnsureStreamingClip()
    {
        if (!clipInitialized)
        {
            int lengthSamples = sampleRate * 300; // 5 minutes virtual
            streamingClip = AudioClip.Create(
                "TTSStream",
                lengthSamples,
                channels,
                sampleRate,
                true,
                OnAudioRead,
                OnAudioSetPosition
            );
            audioSource.clip = streamingClip;
            clipInitialized = true;
        }
    }

    private void OnAudioRead(float[] data)
    {
        int needed = data.Length;
        int i = 0;

        lock (queueLock)
        {
            while (i < needed && sampleQueue.Count > 0)
                data[i++] = sampleQueue.Dequeue();
        }

        // pad with silence
        for (; i < needed; i++) data[i] = 0f;

        // If we’ve seen final AND the buffer is empty for a couple callbacks, request a stop on main thread.
        if (gotFinal)
        {
            if (GetBufferedCount() == 0)
            {
                tailSilenceFrames++;
                if (tailSilenceFrames >= tailSilenceFramesThreshold)
                    requestStop = true;
            }
            else
            {
                tailSilenceFrames = 0; // more audio arrived
            }
        }
    }

    private void OnAudioSetPosition(int newPosition) { /* streaming */ }

    // -------- decoding (no probing/clearing) --------

    private float[] DecodeBest(byte[] bytes)
    {
        var s16 = DecodePcm16(bytes);
        float e16 = Energy(s16, 1024);

        if (bytes.Length % 4 == 0)
        {
            var s32 = DecodePcm32F(bytes);
            float e32 = Energy(s32, 1024);
            if (e32 > e16 * 4f) return s32;
        }
        return s16;
    }

    private static float[] DecodePcm16(byte[] bytes)
    {
        int n = bytes.Length / 2;
        var dst = new float[n];
        for (int i = 0; i < n; i++)
        {
            short s = (short)(bytes[i * 2] | (bytes[i * 2 + 1] << 8));
            dst[i] = s / 32768f;
        }
        return dst;
    }

    private static float[] DecodePcm32F(byte[] bytes)
    {
        int n = bytes.Length / 4;
        var dst = new float[n];
        for (int i = 0; i < n; i++)
        {
            float f = BitConverter.ToSingle(bytes, i * 4);
            if (f > 1f) f = 1f; else if (f < -1f) f = -1f;
            dst[i] = f;
        }
        return dst;
    }

    private static float Energy(float[] data, int probe)
    {
        if (data == null || data.Length == 0) return 0f;
        int n = Math.Min(probe, data.Length);
        double sum = 0;
        for (int i = 0; i < n; i++) sum += data[i] * data[i];
        return (float)(sum / Math.Max(1, n));
    }

    // -------- DTOs --------
    [Serializable] private class StartMessage { public string text; public VoiceSettings voice_settings; public string xi_api_key; }
    [Serializable] private class VoiceSettings { public float speed, stability, similarity_boost; }
    [Serializable] private class ChunkMessage { public string text; public bool try_trigger_generation; }
    [Serializable] private class EndMessage { public string text; }
    [Serializable] private class AudioResponse { public string audio; public bool isFinal; public string normalizedAlignment; public string alignment; }
}
