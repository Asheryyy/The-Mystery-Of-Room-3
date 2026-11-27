using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

/// <summary>
/// Hiệu ứng BỊ HÙ: ù tai (tiếng rít "iiii" + mọi âm thanh khác nghe bí như bị điếc), tim đập thình thịch,
/// màn hình tối viền đỏ + nhòe màu + phập phồng theo nhịp tim, camera giật mạnh rồi dịu dần.
/// Từ code: ScareEffect.Trigger(). Từ Inspector (ClueItem On Found, ChoiceOption...): gắn script này vào 1 object rồi gọi Play().
/// Không cần dựng gì thêm: âm thanh tự sinh, Volume tự tạo (Main Camera phải bật Post Processing).
/// </summary>
public class ScareEffect : MonoBehaviour
{
    [Tooltip("Bao lâu thì hồi lại bình thường (giây)")]
    [SerializeField] private float duration = 6f;
    [Tooltip("Độ giật camera lúc bị hù (mét)")]
    [SerializeField] private float shakeStrength = 0.05f;
    [SerializeField] [Range(0f, 1f)] private float ringVolume = 0.3f;
    [SerializeField] [Range(0f, 1f)] private float heartVolume = 0.9f;
    [Tooltip("Tiếng hù / thở hắt thêm vào lúc bị hù (để trống = không)")]
    [SerializeField] private AudioClip scareSound;

    static ScareEffect inst;
    const int SR = 44100;

    Volume volume;
    LensDistortion lens;
    AudioSource ring, heart;
    AudioClip heartClip;
    AudioLowPassFilter muffle;
    Coroutine running;
    Transform camT;
    Vector3 camOffset;

    public static void Trigger()
    {
        if (inst == null) inst = new GameObject("[ScareEffect]").AddComponent<ScareEffect>();
        inst.Play();
    }

    void Awake() { if (inst == null) inst = this; }

    void OnDestroy()
    {
        if (inst == this) inst = null;
        if (muffle != null) muffle.enabled = false;
        if (camT != null) camT.localPosition -= camOffset;
    }

    public void Play()
    {
        Setup();
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // camera / listener lấy lúc bị hù (cutscene có thể đổi camera)
        Camera cam = Camera.main;
        Transform newCam = cam != null ? cam.transform : null;
        if (camT != newCam) { if (camT != null) camT.localPosition -= camOffset; camOffset = Vector3.zero; }
        camT = newCam;
        AudioListener listener = cam != null ? cam.GetComponent<AudioListener>() : null;
        if (listener == null) listener = FindFirstObjectByType<AudioListener>();
        if (muffle != null && (listener == null || muffle.gameObject != listener.gameObject)) muffle.enabled = false;
        if (listener != null && !listener.TryGetComponent(out muffle)) muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
        if (muffle != null) muffle.enabled = true;

        ring.volume = ringVolume;
        ring.Play();
        if (scareSound != null) heart.PlayOneShot(scareSound);

        float nextBeat = 0.15f, pulse = 0f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float e = 1f - t / duration;          // 1 → 0: hồi dần
            float e2 = e * e;

            ring.volume = ringVolume * e2;
            if (muffle != null) muffle.cutoffFrequency = 450f * Mathf.Pow(48f, 1f - e2); // 450 Hz (điếc đặc) → ~22 kHz
            volume.weight = Mathf.Sqrt(e);         // hình hồi chậm hơn tiếng

            // tim đập nhanh rồi chậm dần
            if (t >= nextBeat && e > 0.08f)
            {
                heart.PlayOneShot(heartClip, heartVolume * (0.3f + 0.7f * e));
                nextBeat = t + Mathf.Lerp(0.85f, 0.4f, e);
                pulse = 1f;
            }
            pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 5f);
            lens.intensity.value = -0.12f - 0.18f * pulse * e;

            // giật mạnh 0.8s đầu, sau đó run run nhẹ
            float s = shakeStrength * (t < 0.8f ? 1f - t / 0.8f : 0f) + shakeStrength * 0.08f * e;
            SetShake(Random.insideUnitSphere * s);
            yield return null;
        }

        SetShake(Vector3.zero);
        ring.Stop();
        volume.weight = 0f;
        if (muffle != null) { muffle.cutoffFrequency = 22000f; muffle.enabled = false; }
        running = null;
    }

    // cộng thêm rồi trừ lại → không đè lên chỗ khác đang dời camera (KnockoutEvent ngồi xuống...)
    void SetShake(Vector3 offset)
    {
        if (camT == null) return;
        camT.localPosition += offset - camOffset;
        camOffset = offset;
    }

    void Setup()
    {
        if (volume != null) return;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var vig = profile.Add<Vignette>(true);
        vig.color.value = new Color(0.25f, 0f, 0f);
        vig.intensity.value = 0.55f;
        vig.smoothness.value = 0.7f;
        profile.Add<ChromaticAberration>(true).intensity.value = 1f;
        var col = profile.Add<ColorAdjustments>(true);
        col.saturation.value = -55f;
        col.postExposure.value = -0.4f;
        lens = profile.Add<LensDistortion>(true);
        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        volume.weight = 0f;
        volume.sharedProfile = profile;

        // đi qua nhóm SFX của mixer để thanh âm lượng trong Settings vẫn có tác dụng
        AudioMixerGroup sfx = null;
        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a.outputAudioMixerGroup == null) continue;
            AudioMixerGroup[] g = a.outputAudioMixerGroup.audioMixer.FindMatchingGroups("SFX");
            if (g.Length > 0) { sfx = g[0]; break; }
        }
        ring = NewSource(sfx);
        ring.clip = MakeRing();
        ring.loop = true;
        heart = NewSource(sfx);
        heartClip = MakeHeartbeat();
    }

    AudioSource NewSource(AudioMixerGroup group)
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        a.bypassListenerEffects = true;   // tiếng ù + tim đập nằm "trong đầu" → không bị lọc bí như tiếng bên ngoài
        a.outputAudioMixerGroup = group;
        return a;
    }

    // tiếng rít ù tai: 2 tần số cao lệch nhau → "iiiii" rung rung. 1 giây, tần số nguyên → lặp không bị tách
    static AudioClip MakeRing()
    {
        var d = new float[SR];
        for (int i = 0; i < SR; i++)
        {
            float t = (float)i / SR;
            d[i] = 0.6f * Mathf.Sin(2f * Mathf.PI * 4200f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 4263f * t);
        }
        AudioClip c = AudioClip.Create("UTai", SR, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // "thình-thịch": 2 nhịp trầm tắt dần
    static AudioClip MakeHeartbeat()
    {
        int n = SR / 2;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            d[i] = Thump(t, 1f) + Thump(t - 0.22f, 0.7f);
        }
        AudioClip c = AudioClip.Create("TimDap", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static float Thump(float t, float amp) =>
        t < 0f ? 0f : amp * Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 16f) * Mathf.Min(1f, t * 200f);
}
