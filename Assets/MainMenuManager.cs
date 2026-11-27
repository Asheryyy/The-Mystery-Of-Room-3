using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;
using System.Collections;

public class MainMenuManager : MonoBehaviour
{
    [Header("=== PANELS ===")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject chapterPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("=== TIEP TUC (SAVE) ===")]
    [Tooltip("Nút Tiếp tục — tự mờ đi khi chưa có file save")]
    [SerializeField] private Button continueButton;
    [Tooltip("Chữ hiện thời gian lưu gần nhất (không bắt buộc)")]
    [SerializeField] private TMP_Text continueInfoText;

    [Header("=== SCENES ===")]
    [SerializeField] private string[] chapterSceneNames = { "SampleScene", "Chapter2", "Chapter3" };

    [Header("=== CHON NGAY ===")]
    [Tooltip("Nút chọn ngày theo thứ tự: Ngày 1 (chơi mới), Ngày 2, Ngày 3, Đêm ngày 3 — nút nào chưa có checkpoint tự mờ")]
    [SerializeField] private Button[] dayButtons;
    // index nút → file Resources/Checkpoints/<tên>.json (index 0 = Ngày 1 = chơi mới, không cần checkpoint)
    static readonly string[] DayCheckpointNames = { null, "Ngay2", "Ngay3", "Dem3" };

    [Header("=== HIEU UNG ===")]
    [SerializeField] private CanvasGroup rootCanvasGroup;
    [SerializeField] private float fadeInDuration  = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    [Header("=== NHAC NEN ===")]
    [SerializeField] private AudioSource bgmSource;

    [Header("=== SETTINGS: AUDIO ===")]
    [SerializeField] private AudioMixer mixer; // MainMixer (MasterVol / MusicVol / SFXVol)
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    bool isLoading = false; // chặn event khi đang load settings

    [Header("=== SETTINGS: VISUAL ===")]
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private Toggle  vsyncToggle;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            StartCoroutine(FadeCanvas(rootCanvasGroup, 0f, 1f, fadeInDuration));
        }
        LoadSettings();
        RefreshContinueButton();
        MenuButtonFx.EnsureAll(mainPanel);
        MenuButtonFx.EnsureAll(chapterPanel);
        MenuButtonFx.EnsureAll(settingsPanel);
        UIPopIn.Cascade(mainPanel);
        UIPopIn.Cascade(chapterPanel);
        UIPopIn.Cascade(settingsPanel);
        ShowPanel(mainPanel);
        if (bgmSource != null && !bgmSource.isPlaying) bgmSource.Play();
    }

    // MAIN PANEL
    public void OnNewGameButton()
    {
        SaveSystem.LoadOnNextScene = false;
        StartCoroutine(LoadSceneCoroutine(chapterSceneNames[0]));
    }

    public void OnContinueButton()
    {
        SaveData d = SaveSystem.ReadSave();
        if (d == null || string.IsNullOrEmpty(d.scene)) { RefreshContinueButton(); return; }
        SaveSystem.LoadOnNextScene = true;
        StartCoroutine(LoadSceneCoroutine(d.scene));
    }

    void RefreshContinueButton()
    {
        SaveData d = SaveSystem.ReadSave();
        if (continueButton != null) continueButton.interactable = d != null;
        if (continueInfoText != null) continueInfoText.text = d != null ? "Lưu lúc " + d.savedAt : "";
    }
    public void OnChapterSelectButton()
    {
        // người chơi cũ (đã có save từ trước khi có khóa ngày) → mở các ngày mà save đã đi qua
        SaveData save = SaveSystem.ReadSave();
        if (save != null && save.quests != null) foreach (Quest q in save.quests) SaveSystem.UnlockDayFor(q.questId);
        if (dayButtons != null)
            for (int i = 0; i < dayButtons.Length; i++)
                if (dayButtons[i] != null)
                    // chưa chơi tới ngày đó → khóa (MenuButtonFx tự tô xám chữ nút không bấm được)
                    dayButtons[i].interactable = i == 0 || (i < DayCheckpointNames.Length && SaveSystem.FindCheckpoint(DayCheckpointNames[i]) != null
                                                            && SaveSystem.DayUnlocked(DayCheckpointNames[i]));
        ShowPanel(chapterPanel);
    }
    public void OnSettingsButton()       => ShowPanel(settingsPanel);
    public void OnQuitButton()           => StartCoroutine(QuitCoroutine());

    // CHAPTER PANEL
    /// Nút chọn ngày: 0 = Ngày 1 (chơi mới), 1 = Ngày 2, 2 = Ngày 3, 3 = Đêm ngày 3 (nạp checkpoint, không đụng save của người chơi)
    public void OnChapterButton(int dayIndex)
    {
        if (dayIndex == 0) { OnNewGameButton(); return; }
        TextAsset cp = dayIndex < DayCheckpointNames.Length ? SaveSystem.FindCheckpoint(DayCheckpointNames[dayIndex]) : null;
        string scene = cp != null ? SaveSystem.PrepareCheckpoint(cp.text) : null;
        // chưa có checkpoint / scene không có trong Build Settings → bỏ qua (không thì mờ sang đen rồi kẹt)
        if (scene == null || !Application.CanStreamedLevelBeLoaded(scene))
        {
            SaveSystem.LoadOnNextScene = false;
            Debug.LogWarning("[MainMenu] Ngày " + (dayIndex + 1) + " chưa có checkpoint");
            return;
        }
        StartCoroutine(LoadSceneCoroutine(scene));
    }

    // SETTINGS - AUDIO
    public void OnMasterVolumeChanged(float val) { if (isLoading) return; AudioInit.SetMixerVolume(mixer, "MasterVol", val); PlayerPrefs.SetFloat("MasterVolume", val); }
    public void OnMusicVolumeChanged(float val)  { if (isLoading) return; AudioInit.SetMixerVolume(mixer, "MusicVol",  val); PlayerPrefs.SetFloat("MusicVolume",  val); }
    public void OnSFXVolumeChanged(float val)    { if (isLoading) return; AudioInit.SetMixerVolume(mixer, "SFXVol",    val); PlayerPrefs.SetFloat("SFXVolume",    val); }

    // SETTINGS - VISUAL
    public void OnBrightnessChanged(float val)   { if (isLoading) return; PlayerPrefs.SetFloat("Brightness", val); }
    public void OnVSyncChanged(bool enabled)     { if (isLoading) return; QualitySettings.vSyncCount = enabled ? 1 : 0; PlayerPrefs.SetInt("VSync", enabled ? 1 : 0); }

    // BACK
    public void OnBackButton() { SaveSettings(); ShowPanel(mainPanel); }

    // HELPERS
    void ShowPanel(GameObject target)
    {
        mainPanel?.SetActive(target == mainPanel);
        chapterPanel?.SetActive(target == chapterPanel);
        settingsPanel?.SetActive(target == settingsPanel);
    }

    void LoadSettings()
    {
        isLoading = true; // chặn events
        AudioInit.EnsureDefaults();
        float master = PlayerPrefs.GetFloat("MasterVolume", 1f);
        float music  = PlayerPrefs.GetFloat("MusicVolume",  1f);
        float sfx    = PlayerPrefs.GetFloat("SFXVolume",    1f);
        float bright = PlayerPrefs.GetFloat("Brightness",   0.5f);
        bool  vsync  = PlayerPrefs.GetInt("VSync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;

        AudioInit.SetMixerVolume(mixer, "MasterVol", master);
        AudioInit.SetMixerVolume(mixer, "MusicVol",  music);
        AudioInit.SetMixerVolume(mixer, "SFXVol",    sfx);
        QualitySettings.vSyncCount = vsync ? 1 : 0;

        if (masterVolumeSlider != null)  masterVolumeSlider.value  = master;
        if (musicVolumeSlider  != null)  musicVolumeSlider.value   = music;
        if (sfxVolumeSlider    != null)  sfxVolumeSlider.value     = sfx;
        if (brightnessSlider   != null)  brightnessSlider.value    = bright;
        if (vsyncToggle        != null)  vsyncToggle.isOn          = vsync;
        isLoading = false; // mở lại events
    }

    void SaveSettings() => PlayerPrefs.Save();

    IEnumerator LoadSceneCoroutine(string sceneName)
    {
        if (rootCanvasGroup != null)
            yield return StartCoroutine(FadeCanvas(rootCanvasGroup, 1f, 0f, fadeOutDuration));
        if (bgmSource != null)
            yield return StartCoroutine(FadeBGM(bgmSource, fadeOutDuration * 0.5f));
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator QuitCoroutine()
    {
        if (rootCanvasGroup != null)
            yield return StartCoroutine(FadeCanvas(rootCanvasGroup, 1f, 0f, fadeOutDuration * 0.5f));
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
    {
        float elapsed = 0f; cg.alpha = from;
        while (elapsed < duration) { elapsed += Time.unscaledDeltaTime; cg.alpha = Mathf.Lerp(from, to, elapsed / duration); yield return null; }
        cg.alpha = to;
    }

    static IEnumerator FadeBGM(AudioSource src, float duration)
    {
        float start = src.volume, elapsed = 0f;
        while (elapsed < duration) { elapsed += Time.unscaledDeltaTime; src.volume = Mathf.Lerp(start, 0f, elapsed / duration); yield return null; }
        src.Stop();
    }
}
