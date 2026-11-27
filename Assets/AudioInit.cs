using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Gắn vào 1 GameObject bất kỳ trong SampleScene.
/// Áp volume đã lưu (PlayerPrefs) vào AudioMixer khi load scene.
/// </summary>
public class AudioInit : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer; // MainMixer

    // Mixer chỉ nhận giá trị lúc Start, không nhận ở Awake
    void Start()
    {
        AudioListener.volume = 1f; // reset giá trị cũ, volume giờ do Mixer quản lý
        EnsureDefaults();
        SetMixerVolume(mixer, "MasterVol", PlayerPrefs.GetFloat("MasterVolume", 1f));
        SetMixerVolume(mixer, "MusicVol",  PlayerPrefs.GetFloat("MusicVolume",  1f));
        SetMixerVolume(mixer, "SFXVol",    PlayerPrefs.GetFloat("SFXVolume",    1f));
    }

    /// Lần đầu chạy bản này: đưa cả 3 thanh âm lượng về 100% (giá trị cũ từng mặc định nhạc 80%)
    public static void EnsureDefaults()
    {
        if (PlayerPrefs.HasKey("AmThanhMacDinh100")) return;
        PlayerPrefs.SetFloat("MasterVolume", 1f);
        PlayerPrefs.SetFloat("MusicVolume",  1f);
        PlayerPrefs.SetFloat("SFXVolume",    1f);
        PlayerPrefs.SetInt("AmThanhMacDinh100", 1);
        PlayerPrefs.Save();
    }

    /// Slider 0–1 → decibel (-80 dB = tắt, 0 dB = gốc)
    public static void SetMixerVolume(AudioMixer mixer, string param, float value)
    {
        if (mixer == null) return;
        float db = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
        mixer.SetFloat(param, db);
    }
}
