using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Quản lý màn hình kết thúc (Bad End / Good End).
///
/// SETUP trong SampleScene:
///   1. Tạo Canvas tên "EndCanvas", Sort Order = 20 (cao hơn PauseCanvas).
///   2. Thêm CanvasGroup vào EndCanvas.
///   3. Bên trong EndCanvas tạo:
///        - Panel đen tên "EndPanel" (Image màu đen, alpha = 255)
///            ├── Text (TMP) tên "EndTitleText"   → tiêu đề lớn (VD: "BAD END")
///            ├── Text (TMP) tên "EndBodyText"    → đoạn văn kết thúc
///            └── Button tên "RestartButton"      → text "CHƠI LẠI"
///                 Button tên "MainMenuButton"    → text "MENU CHÍNH"
///   4. Tạo GameObject rỗng "EndScreenManager", gán script này.
///   5. Kéo các field vào Inspector.
///   6. Gán OnClick():
///        RestartButton  → EndScreenManager.OnRestartButton
///        MainMenuButton → EndScreenManager.OnMainMenuButton
///
/// GỌI TỪ CODE KHÁC:
///   EndScreenManager.Instance.ShowBadEnd("Nhân vật chính bị bắt...");
///   EndScreenManager.Instance.ShowGoodEnd("Sự thật đã được phơi bày...");
/// </summary>
public class EndScreenManager : MonoBehaviour
{
    public static EndScreenManager Instance { get; private set; }
    /// Đang hiện màn kết thúc / credits (menu tạm dừng không được mở đè lên)
    public static bool IsShowing { get; private set; }

    [Header("=== UI ===")]
    [SerializeField] private CanvasGroup endCanvasGroup;
    [SerializeField] private GameObject  endPanel;
    [SerializeField] private TMP_Text    endTitleText;
    [SerializeField] private TMP_Text    endBodyText;

    [Header("=== NỘI DUNG MẶC ĐỊNH ===")]
    [TextArea(3, 6)]
    [SerializeField] private string defaultBadEndTitle  = "BAD END";
    [TextArea(3, 6)]
    [SerializeField] private string defaultBadEndBody   =
        "Nhân vật chính đã bị phát hiện và bắt đi.\n\nBí mật của chung cư vẫn còn chìm trong bóng tối...";

    [TextArea(3, 6)]
    [SerializeField] private string defaultGoodEndTitle = "GOOD END";
    [TextArea(3, 6)]
    [SerializeField] private string defaultGoodEndBody  =
        "Đường dây buôn người đã bị triệt phá.\nLinh hồn con ma cuối cùng cũng được siêu thoát.\n\nSự thật đã được phơi bày.";

    [Header("=== MÀU SẮC ===")]
    [SerializeField] private Color badEndTitleColor  = new Color(0.85f, 0.15f, 0.15f); // đỏ tối
    [SerializeField] private Color goodEndTitleColor = new Color(0.9f,  0.85f, 0.6f);  // vàng nhạt

    [Header("=== HIỆU ỨNG ===")]
    [Tooltip("Thời gian fade in màn đen (giây)")]
    [SerializeField] private float fadeInDuration   = 1.5f;
    [Tooltip("Giây chờ sau khi fade xong trước khi hiện text")]
    [SerializeField] private float textDelay        = 0.5f;
    [Tooltip("Thời gian fade in text (giây)")]
    [SerializeField] private float textFadeDuration = 1.0f;

    [Header("=== SCENE ===")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameSceneName     = "SampleScene";

    [Header("=== AUDIO ===")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip   badEndMusic;
    [SerializeField] private AudioClip   goodEndMusic;

    [Header("=== CREDITS (sau Good End) ===")]
    [Tooltip("Good End xong thì cuộn credits từ dưới lên. Giữ Space/Enter/chuột = cuộn nhanh, Esc = bỏ qua")]
    [SerializeField] private bool  playCreditsAfterGoodEnd = true;
    [Tooltip("Chữ GOOD END hiện bao lâu rồi mới cuộn credits (giây)")]
    [SerializeField] private float creditsDelay = 5f;
    [Tooltip("Tốc độ cuộn (pixel/giây, theo màn 1080p)")]
    [SerializeField] private float creditsSpeed = 70f;
    [TextArea(15, 60)]
    [SerializeField] private string creditsText =
        "<size=80><b>BÍ ẨN</b></size>\n<size=80><b>CĂN PHÒNG SỐ 3</b></size>\n\n\n\n" +
        "<size=34><color=#9a9a9a>THỰC HIỆN</color></size>\n<size=46>Asheryyy</size>\n\n\n" +
        "<size=34><color=#9a9a9a>KỊCH BẢN & THIẾT KẾ GAME</color></size>\n<size=46>Asheryyy</size>\n\n\n" +
        "<size=34><color=#9a9a9a>CÔNG CỤ</color></size>\n<size=40>Unity 6 (Universal Render Pipeline)\nBlender\nVisual Studio Code</size>\n\n\n" +
        "<size=34><color=#9a9a9a>MÔ HÌNH 3D</color></size>\n<size=40>Meshy AI\nTripo AI</size>\n\n\n" +
        "<size=34><color=#9a9a9a>ASSET SỬ DỤNG</color></size>\n<size=40>Brick Project Studio\nZNS3D – Vintage Living Room Game Pack\nPolyzero – Electric Cables\nCodersan – Third Person Character\nFree Wood Door Pack\nAK Studio Art\nGabies Assets\nLow Poly Stylized Knife Pack\nSpaceZeta – Plastic Trash Bins\nGardening Tools Pack</size>\n\n\n" +
        "<size=34><color=#9a9a9a>ÂM THANH</color></size>\n<size=40>Freesound.org\nsnarcle – Rain on sheet roof\nthemrangelgames584 – Jumpscare</size>\n\n\n" +
        "<size=34><color=#9a9a9a>PHÔNG CHỮ</color></size>\n<size=40>Roboto Condensed (Google Fonts)</size>\n\n\n" +
        "<size=34><color=#9a9a9a>GÓI UNITY</color></size>\n<size=40>Cinemachine · Timeline · TextMesh Pro\nInput System · AI Navigation · ProBuilder</size>\n\n\n\n\n" +
        "<size=56>Cảm ơn bạn đã chơi!</size>\n\n<size=32><color=#9a9a9a>© 2026</color></size>";

    // ──────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        IsShowing = false;   // static giữ qua lần chơi lại → reset

        // Ẩn màn hình kết thúc khi bắt đầu
        if (endCanvasGroup != null) endCanvasGroup.alpha = 0f;
        endPanel?.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  API công khai — gọi từ bất kỳ script nào
    // ──────────────────────────────────────────────

    /// <summary>
    /// Hiện Bad End. Truyền chuỗi rỗng để dùng nội dung mặc định.
    /// Ví dụ: EndScreenManager.Instance.ShowBadEnd("Bạn đã bị bắt...");
    /// </summary>
    public void ShowBadEnd(string bodyText = "")
    {
        string title = defaultBadEndTitle;
        string body  = string.IsNullOrEmpty(bodyText) ? defaultBadEndBody : bodyText;
        StartCoroutine(ShowEndScreen(title, body, badEndTitleColor, badEndMusic));
    }

    /// <summary>
    /// Hiện Good End. Truyền chuỗi rỗng để dùng nội dung mặc định.
    /// Ví dụ: EndScreenManager.Instance.ShowGoodEnd();
    /// </summary>
    public void ShowGoodEnd(string bodyText = "")
    {
        string title = defaultGoodEndTitle;
        string body  = string.IsNullOrEmpty(bodyText) ? defaultGoodEndBody : bodyText;
        StartCoroutine(GoodEndThenCredits(title, body));
    }

    IEnumerator GoodEndThenCredits(string title, string body)
    {
        yield return ShowEndScreen(title, body, goodEndTitleColor, goodEndMusic);
        if (playCreditsAfterGoodEnd && !string.IsNullOrEmpty(creditsText)) yield return RollCredits();
    }

    // ──────────────────────────────────────────────
    //  Credits cuộn từ dưới lên (dựng UI bằng code, nằm trên EndPanel)
    // ──────────────────────────────────────────────

    IEnumerator RollCredits()
    {
        if (endPanel == null) yield break;
        Button[] buttons = endPanel.GetComponentsInChildren<Button>(true);
        foreach (Button b in buttons) b.gameObject.SetActive(false);   // ẩn nút lúc đang cuộn

        // GOOD END đứng một lúc → mờ dần đi
        yield return WaitOrSkip(creditsDelay);
        Color tc = endTitleText != null ? endTitleText.color : Color.white;
        Color bc = endBodyText  != null ? endBodyText.color  : Color.white;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
        {
            if (endTitleText != null) endTitleText.color = new Color(tc.r, tc.g, tc.b, tc.a * (1f - t));
            if (endBodyText  != null) endBodyText.color  = new Color(bc.r, bc.g, bc.b, bc.a * (1f - t));
            yield return null;
        }
        if (endTitleText != null) endTitleText.gameObject.SetActive(false);
        if (endBodyText  != null) endBodyText.gameObject.SetActive(false);
        Transform line = endPanel.transform.Find("DuongKe");   // đường kẻ trang trí dưới tiêu đề
        if (line != null) line.gameObject.SetActive(false);

        // khung cắt + khối chữ dài
        var view = new GameObject("[Credits]", typeof(RectTransform), typeof(RectMask2D));
        var viewRt = (RectTransform)view.transform;
        viewRt.SetParent(endPanel.transform, false);
        viewRt.SetAsFirstSibling();   // vẽ dưới 2 nút Chơi lại / Menu chính
        viewRt.anchorMin = Vector2.zero; viewRt.anchorMax = Vector2.one;
        viewRt.offsetMin = viewRt.offsetMax = Vector2.zero;
        // nền đen đặc (EndPanel vốn trong suốt một nửa → chữ xám khó đọc trên cảnh game)
        var bg = view.AddComponent<Image>();
        bg.raycastTarget = false;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            bg.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        bg.color = Color.black;

        var txtGo = new GameObject("Chu", typeof(RectTransform));
        var rt = (RectTransform)txtGo.transform;
        rt.SetParent(viewRt, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);   // neo đáy màn hình
        rt.pivot = new Vector2(0.5f, 1f);                       // mép trên khối chữ
        rt.sizeDelta = new Vector2(1400f, 100f);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        if (endTitleText != null) txt.font = endTitleText.font;  // font có dấu tiếng Việt
        txt.text = creditsText;
        txt.alignment = TextAlignmentOptions.Top;
        txt.color = Color.white;
        txt.raycastTarget = false;
        txt.ForceMeshUpdate();
        float height = txt.preferredHeight;
        rt.sizeDelta = new Vector2(1400f, height);

        // chạy từ ngay dưới đáy màn hình lên tới khi mép dưới khối chữ ra khỏi giữa màn hình
        // (dòng cuối "Cảm ơn bạn đã chơi!" dừng lại ở giữa)
        float screenH = viewRt.rect.height;
        float endY = screenH * 0.5f + height - 60f;
        float y = 0f;
        rt.anchoredPosition = new Vector2(0f, y);
        while (y < endY)
        {
            if (Input_Skip()) { y = endY; break; }
            float speed = creditsSpeed * (Input_Fast() ? 5f : 1f);
            y += speed * Time.unscaledDeltaTime;
            rt.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
        rt.anchoredPosition = new Vector2(0f, endY);

        yield return WaitOrSkip(1.5f);
        foreach (Button b in buttons) b.gameObject.SetActive(true);
    }

    IEnumerator WaitOrSkip(float seconds)
    {
        for (float t = 0f; t < seconds && !Input_Skip(); t += Time.unscaledDeltaTime) yield return null;
        yield return null;   // cú bấm bỏ qua không bị tính sang bước sau
    }

    static bool Input_Skip() =>
        UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;

    static bool Input_Fast()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var ms = UnityEngine.InputSystem.Mouse.current;
        return (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed)) || (ms != null && ms.leftButton.isPressed);
    }

    // ──────────────────────────────────────────────
    //  Nút bấm
    // ──────────────────────────────────────────────

    public void OnRestartButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnMainMenuButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ──────────────────────────────────────────────
    //  Coroutine chính
    // ──────────────────────────────────────────────

    private IEnumerator ShowEndScreen(string title, string body, Color titleColor, AudioClip music)
    {
        // dọn UI trong game (ô nhiệm vụ, chữ "BẤM LIÊN TỤC [E]...") để không đè lên màn hình kết thúc
        IsShowing = true;
        if (QuestUI.Instance != null) QuestUI.Instance.HideAll();
        SaveSystem.DeleteSave(); // chơi xong → xóa save, lần sau "Tiếp tục" không vào lại đoạn cuối
        // Khoá input người chơi
        Time.timeScale   = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        // Hiện panel, ẩn text trước
        endPanel?.SetActive(true);
        if (endTitleText != null) { endTitleText.text  = title; SetTextAlpha(endTitleText, 0f); }
        if (endBodyText  != null) { endBodyText.text   = body;  SetTextAlpha(endBodyText,  0f); }
        if (endTitleText != null)   endTitleText.color = new Color(titleColor.r, titleColor.g, titleColor.b, 0f);

        // Fade nhạc nền cũ
        if (bgmSource != null && bgmSource.isPlaying)
            yield return StartCoroutine(FadeBGM(bgmSource, 0.8f));

        // Fade in màn đen
        yield return StartCoroutine(FadeCanvas(endCanvasGroup, 0f, 1f, fadeInDuration));

        yield return new WaitForSecondsRealtime(textDelay);

        // Phát nhạc kết thúc
        if (bgmSource != null && music != null)
        {
            bgmSource.clip   = music;
            bgmSource.volume = 1f;
            bgmSource.Play();
        }

        // Fade in tiêu đề
        yield return StartCoroutine(FadeTextIn(endTitleText, titleColor, textFadeDuration));

        yield return new WaitForSecondsRealtime(0.4f);

        // Fade in nội dung
        yield return StartCoroutine(FadeTextIn(endBodyText, Color.white, textFadeDuration * 1.2f));
    }

    // ──────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────

    private static IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null) yield break;
        float elapsed = 0f;
        cg.alpha = from;
        while (elapsed < duration)
        {
            elapsed  += Time.unscaledDeltaTime;
            cg.alpha  = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        cg.alpha = to;
    }

    private static IEnumerator FadeTextIn(TMP_Text txt, Color targetColor, float duration)
    {
        if (txt == null) yield break;
        float elapsed = 0f;
        Color start   = new Color(targetColor.r, targetColor.g, targetColor.b, 0f);
        txt.color     = start;
        while (elapsed < duration)
        {
            elapsed    += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            txt.color   = new Color(targetColor.r, targetColor.g, targetColor.b, alpha);
            yield return null;
        }
        txt.color = targetColor;
    }

    private static void SetTextAlpha(TMP_Text txt, float alpha)
    {
        if (txt == null) return;
        Color c = txt.color;
        txt.color = new Color(c.r, c.g, c.b, alpha);
    }

    private static IEnumerator FadeBGM(AudioSource src, float duration)
    {
        float startVol = src.volume;
        float elapsed  = 0f;
        while (elapsed < duration)
        {
            elapsed    += Time.unscaledDeltaTime;
            src.volume  = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }
        src.Stop();
    }
}
