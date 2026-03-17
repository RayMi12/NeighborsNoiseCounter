using UnityEngine;
using UnityEngine.Android;
using UnityEngine.UI;

public class NoiseDetector : MonoBehaviour
{
    public AudioSource attackAudio;
    public float threshold = 10f;

    // 🌟 新增：冷却时间设置（默认5秒）
    public float cooldownTime = 5f;

    public Slider thresholdSlider;
    public Slider volumeSlider;

    private string micName;
    private AudioClip micClip;

    // 🌟 新增：内部用来倒计时的秒表
    private float cooldownTimer = 0f;

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
#endif
        if (Microphone.devices.Length > 0)
        {
            micName = Microphone.devices[0];
            micClip = Microphone.Start(micName, true, 1, 44100);
            Debug.Log("Microphone started successfully! Device: " + micName);
        }
        else
        {
            Debug.LogError("Error: No microphone detected!");
        }
    }

    void Update()
    {
        if (micClip == null) return;

        // 🌟 核心修复：如果在冷却中，就进行倒计时，并且直接跳过后面的声音检测！
        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime; // 倒计时减去这一帧所花的时间
            return; // 直接打断，下面偷听声音的代码不执行了
        }

        if (thresholdSlider != null)
        {
            threshold = thresholdSlider.value;
        }
        if (volumeSlider != null)
        {
            attackAudio.volume = volumeSlider.value;
        }

        float currentVolume = GetVolume();

        // 只有当数字真的变大时才打印，防止控制台刷屏太快
        if (currentVolume > 1f)
        {
            Debug.Log("Current Volume: " + currentVolume);
        }

        // 开火逻辑
        if (currentVolume > threshold && !attackAudio.isPlaying)
        {
            Debug.Log("Threshold exceeded! Fire!!!");
            attackAudio.Play();

            // 🌟 开火完毕，马上重置秒表，开始 5 秒冷却！
            cooldownTimer = cooldownTime;
            Debug.Log("Cooldown started for " + cooldownTime + " seconds.");
        }
    }

    float GetVolume()
    {
        int sampleSize = 256;
        float[] samples = new float[sampleSize];
        int startPosition = Microphone.GetPosition(micName) - (sampleSize + 1);
        if (startPosition < 0) return 0;

        micClip.GetData(samples, startPosition);
        float sum = 0;
        for (int i = 0; i < sampleSize; i++)
        {
            sum += Mathf.Abs(samples[i]);
        }

        return (sum / sampleSize) * 100f;
    }
}