using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gợi ý tương tác dưới tâm màn hình: thanh bo tròn xanh đen [phím E] [icon vàng] Chữ hành động
/// (vd: "Bấm [E] để giao hàng" → [E] 📦 Giao hàng). Hiện LIÊN TỤC khi đứng đủ gần, rời đi là tắt.
/// Tự dựng UI, không cần làm Canvas. Show/Hide theo "chủ" → nhiều vùng chồng nhau không giành tắt của nhau.
/// ShowTimed: hiện vài giây rồi tự tắt (QuestUI chuyển các thông báo có "[E]" sang đây).
/// </summary>
public static class InteractPrompt
{
    static GameObject root, keyBox;
    static TextMeshProUGUI label;
    static Image icon;
    static Object owner;
    static float hideAt = -1f;

    public static void Show(Object who, string text)
    {
        if (root == null) Build();   // đổi scene → canvas cũ bị hủy → dựng lại
        owner = who;
        hideAt = -1f;
        Apply(text);
    }

    /// Hiện vài giây rồi tự ẩn (không có "chủ" → Hide của vùng khác không tắt nhầm)
    public static void ShowTimed(string text, float seconds)
    {
        if (root == null) Build();
        owner = null;
        hideAt = Time.unscaledTime + seconds;
        Apply(text);
    }

    public static void Hide(Object who)
    {
        if (root == null || who == null || owner != who) return;
        owner = null;
        root.SetActive(false);
    }

    internal static void Tick()
    {
        if (owner == null && hideAt > 0f && Time.unscaledTime >= hideAt) { hideAt = -1f; root.SetActive(false); }
    }

    static void Apply(string text)
    {
        bool hasKey = text.Contains("[E]");
        string lab = text;
        if (hasKey)
        {
            bool hold = text.StartsWith("Giữ");
            int i = text.IndexOf(" để ");
            lab = i >= 0 ? text.Substring(i + 4) : text.Replace("Bấm", "").Replace("[E]", "").Trim();
            if (lab.Length > 0) lab = char.ToUpper(lab[0]) + lab.Substring(1);
            if (hold) lab += " <size=75%><color=#B8AE9C>(giữ)</color></size>";
            icon.sprite = PickIcon(lab.ToLower());
        }
        keyBox.SetActive(hasKey);
        icon.gameObject.SetActive(hasKey && icon.sprite != null);
        if (label.text != lab) label.text = lab;
        if (!root.activeSelf) root.SetActive(true);
    }

    static Sprite PickIcon(string s)
    {
        string n = s.Contains("trò chuyện") || s.Contains("nói") || s.Contains("hỏi") ? "IconTroChuyen"
                 : s.Contains("cửa") || s.Contains("vào") || s.Contains("chạy") ? "IconCua"
                 : s.Contains("giao") || s.Contains("hàng") || s.Contains("rương") || s.Contains("thùng") ? "IconHang"
                 : s.Contains("xem") || s.Contains("đọc") || s.Contains("kiểm tra") ? "IconXem"
                 : "IconNhat";
        return Resources.Load<Sprite>("UIThoai/" + n);
    }

    static void Build()
    {
        root = new GameObject("[InteractPrompt]", typeof(Canvas), typeof(CanvasScaler));
        root.AddComponent<InteractPromptTimer>();
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;   // dưới menu tạm dừng (10) và bảng lựa chọn (15)
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // mượn font có dấu tiếng Việt của UI sẵn trong scene (ưu tiên font của bảng thoại)
        TMP_FontAsset font = null;
        foreach (var t in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (font == null || t.font.name.Contains("NotoSerif")) font = t.font;

        // thanh nền bo tròn, co giãn theo độ dài chữ
        var bg = new GameObject("Nen", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        bg.transform.SetParent(root.transform, false);
        var rt = (RectTransform)bg.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -60f);    // ngay dưới tâm ngắm; khung thông báo QuestUI nằm ngay bên dưới (đỉnh ở y=430 tính từ đáy)
        var bgImg = bg.GetComponent<Image>();
        bgImg.sprite = Resources.Load<Sprite>("UIThoai/NenGoiY");
        bgImg.type = Image.Type.Sliced;
        bgImg.color = bgImg.sprite != null ? Color.white : new Color(0.125f, 0.145f, 0.185f, 0.94f);
        bgImg.raycastTarget = false;
        var layout = bg.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 28, 10, 10);
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = bg.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // phím E: ô vuông bo trắng, chữ đen đậm
        keyBox = new GameObject("PhimE", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        keyBox.transform.SetParent(bg.transform, false);
        var keyImg = keyBox.GetComponent<Image>();
        keyImg.sprite = Resources.Load<Sprite>("UIThoai/PhimE");
        keyImg.type = Image.Type.Sliced;
        keyImg.raycastTarget = false;
        var keyLe = keyBox.GetComponent<LayoutElement>();
        keyLe.preferredWidth = keyLe.preferredHeight = 46;
        var keyTxt = new GameObject("E", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        keyTxt.transform.SetParent(keyBox.transform, false);
        var krt = keyTxt.rectTransform; krt.anchorMin = Vector2.zero; krt.anchorMax = Vector2.one; krt.offsetMin = krt.offsetMax = Vector2.zero;
        if (font != null) keyTxt.font = font;
        keyTxt.text = "E";
        keyTxt.fontSize = 26;
        keyTxt.fontStyle = FontStyles.Bold;
        keyTxt.color = new Color(0.12f, 0.12f, 0.13f);
        keyTxt.alignment = TextAlignmentOptions.Center;
        keyTxt.raycastTarget = false;

        // icon hành động (nét vàng)
        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        iconGo.transform.SetParent(bg.transform, false);
        icon = iconGo.GetComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var ile = iconGo.GetComponent<LayoutElement>();
        ile.preferredWidth = ile.preferredHeight = 34;

        var txt = new GameObject("Chu", typeof(RectTransform));
        txt.transform.SetParent(bg.transform, false);
        label = txt.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = 30;
        label.color = new Color(0.94f, 0.92f, 0.88f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        UIPopIn.Add(bg, 0f, -8f);
        root.SetActive(false);
    }
}

/// Tắt gợi ý ShowTimed khi hết giờ (InteractPrompt là static nên cần 1 MonoBehaviour chạy Update)
class InteractPromptTimer : MonoBehaviour
{
    void Update() => InteractPrompt.Tick();
}
