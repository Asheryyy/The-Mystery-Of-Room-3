using UnityEngine;

/// <summary>
/// Người chơi bước vào vùng trigger của NPC → bật Trigger "Chao" trên Animator (vd: vẫy tay chào)
/// và (tuỳ chọn) quay mặt ra phía người chơi; người chơi đi khỏi → quay về hướng ban đầu (vd: lau tủ chén).
/// Gắn cùng object có Animator + collider Is Trigger (vd: NVnu2 ở quán trà đá).
/// </summary>
[RequireComponent(typeof(Animator))]
public class NpcChaoKhiGan : MonoBehaviour
{
    [SerializeField] private string triggerName = "Chao";
    [Tooltip("Chào xong bao lâu (giây) mới chào lại lần nữa")]
    [SerializeField] private float cooldown = 20f;
    [Tooltip("Quay mặt ra phía người chơi khi lại gần, đi khỏi thì quay về hướng cũ")]
    [SerializeField] private bool quayRaNguoiChoi = true;
    [Tooltip("Độ/giây")]
    [SerializeField] private float tocDoQuay = 180f;
    [Tooltip("Người chơi ra xa hơn khoảng này (m) thì coi như đã đi, quay lại làm việc")]
    [SerializeField] private float banKinhRoi = 3f;

    Animator anim;
    float lastTime = -999f;
    Transform player;
    Quaternion huongGoc;

    void Awake()
    {
        anim = GetComponent<Animator>();
        huongGoc = transform.rotation;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.transform;
        if (Time.time - lastTime < cooldown) return;
        lastTime = Time.time;
        anim.SetTrigger(triggerName);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) player = null;
    }

    void Update()
    {
        // OnTriggerExit không chạy khi Player bị tắt (cutscene) hay bị dịch chuyển → tự kiểm khoảng cách
        if (player != null && (!player.gameObject.activeInHierarchy ||
            Vector3.Distance(player.position, transform.position) > banKinhRoi)) player = null;
        anim.SetBool("Gan", player != null); // Animator: đứng yên nhìn người chơi thay vì làm việc tiếp
        if (!quayRaNguoiChoi) return;
        Quaternion dich = huongGoc;
        if (player != null)
        {
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) dich = Quaternion.LookRotation(d);
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, dich, tocDoQuay * Time.deltaTime);
    }
}
