using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;   // ← New Input System
using System.Collections;

/// <summary>
/// Quản lý Pause Menu trong Scene game.
/// Setup:
///   1. Trong SampleScene, tạo Canvas (Screen Space - Overlay, Sort Order 10).
///   2. Bên trong Canvas tạo một Panel đặt tên "PausePanel" → chứa các nút.
///   3. Tạo GameObject rỗng "PauseMenuManager", gán script này vào.
///   4. Kéo PausePanel vào field pausePanel trong Inspector.
///   5. Script tự lắng nghe phím ESC.
/// </summary>
public class PauseMenuManager : MonoBehaviour
{
    [Header("=== UI ===")]
    [Tooltip("Panel Pause (chứa các nút Resume / Main Menu / Quit)")]
    [SerializeField] private GameObject pausePanel;

    [Tooltip("CanvasGroup của PausePanel để fade in/out (thêm component CanvasGroup vào PausePanel)")]
    [SerializeField] private CanvasGroup pauseCanvasGroup;

    [Tooltip("Chữ báo kết quả lưu game hiện trong Pause Menu (không bắt buộc)")]
    [SerializeField] private TMPro.TextMeshProUGUI saveStatusText;

    [Header("=== SCENE ===")]
    [Tooltip("Tên Scene Main Menu")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("=== HIỆU ỨNG ===")]
    [Tooltip("Thời gian fade pause panel (giây)")]
    [SerializeField] private float fadeDuration = 0.2f;

    [Header("=== AUDIO ===")]
    [Tooltip("AudioSource nhạc nền trong game — sẽ giảm âm khi pause")]
    [SerializeField] private AudioSource gameBGM;

    [Tooltip("Mức âm lượng giảm còn bao nhiêu % khi pause (0–1)")]
    [SerializeField] [Range(0f, 1f)] private float pausedBGMVolume = 0.2f;

    [Header("=== CÀI ĐẶT (trong lúc chơi) ===")]
    [Tooltip("Panel cài đặt âm lượng, mở từ nút CÀI ĐẶT trong Pause Menu")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private UnityEngine.Audio.AudioMixer mixer; // MainMixer
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    bool loadingSettings;

    // ──────────────────────────────────────────────
    private bool  isPaused       = false;
    private float originalVolume = 1f;
    private Coroutine fadeCoroutine;

    // ──────────────────────────────────────────────
    void Awake()
    {
        // Đảm bảo panel ẩn khi bắt đầu
        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
        MenuButtonFx.EnsureAll(pausePanel);
        MenuButtonFx.EnsureAll(settingsPanel);
        UIPopIn.Cascade(pausePanel);
        UIPopIn.Cascade(settingsPanel);

        if (gameBGM != null)
            originalVolume = gameBGM.volume;
    }

    void Update()
    {
        // Dùng New Input System (Keyboard.current) thay cho Input.GetKeyDown cũ
        if (EndScreenManager.IsShowing) return;   // màn kết thúc / credits: Esc dùng để bỏ qua credits
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings(); // Esc trong cài đặt = quay lại Pause Menu
            else if (isPaused) ResumeGame();
            else               PauseGame();
        }
    }

    /// <summary>Gán cho nút CÀI ĐẶT</summary>
    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        loadingSettings = true;
        if (masterSlider != null) masterSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
        if (musicSlider  != null) musicSlider.value  = PlayerPrefs.GetFloat("MusicVolume",  1f);
        if (sfxSlider    != null) sfxSlider.value    = PlayerPrefs.GetFloat("SFXVolume",    1f);
        loadingSettings = false;
        pausePanel?.SetActive(false);
        settingsPanel.SetActive(true);
    }

    /// <summary>Gán cho nút QUAY LẠI trong panel cài đặt</summary>
    public void CloseSettings()
    {
        PlayerPrefs.Save();
        settingsPanel?.SetActive(false);
        pausePanel?.SetActive(true);
        if (pauseCanvasGroup != null) pauseCanvasGroup.alpha = 1f;
    }

    public void OnMasterVolumeChanged(float v) { if (loadingSettings) return; AudioInit.SetMixerVolume(mixer, "MasterVol", v); PlayerPrefs.SetFloat("MasterVolume", v); }
    public void OnMusicVolumeChanged(float v)  { if (loadingSettings) return; AudioInit.SetMixerVolume(mixer, "MusicVol",  v); PlayerPrefs.SetFloat("MusicVolume",  v); }
    public void OnSFXVolumeChanged(float v)    { if (loadingSettings) return; AudioInit.SetMixerVolume(mixer, "SFXVol",    v); PlayerPrefs.SetFloat("SFXVolume",    v); }

    // ──────────────────────────────────────────────
    //  Public — gán OnClick() cho các nút trong Inspector
    // ──────────────────────────────────────────────

    /// <summary>Gán cho nút RESUME</summary>
    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        if (settingsPanel != null && settingsPanel.activeSelf) { PlayerPrefs.Save(); settingsPanel.SetActive(false); }

        // Fade out panel rồi ẩn
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeOutAndHide());

        // Khôi phục thời gian & cursor
        Time.timeScale   = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        // Phục hồi âm lượng nhạc nền
        if (gameBGM != null) gameBGM.volume = originalVolume;
    }

    /// <summary>Gán cho nút LƯU GAME</summary>
    public void SaveGame()
    {
        string msg = SaveSystem.Save(out string reason) ? "Đã lưu game" : "Không lưu được: " + reason;
        if (QuestUI.Instance != null) QuestUI.Instance.SetNotificationText(msg);
        if (saveStatusText != null) saveStatusText.text = msg;
    }

    /// <summary>Gán cho nút MAIN MENU</summary>
    public void GoToMainMenu()
    {
        Time.timeScale = 1f; // quan trọng: phải reset trước khi load scene
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// <summary>Gán cho nút QUIT</summary>
    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ──────────────────────────────────────────────
    //  Internal
    // ──────────────────────────────────────────────

    private void PauseGame()
    {
        isPaused = true;
        if (saveStatusText != null) saveStatusText.text = "";

        // Hiện panel
        pausePanel?.SetActive(true);
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeIn());

        // Dừng thời gian & hiện cursor
        Time.timeScale   = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        // Giảm nhạc nền
        if (gameBGM != null) gameBGM.volume = originalVolume * 0.2f;
    }

    private IEnumerator FadeIn()
    {
        if (pauseCanvasGroup == null) yield break;
        pauseCanvasGroup.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            pauseCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            yield return null;
        }
        pauseCanvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOutAndHide()
    {
        if (pauseCanvasGroup == null)
        {
            pausePanel?.SetActive(false);
            yield break;
        }

        float startAlpha = pauseCanvasGroup.alpha;
        float elapsed    = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            pauseCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeDuration);
            yield return null;
        }
        pauseCanvasGroup.alpha = 0f;
        pausePanel?.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  Gọi từ bên ngoài (VD: DialogueManager muốn biết đang pause không)
    // ──────────────────────────────────────────────
    public bool IsPaused => isPaused;
}
