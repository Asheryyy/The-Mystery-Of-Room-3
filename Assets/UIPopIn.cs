using UnityEngine;

/// <summary>
/// Micro animation cho UI: mỗi lần hiện (OnEnable) hoặc gọi Play() → mờ dần vào + trồi lên nhẹ + phóng từ 94% lên 100%.
/// Chạy theo unscaled time nên vẫn chạy khi game đang dừng (bảng lựa chọn, menu tạm dừng).
/// Thường không cần gắn tay: dùng UIPopIn.Add(go) trong code.
/// </summary>
[DisallowMultipleComponent]
public class UIPopIn : MonoBehaviour
{
    [SerializeField] private float duration = 0.2f;
    [SerializeField] private float fromScale = 0.94f;
    [SerializeField] private Vector2 fromOffset = new Vector2(0f, -14f);
    [Tooltip("Chờ bao lâu mới bắt đầu (để các nút hiện lần lượt)")]
    [SerializeField] private float delay = 0f;

    CanvasGroup cg;
    RectTransform rt;
    Vector2 appliedOffset;   // độ lệch đang cộng thêm vào vị trí (cộng/trừ tương đối → không đè vị trí do Layout Group xếp)
    float appliedScale = 1f;
    float t = 1f;
    bool init;

    public static UIPopIn Add(GameObject go, float delay = 0f, float offsetY = -14f, float fromScale = 0.94f)
    {
        if (go == null) return null;
        var p = go.GetComponent<UIPopIn>();
        if (p == null) p = go.AddComponent<UIPopIn>();
        p.delay = delay;
        p.fromOffset = new Vector2(0f, offsetY);
        p.fromScale = fromScale;
        return p;
    }

    /// Menu: các nút/thanh trượt/chữ trong panel hiện lần lượt từ trên xuống mỗi khi panel bật.
    /// Không dời vị trí (nút thường nằm trong Layout Group) và không phóng to nút có MenuButtonFx (nó tự phóng khi rê chuột).
    public static void Cascade(GameObject panel, float step = 0.05f)
    {
        if (panel == null) return;
        var items = new System.Collections.Generic.List<Transform>();
        foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
        {
            if (t == panel.transform) continue;
            if (t.GetComponent<UnityEngine.UI.Selectable>() != null ||
                (t.GetComponent<TMPro.TMP_Text>() != null && t.GetComponentInParent<UnityEngine.UI.Selectable>(true) == null))
                items.Add(t);
        }
        step = Mathf.Min(step, 0.5f / Mathf.Max(1, items.Count)); // panel nhiều mục (cài đặt) vẫn hiện xong trong ~0.5s
        for (int i = 0; i < items.Count; i++)
            Add(items[i].gameObject, i * step, 0f, items[i].GetComponent<MenuButtonFx>() != null ? 1f : 0.96f);
    }

    /// Gọi lại hiệu ứng (vd: thông báo đổi chữ khi đang hiện, sang câu thoại mới)
    public static void Replay(GameObject go)
    {
        var p = go != null ? go.GetComponent<UIPopIn>() : null;
        if (p != null && p.isActiveAndEnabled) p.Play();
    }

    void Init()
    {
        if (init) return;
        init = true;
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        rt = transform as RectTransform;
    }

    void OnEnable() => Play();
    void OnDisable() { if (init) { t = 1f; Apply(1f); } }

    public void Play()
    {
        Init();
        t = -delay / Mathf.Max(0.01f, duration);
        Apply(0f);
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
        Apply(Mathf.Clamp01(t));
    }

    void Apply(float k)
    {
        float e = 1f - (1f - k) * (1f - k) * (1f - k); // ease-out cubic
        cg.alpha = e;
        if (fromScale != 1f)
        {
            float sc = Mathf.LerpUnclamped(fromScale, 1f, e);
            transform.localScale *= sc / appliedScale;
            appliedScale = sc;
        }
        if (rt != null && fromOffset != Vector2.zero)
        {
            Vector2 off = fromOffset * (1f - e);
            rt.anchoredPosition += off - appliedOffset;
            appliedOffset = off;
        }
    }
}
