using UnityEngine;

/// <summary>
/// Micro animation: nhấp nhô lên xuống nhẹ (vd: mũi tên ▼ "bấm để tiếp" ở góc bảng thoại).
/// Cộng/trừ độ lệch tương đối → không đè vị trí do layout xếp.
/// </summary>
public class NhunNhay : MonoBehaviour
{
    [SerializeField] private float bienDo = 5f;
    [SerializeField] private float tocDo = 3f;

    RectTransform rt;
    float lechTruoc;

    void Awake() => rt = transform as RectTransform;

    void OnDisable()
    {
        if (rt != null) rt.anchoredPosition -= new Vector2(0f, lechTruoc);
        lechTruoc = 0f;
    }

    void Update()
    {
        if (rt == null) return;
        float lech = Mathf.Sin(Time.unscaledTime * tocDo) * bienDo;
        rt.anchoredPosition += new Vector2(0f, lech - lechTruoc);
        lechTruoc = lech;
    }
}
