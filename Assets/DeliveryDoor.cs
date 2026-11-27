using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using System.Collections;

/// <summary>
/// Cửa căn hộ nhận hàng: bấm E (đã lấy hàng ở kho) → NPC nói chuyện → đánh dấu đã giao.
/// Gắn vào object RỖNG có Collider (Is Trigger) trước cửa — đừng gắn thẳng vào cửa
/// (cửa cần collider thường để chặn người).
/// clueId: ghi nhận thông tin NPC tiết lộ (vd: "doi_2_chu") — dùng làm điều kiện cho
/// ClueItem / ChoiceEvent về sau giống manh mối nhặt được.
/// </summary>
public class DeliveryDoor : MonoBehaviour
{
    [SerializeField] private DeliveryDay day;
    [Tooltip("Số thứ tự đơn trong DeliveryDay (0 = đơn đầu tiên)")]
    [SerializeField] private int orderIndex;
    [SerializeField] private string hintText = "Bấm [E] để giao hàng";
    [SerializeField] private string wrongBoxText = "Không phải hàng của nhà này";

    [Header("=== NPC ===")]
    [Tooltip("NPC đứng trước cửa (TẮT sẵn, KHÔNG để điểm giao làm con của NPC): hiện khi nhặt đúng thùng của nhà này, ẩn sau khi giao xong")]
    [SerializeField] private GameObject npc;
    [Tooltip("NPC nói khi nhận hàng (chi tiết bất thường nằm ở đây)")]
    [SerializeField] private DialogueLine[] deliverLines;
    [Tooltip("Ghi nhận thông tin này như 1 manh mối (để trống = không)")]
    [SerializeField] private string clueId;

    [Header("=== CACH XUAT HIEN (để trống hết = NPC đứng chờ sẵn từ lúc nhặt thùng) ===")]
    [Tooltip("Bản lề cửa nhà (cha của cánh cửa, giống DoorOpen): cầm hàng tới gần → cửa mở lộ NPC đứng BÊN TRONG cửa, giao xong cửa đóng")]
    [SerializeField] private Transform doorHinge;
    [Tooltip("Góc mở (độ). Âm = mở chiều ngược lại")]
    [SerializeField] private float doorAngle = 90f;
    [Tooltip("Hù: cầm hàng tới gần → NPC hiện ra SAU LƯNG người chơi, cách chừng này mét (0 = tắt)")]
    [SerializeField] private float appearBehind = 0f;
    [Tooltip("Tiếng cửa kẽo kẹt / tiếng hù lúc NPC xuất hiện (để trống = không)")]
    [SerializeField] private AudioSource appearSound;
    [Tooltip("NPC ĐI BỘ từ điểm này (trong nhà sau cánh cửa / cuối hành lang) tới chỗ đứng đã đặt sẵn trong scene; giao xong đi ngược về rồi ẩn. " +
             "Animator cần Bool \"Walking\" (Tools → Tạo Animator NPC (Đứng ⇄ Đi)). Có điểm này thì bỏ qua Appear Behind")]
    [SerializeField] private Transform walkFrom;
    [Tooltip("m/giây")]
    [SerializeField] private float walkSpeed = 1.1f;
    [Tooltip("NPC vẫn đứng chờ sẵn như cũ, GIAO XONG thì đi bộ tới điểm này (trước cửa nhà / trong quán) rồi mới ẩn. " +
             "Có Door Hinge: tới nơi mở cửa → bước vào theo hướng mũi tên xanh (trục Z) của điểm → ẩn → đóng cửa. Có Walk From thì bỏ qua")]
    [SerializeField] private Transform leaveTo;

    [Header("=== GO CUA ===")]
    [Tooltip("NPC không đứng chờ sẵn: cầm đúng hàng tới cửa phải bấm E gõ cửa, chờ một lúc NPC mới từ điểm Walk From (cửa nhà) đi ra")]
    [SerializeField] private bool knockFirst;
    [SerializeField] private string knockHint = "Bấm [E] để gõ cửa";
    [Tooltip("Tiếng gõ cửa (Output = SFX)")]
    [SerializeField] private AudioSource knockSound;
    [Tooltip("Gõ xong chờ bao lâu NPC mới ra (giây)")]
    [SerializeField] private float knockWait = 2.5f;

    [Header("=== SAU KHI GIAO ===")]
    [Tooltip("Bật các object này (vd: NPC đứng ở cửa → ẩn, cửa đóng lại...)")]
    [SerializeField] private GameObject[] activateOnDelivered;
    [SerializeField] private UnityEvent onDelivered;

    bool playerNearby, busy, npcShown, moving, told, knocked, knocking;
    static readonly System.Collections.Generic.HashSet<DeliveryDoor> near = new System.Collections.Generic.HashSet<DeliveryDoor>();
    static DeliveryDoor busyDoor;   // null kiểu Unity khi cửa bị hủy giữa chừng (đổi scene) → không kẹt khóa
    /// Đang trong lúc giao hàng (đưa hàng + NPC nói) → DialogueManager.PlayerBusy khóa người chơi
    public static bool AnyBusy => busyDoor != null;
    Quaternion doorClosed;
    Coroutine doorMove;
    Vector3 standPos;
    Quaternion standRot;
    Animator npcAnim;
    GuardTraining npcActivity;   // NPC đang chạy chơi / tập võ: tự lo quay mặt khi người chơi lại gần

    // vùng bấm E tối thiểu ~2.5m (mét thật, đã tính scale) — nhỏ quá phải dí sát mặt NPC mới bấm được
    void Awake()
    {
        if (doorHinge != null) doorClosed = doorHinge.localRotation;
        if (npc != null)
        {
            standPos = npc.transform.position;
            standRot = npc.transform.rotation;
            npcAnim = npc.GetComponentInChildren<Animator>(true);
            npcActivity = npc.GetComponent<GuardTraining>();
        }
        if (!TryGetComponent(out BoxCollider box)) return;
        Vector3 s = transform.lossyScale;
        box.size = new Vector3(Mathf.Max(box.size.x, 2.5f / Mathf.Abs(s.x)),
                               Mathf.Max(box.size.y, 2f / Mathf.Abs(s.y)),
                               Mathf.Max(box.size.z, 2.5f / Mathf.Abs(s.z)));
    }

    bool Waiting() => day != null && day.IsRunning && !day.IsDelivered(orderIndex);
    bool HoldingMine() => day.Carrying == orderIndex;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || !Waiting()) return;
        playerNearby = true;
        told = false;
        near.Add(this);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) { playerNearby = false; near.Remove(this); }
    }

    void Update()
    {
        // tay không / cầm nhầm → báo 1 lần. Vùng nhà bên chồng lên vùng nhà đúng (hành lang hẹp) → không báo nhầm
        if (playerNearby && !told && Waiting() && !HoldingMine() && QuestUI.Instance != null)
        {
            told = true;
            bool atRightDoor = false;
            foreach (DeliveryDoor d in near) if (d.Waiting() && d.HoldingMine()) atRightDoor = true;
            // tay không → im lặng cho đỡ vướng khi đi ngang; chỉ báo khi cầm nhầm hàng nhà khác
            if (day.Carrying >= 0 && !atRightDoor) QuestUI.Instance.ShowNotification($"{wrongBoxText} (đang cầm hàng {day.OrderApartment(day.Carrying)})");
        }

        bool canAct = playerNearby && !busy && !moving && Waiting() && HoldingMine()
                      && !DialogueManager.PlayerBusy && Facing();
        bool canKnock = canAct && knockFirst && !knocked && !knocking;
        bool ready = canAct && (!knockFirst || (knocked && npcShown));
        if (canKnock) InteractPrompt.Show(this, knockHint);
        else if (ready) InteractPrompt.Show(this, hintText);
        else InteractPrompt.Hide(this);
        if (!Keyboard.current.eKey.wasPressedThisFrame) return;
        if (canKnock) StartCoroutine(Knock());
        else if (ready) StartCoroutine(DeliverRoutine());
    }

    IEnumerator Knock()
    {
        knocking = true;
        if (knockSound != null) knockSound.Play();
        yield return new WaitForSeconds(knockWait);
        knocked = true;   // LateUpdate thấy → Appear: NPC từ cửa (Walk From) đi ra
        knocking = false;
    }

    void OnDisable()
    {
        InteractPrompt.Hide(this);
        near.Remove(this);
        if (busyDoor == this) busyDoor = null;   // bị tắt giữa lúc giao → coroutine dừng, đừng khóa người chơi mãi
    }

    // vùng bấm rộng chồng lên thang máy/cửa khác → phải nhìn về phía NPC mới giao (kẻo bấm E đi thang máy cũng giao luôn)
    bool Facing()
    {
        Camera cam = Camera.main;
        if (cam == null) return true;
        Vector3 to = (npc != null ? npc.transform.position : transform.position) - cam.transform.position;
        Vector3 fwd = cam.transform.forward;
        to.y = fwd.y = 0f;
        return to.sqrMagnitude < 0.01f || Vector3.Angle(fwd, to) < 60f;
    }

    // tự bật/tắt theo trạng thái → đúng cả sau khi tải save
    void LateUpdate()
    {
        if (npc == null || day == null) return;
        // mở cửa / hù sau lưng: chờ người chơi tới gần mới xuất hiện (đã hiện rồi thì ở lại tới khi giao xong)
        bool whenNear = (doorHinge != null && !GoesIn) || appearBehind > 0f || walkFrom != null || knockFirst;
        bool show = busy || (Waiting() && HoldingMine() && (!whenNear || (knockFirst ? knocked : playerNearby) || npcShown));
        // chỉ bật/tắt lúc đổi trạng thái → ngày sau dùng lại NPC này không bị ngày trước giành tắt
        if (show != npcShown) SetNpc(show);
        if (npcShown && !moving && npc.activeInHierarchy && (npcActivity == null || !npcActivity.enabled)) FacePlayer();
    }

    // đứng chờ / nói chuyện thì xoay người theo người chơi, khỏi đứng đơ nhìn 1 hướng
    void FacePlayer()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Transform t = npc.transform;
        t.rotation = Quaternion.Slerp(t.rotation, FlatLook(cam.transform.position - t.position, t.rotation), Time.deltaTime * 4f);
    }

    void SetNpc(bool show)
    {
        npcShown = show;
        if (npc == null) return;
        if (show && appearBehind > 0f && walkFrom == null) PlaceBehindPlayer();
        if (show && appearSound != null) appearSound.Play();
        // đứng chờ sẵn (không mở cửa/đi ra) → hiện ngay; lúc giao xong mới chạy Leave để đi vào
        bool animated = walkFrom != null || (show ? doorHinge != null && !GoesIn : doorHinge != null || GoesIn);
        if (!animated)
        {
            npc.SetActive(show);
            if (!show) npc.transform.rotation = standRot;   // FacePlayer đã xoay → trả hướng cũ cho lần sau
            return;
        }
        if (doorMove != null) StopCoroutine(doorMove);
        doorMove = StartCoroutine(show ? Appear() : Leave());
    }

    // hiện ở điểm xuất phát → mở cửa → đi tới chỗ đứng → quay mặt về người chơi
    IEnumerator Appear()
    {
        moving = walkFrom != null;
        // gõ cửa: NPC đứng ngay trước cánh cửa (hành lang không có phòng thật phía sau) → mở cửa xong mới hiện
        bool showAfterOpen = knockFirst && doorHinge != null;
        if (!showAfterOpen) npc.SetActive(true);
        if (walkFrom != null)
        {
            Vector3 start = walkFrom.position;
            start.y = standPos.y;   // giữ độ cao sàn của chỗ đứng (điểm xuất phát đặt cao thấp không sao)
            npc.transform.SetPositionAndRotation(start, FlatLook(standPos - start, npc.transform.rotation));
        }
        if (doorHinge != null) yield return SwingDoor(true);
        if (showAfterOpen) npc.SetActive(true);
        if (walkFrom != null)
        {
            yield return WalkTo(standPos);
            Camera cam = Camera.main;
            Quaternion from = npc.transform.rotation;
            Quaternion to = cam != null ? FlatLook(cam.transform.position - standPos, standRot) : standRot;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                npc.transform.rotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
            npc.transform.rotation = to;
        }
        moving = false;
    }

    // đi ngược về điểm xuất phát → đóng cửa → ẩn
    IEnumerator Leave()
    {
        if (npcActivity != null) npcActivity.enabled = false;   // không để GuardTraining kéo NPC về waypoint / quay theo người chơi lúc đang đi vào
        Transform back = GoesIn ? leaveTo : walkFrom;
        if (back != null && npc.activeSelf) { moving = true; yield return WalkTo(back.position); }
        if (GoesIn && doorHinge != null && npc.activeSelf)
        {
            yield return SwingDoor(true);
            yield return WalkTo(leaveTo.position + leaveTo.forward * 0.6f);   // bước qua khung cửa vào trong
            npc.SetActive(false);
        }
        if (knockFirst) npc.SetActive(false);   // đứng ở khung cửa tối → khuất vào trong rồi mới đóng cửa
        if (doorHinge != null) yield return SwingDoor(false);
        npc.SetActive(false);
        npc.transform.SetPositionAndRotation(standPos, standRot);   // trả chỗ/hướng cũ cho lần sau / save
        if (npcActivity != null) npcActivity.enabled = true;
        moving = false;
    }

    // shortcut: đi thẳng, không NavMesh — giữa điểm xuất phát và chỗ đứng phải trống, cần né vật cản thì đổi sang NavMeshAgent
    IEnumerator WalkTo(Vector3 target)
    {
        SetWalking(true);
        Transform t = npc.transform;
        target.y = t.position.y;
        while ((target - t.position).sqrMagnitude > 0.0025f)
        {
            t.rotation = Quaternion.Slerp(t.rotation, FlatLook(target - t.position, t.rotation), Time.deltaTime * 8f);
            t.position = Vector3.MoveTowards(t.position, target, walkSpeed * Time.deltaTime);
            yield return null;
        }
        t.position = target;
        SetWalking(false);
    }

    bool GoesIn => walkFrom == null && leaveTo != null;

    void SetWalking(bool on)
    {
        if (npcAnim == null || npcAnim.runtimeAnimatorController == null) return;
        // layer thân trên (vẫy tay, bưng tô...) đè lên tay lúc đi → tắt khi đi để tay đánh theo bước
        for (int i = 1; i < npcAnim.layerCount; i++) npcAnim.SetLayerWeight(i, on ? 0f : 1f);
        foreach (AnimatorControllerParameter p in npcAnim.parameters)
            if (p.name == "Walking" && p.type == AnimatorControllerParameterType.Bool) { npcAnim.SetBool("Walking", on); return; }
    }

    static Quaternion FlatLook(Vector3 dir, Quaternion fallback)
    {
        dir.y = 0f;
        return dir.sqrMagnitude < 1e-4f ? fallback : Quaternion.LookRotation(dir);
    }

    void PlaceBehindPlayer()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 back = -cam.transform.forward;
        back.y = 0f;
        if (back.sqrMagnitude < 0.01f) return;
        back.Normalize();
        // sau lưng là tường → đứng sát tường chứ không chui vào trong tường
        float d = appearBehind;
        if (Physics.Raycast(cam.transform.position, back, out RaycastHit hit, d, ~0, QueryTriggerInteraction.Ignore))
            d = Mathf.Max(0.5f, hit.distance - 0.4f);
        Vector3 pos = cam.transform.position + back * d;
        pos.y = npc.transform.position.y; // giữ độ cao sàn đã đặt sẵn trong scene
        npc.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-back));
        ScareEffect.Trigger();
    }

    // mở: NPC (đứng sẵn sau cánh cửa) hiện trước rồi cửa mở ra; đóng: cửa khép xong NPC mới ẩn (Appear/Leave lo bật/tắt NPC)
    IEnumerator SwingDoor(bool open)
    {
        Quaternion from = doorHinge.localRotation;
        // xoay quanh trục đứng của cha (cửa xuất từ Blender hay bị xoay 270° X → trục Y riêng nằm ngang)
        Quaternion to = open ? Quaternion.Euler(0f, doorAngle, 0f) * doorClosed : doorClosed;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            doorHinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        doorHinge.localRotation = to;
    }

    IEnumerator DeliverRoutine()
    {
        busy = true;
        busyDoor = this;
        playerNearby = false;
        near.Remove(this);
        if (QuestUI.Instance != null) QuestUI.Instance.ShowNotification("Đã giao " + day.OrderLabel(orderIndex));

        // đưa hàng → thùng trên tay biến mất ngay (đơn cuối: DeliveryDay tự chờ thoại xong mới chốt ngày)
        day.Deliver(orderIndex);
        if (!string.IsNullOrEmpty(clueId)) ClueItem.MarkFound(clueId);
        foreach (GameObject go in activateOnDelivered)
            if (go != null) go.SetActive(true);

        if (deliverLines != null && deliverLines.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(deliverLines);
            yield return null;
            while (DialogueManager.Instance.IsActive) yield return null;
        }

        onDelivered?.Invoke();
        busy = false;
        if (busyDoor == this) busyDoor = null;
        // giao xong → NPC vào nhà luôn (không chờ LateUpdate)
        SetNpc(false);
    }

    // chơi lại từ đầu → reset (giống ClueItem)
    void OnDestroy()
    {
        if (!string.IsNullOrEmpty(clueId)) ClueItem.ForgetFound(clueId);
    }
}
