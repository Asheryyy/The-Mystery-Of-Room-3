using UnityEngine;

/// <summary>
/// Bảo vệ ngồi ghế (layer "Ngoi" đè lên Idle đứng). Ngày giao hàng: người chơi cầm đúng hàng của bảo vệ lại gần
/// → bảo vệ đứng dậy (layer ngồi mờ dần về 0), quay mặt ra nhận hàng; giao xong + người chơi đi khỏi → ngồi xuống lại.
/// Gắn vào NVbaove.
/// </summary>
[RequireComponent(typeof(Animator))]
public class BaoVeDungNhanHang : MonoBehaviour
{
    [SerializeField] private DeliveryDay day;
    [Tooltip("Số thứ tự đơn hàng của bảo vệ trong DeliveryDay")]
    [SerializeField] private int donSo = 2;
    [Tooltip("Người chơi cầm hàng lại gần trong khoảng này (m) thì đứng dậy")]
    [SerializeField] private float banKinh = 4f;
    [SerializeField] private string layerNgoi = "Ngoi";
    [Tooltip("Thời gian đứng dậy / ngồi xuống (giây)")]
    [SerializeField] private float thoiGian = 0.9f;
    [SerializeField] private float tocDoQuay = 120f;
    [Tooltip("Đứng dậy thì bước ra trước ghế bao nhiêu mét (theo hướng đang ngồi) để không đứng lọt trong ghế")]
    [SerializeField] private float buocRa = 0.55f;

    Animator anim;
    int layer;
    float dung; // 0 = ngồi, 1 = đứng
    Quaternion huongGoc;
    Vector3 viTriNgoi, viTriDung;
    Transform player;

    void Awake()
    {
        anim = GetComponent<Animator>();
        layer = anim.GetLayerIndex(layerNgoi);
        huongGoc = transform.rotation;
        viTriNgoi = transform.position;
        Vector3 truoc = huongGoc * Vector3.forward; truoc.y = 0f;
        viTriDung = viTriNgoi + truoc.normalized * buocRa;
        // đứng trên sàn thật (lúc ngồi gốc nhân vật hạ thấp theo ghế)
        if (Physics.Raycast(viTriDung + Vector3.up * 1f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            viTriDung.y = hit.point.y;
    }

    void Update()
    {
        if (layer < 0 || day == null) return;
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p == null) return; player = p.transform; }

        bool gan = player.gameObject.activeInHierarchy && Vector3.Distance(player.position, transform.position) <= banKinh;
        // cầm đúng hàng của mình tới gần → đứng; đang nói chuyện lúc giao (hàng đã rời tay) thì vẫn đứng tới khi người chơi đi
        bool muonDung = gan && ((day.IsRunning && day.Carrying == donSo) || (dung > 0f && (DialogueManager.PlayerBusy || day.IsDelivered(donSo))));
        dung = Mathf.MoveTowards(dung, muonDung ? 1f : 0f, Time.deltaTime / thoiGian);
        float k = Mathf.SmoothStep(0f, 1f, dung);
        anim.SetLayerWeight(layer, 1f - k);
        transform.position = Vector3.Lerp(viTriNgoi, viTriDung, k);

        Quaternion dich = huongGoc;
        if (dung > 0.5f)
        {
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) dich = Quaternion.LookRotation(d);
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, dich, tocDoQuay * Time.deltaTime);
    }
}
