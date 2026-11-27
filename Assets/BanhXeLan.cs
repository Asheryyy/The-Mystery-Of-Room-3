using UnityEngine;

/// <summary>
/// Bánh xe lăn theo quãng đường xe đi được (xe do Timeline di chuyển, vd: xe GoodEnd).
/// Gắn vào object gốc đang được di chuyển (GE_Xe), kéo 4 bánh vào Banh. Tâm mỗi bánh phải nằm ở trục bánh.
/// </summary>
public class BanhXeLan : MonoBehaviour
{
    [SerializeField] private Transform[] banh;

    Vector3 viTriTruoc;
    float banKinh;

    void OnEnable()
    {
        viTriTruoc = transform.position;
        // bán kính thật = nửa đường kính lớn nhất của bánh trên thế giới
        banKinh = 0f;
        foreach (var b in banh)
        {
            var r = b != null ? b.GetComponent<Renderer>() : null;
            if (r != null) banKinh = Mathf.Max(banKinh, Mathf.Max(r.bounds.size.y, Mathf.Max(r.bounds.size.x, r.bounds.size.z)) * 0.5f);
        }
        if (banKinh < 0.05f) banKinh = 0.35f;
    }

    void LateUpdate()
    {
        Vector3 d = transform.position - viTriTruoc;
        viTriTruoc = transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 1e-8f || d.sqrMagnitude > 4f) return; // đứng yên / bị dịch chuyển tức thời → không lăn
        // lăn không trượt (hệ tay trái của Unity): xoay quanh up × v → đỉnh bánh tiến về phía xe chạy
        Vector3 omega = Vector3.Cross(Vector3.up, d) / banKinh;
        float goc = omega.magnitude * Mathf.Rad2Deg;
        foreach (var b in banh) if (b != null) b.Rotate(omega.normalized, goc, Space.World);
    }
}
