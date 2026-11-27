using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Mấy tên giang hồ đứng quay mặt vào tường nói chuyện ở hẻm đầu game.
/// Người chơi lại gần (banKinh) → quay ra, cảnh cáo; nói xong quay vào tường tiếp.
/// Đã bị cảnh cáo mà còn lại gần (đi ra rồi quay lại, hoặc tiến sát hơn banKinhDanh) → lao tới đánh (ChaserEnemy), tỉnh lại ở diemHoiSinh.
/// Đã vào được chung cư (xong quest anKhiXongQuest) thì ẩn luôn. Có lưu trạng thái đã cảnh cáo.
/// Gắn vào object rỗng đặt giữa nhóm giang hồ.
/// </summary>
public class GiangHoHem : MonoBehaviour, ISaveable
{
    [SerializeField] private Transform[] giangHo;
    [SerializeField] private Animator[] anim;
    [SerializeField] private float banKinh = 5f;
    [Tooltip("Đã bị cảnh cáo mà tiến sát hơn khoảng này → bị đánh luôn")]
    [SerializeField] private float banKinhDanh = 3f;
    [SerializeField] private DialogueLine[] loiThoai;
    [Tooltip("Tỉnh dậy nói gì")]
    [SerializeField] private DialogueLine[] loiTinhDay;
    [SerializeField] private string anKhiXongQuest = "tim_loi_vao";

    [Header("=== BI DANH ===")]
    [Tooltip("Chỗ tỉnh dậy (đầu hẻm, chỗ bắt đầu game)")]
    [SerializeField] private Transform diemHoiSinh;
    [Tooltip("Ảnh đen phủ màn hình (vd: fadeImage của KnockoutEvent)")]
    [SerializeField] private Image manDen;
    [SerializeField] private AudioSource tiengDanh;
    [Tooltip("Tên lao tới đánh (ChaserEnemy để TẮT sẵn, On Caught → GiangHoHem.BiBat)")]
    [SerializeField] private ChaserEnemy[] keDuoi;
    [Tooltip("Người chơi chạy xa hơn khoảng này thì thôi đuổi, về chỗ cũ")]
    [SerializeField] private float boCuocKhiXa = 18f;

    bool daCanhCao, dangDien, daRaXa, biBat;
    Transform player;
    Quaternion[] huongGoc;
    Vector3[] viTriGoc;

    public string CaptureState() => daCanhCao ? "1" : "0";
    public void RestoreState(string s) => daCanhCao = s == "1";

    void Awake()
    {
        huongGoc = new Quaternion[giangHo.Length];
        viTriGoc = new Vector3[giangHo.Length];
        for (int i = 0; i < giangHo.Length; i++) { huongGoc[i] = giangHo[i].rotation; viTriGoc[i] = giangHo[i].position; }
    }

    void Update()
    {
        if (dangDien) return;
        if (QuestManager.Instance != null && QuestManager.Instance.IsCompleted(anKhiXongQuest)) { An(); return; }
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p == null) return; player = p.transform; }
        if (DialogueManager.PlayerBusy || !player.gameObject.activeInHierarchy) return;

        float d = Vector3.Distance(player.position, transform.position);
        if (d > banKinh) { daRaXa = true; return; }
        if (!daCanhCao) StartCoroutine(CanhCao());
        else if (daRaXa || d <= banKinhDanh) StartCoroutine(Danh());
    }

    void An()
    {
        foreach (var g in giangHo) if (g != null) g.gameObject.SetActive(false);
        enabled = false;
    }

    IEnumerator Quay(bool raNguoiChoi, float thoiGian)
    {
        var from = new Quaternion[giangHo.Length];
        for (int i = 0; i < giangHo.Length; i++) from[i] = giangHo[i].rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / thoiGian)
        {
            for (int i = 0; i < giangHo.Length; i++)
            {
                Quaternion dich = huongGoc[i];
                if (raNguoiChoi)
                {
                    Vector3 d = player.position - giangHo[i].position; d.y = 0f;
                    if (d.sqrMagnitude < 0.01f) continue;
                    dich = Quaternion.LookRotation(d);
                }
                giangHo[i].rotation = Quaternion.Slerp(from[i], dich, Mathf.SmoothStep(0f, 1f, t));
            }
            yield return null;
        }
    }

    IEnumerator CanhCao()
    {
        dangDien = true;
        yield return Quay(true, 0.5f);
        DialogueManager.Instance.StartDialogue(loiThoai);
        yield return null;
        while (DialogueManager.Instance.IsActive) yield return null;
        daCanhCao = true;
        daRaXa = false; // người chơi đang đứng trong vùng: phải đi ra rồi quay lại (hoặc tiến sát) mới bị đánh
        yield return Quay(false, 0.8f); // quay vào tường nói chuyện tiếp
        dangDien = false;
    }

    // Đã bị cảnh cáo mà còn vào: tên có ChaserEnemy lao tới đấm (ChaserEnemy.onCaught → BiBat), tên còn lại quay ra nhìn
    IEnumerator Danh()
    {
        dangDien = true;
        biBat = false;
        foreach (var k in keDuoi) if (k != null) k.enabled = true;
        StartCoroutine(Quay(true, 0.3f));
        while (!biBat)
        {
            if (Vector3.Distance(player.position, transform.position) > boCuocKhiXa)
            {
                yield return VeCho(); // chạy thoát → bỏ cuộc, về chỗ cũ đứng tiếp
                daRaXa = false;
                dangDien = false;
                yield break;
            }
            yield return null;
        }

        GameObject p = player.gameObject;
        var cc = p.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false; // khóa di chuyển (PlayerMove bỏ qua khi CC tắt)
        yield return new WaitForSeconds(0.35f); // cho kịp vung tay

        // BỤP → rung camera → đen
        if (tiengDanh != null) tiengDanh.Play();
        Camera cam = Camera.main;
        Transform camT = cam != null ? cam.transform : null;
        Vector3 camGoc = camT != null ? camT.localPosition : Vector3.zero;
        for (float t = 0f; t < 0.2f && camT != null; t += Time.deltaTime)
        {
            camT.localPosition = camGoc + Random.insideUnitSphere * 0.15f;
            yield return null;
        }
        if (camT != null) camT.localPosition = camGoc;
        SetDen(1f);

        if (diemHoiSinh != null)
        {
            p.transform.SetPositionAndRotation(diemHoiSinh.position, Quaternion.Euler(0f, diemHoiSinh.eulerAngles.y, 0f));
            Physics.SyncTransforms();
        }
        foreach (var k in keDuoi) if (k != null) k.enabled = false;
        for (int i = 0; i < giangHo.Length; i++) giangHo[i].SetPositionAndRotation(viTriGoc[i], huongGoc[i]);
        SetSpeed(0f);
        foreach (var a in anim) if (a != null) a.Rebind(); // state Danh không có đường về → đặt lại đứng yên
        yield return new WaitForSeconds(2f);

        for (float t = 0f; t < 1f; t += Time.deltaTime / 2f) { SetDen(1f - t); yield return null; }
        SetDen(0f);
        if (cc != null) cc.enabled = true;
        if (loiTinhDay != null && loiTinhDay.Length > 0) DialogueManager.Instance.StartDialogue(loiTinhDay);
        daRaXa = false;
        dangDien = false;
    }

    /// Gọi từ ChaserEnemy → On Caught
    public void BiBat() => biBat = true;

    IEnumerator VeCho()
    {
        foreach (var k in keDuoi) if (k != null) k.enabled = false;
        SetSpeed(3f);
        bool conDi = true;
        while (conDi)
        {
            conDi = false;
            for (int i = 0; i < giangHo.Length; i++)
            {
                Vector3 d = viTriGoc[i] - giangHo[i].position; d.y = 0f;
                if (d.magnitude < 0.1f) continue;
                conDi = true;
                giangHo[i].rotation = Quaternion.RotateTowards(giangHo[i].rotation, Quaternion.LookRotation(d), 540f * Time.deltaTime);
                giangHo[i].position = Vector3.MoveTowards(giangHo[i].position, new Vector3(viTriGoc[i].x, giangHo[i].position.y, viTriGoc[i].z), 3f * Time.deltaTime);
            }
            yield return null;
        }
        SetSpeed(0f);
        yield return Quay(false, 0.6f);
    }

    void SetSpeed(float v)
    {
        foreach (var a in anim)
            if (a != null) foreach (var pr in a.parameters) if (pr.name == "Speed") a.SetFloat("Speed", v);
    }

    void SetDen(float a)
    {
        if (manDen == null) return;
        manDen.gameObject.SetActive(true);
        var c = manDen.color; c.a = a; manDen.color = c;
    }
}
