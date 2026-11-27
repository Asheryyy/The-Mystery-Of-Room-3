using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using System.Collections;

/// <summary>
/// Đặt vào cửa vào chung cư → player đứng ở cửa bấm E (hoặc bước vào) sẽ bị tele vào hành lang.
/// Có thể khóa tới khi nhận quest (requiredQuestId).
///
/// SETUP:
///   1. Tạo GameObject rỗng tên "TeleportZone_CuaVao"
///   2. Add Component → Box Collider → tick "Is Trigger"
///      Kéo rộng Collider vừa đủ cái cửa
///   3. Gán script TeleportZone này vào
///   4. Tạo GameObject rỗng tên "SpawnPoint_HanhLang"
///      Đặt nó ĐÚNG VỊ TRÍ muốn player xuất hiện trong hành lang
///   5. Kéo SpawnPoint_HanhLang vào field "Destination" trong Inspector
///   6. (Tuỳ chọn) Tạo Canvas + Image đen cho hiệu ứng fade
/// </summary>
public class TeleportZone : MonoBehaviour
{
    [Header("=== TELEPORT ===")]
    [Tooltip("Kéo GameObject SpawnPoint vào đây — player sẽ tele đến chỗ này")]
    [SerializeField] private Transform destination;

    [Tooltip("Xoay hướng nhìn của player sau khi tele (Y rotation). -1 = giữ nguyên hướng cũ")]
    [SerializeField] private float destinationYRotation = -1f;

    [Header("=== HIỆU ỨNG FADE ===")]
    [Tooltip("Có fade đen khi tele không? Trông mượt hơn nhiều")]
    [SerializeField] private bool useFade = true;

    [Tooltip("Image đen phủ toàn màn hình (tạo UI Image màu đen, để trong Canvas Sort Order cao)")]
    [SerializeField] private Image fadeImage;

    [Tooltip("Thời gian fade ra (giây)")]
    [SerializeField] private float fadeDuration = 0.4f;

    [Header("=== DIEU KIEN ===")]
    [Tooltip("TRUE = phải bấm E mới vào. FALSE = bước vào là tele luôn")]
    [SerializeField] private bool requirePressE = true;
    [SerializeField] private string hintText = "Bấm [E] để vào chung cư";
    [Tooltip("Phải nhận quest này rồi mới vào được (để trống = luôn mở)")]
    [SerializeField] private string requiredQuestId;
    [Tooltip("KHÓA cửa trong lúc đang làm quest này (vd: ve_phong — phải xem cái gương trước). Xong quest thì mở lại")]
    [SerializeField] private string lockedWhileQuestActive;
    [Tooltip("Hiện khi bấm E lúc cửa đang khóa")]
    [SerializeField] private string lockedText = "Cửa khóa rồi...";
    [Tooltip("Hiện ngay khi bước vào vùng lúc cửa còn khóa (vd: cửa sổ 302 trước khi cứu người). Để trống = không")]
    [SerializeField] private string lockedEnterText;
    [Tooltip("Đang làm quest này (vd: nghi_ngoi) thì phải có manh mối Clue Lock Id mới vào được (để trống = không dùng)")]
    [SerializeField] private string clueLockQuest;
    [Tooltip("Manh mối phải nhặt trước (vd: giay_im_lang — tờ giấy trước cửa)")]
    [SerializeField] private string clueLockId;
    [SerializeField] private string clueLockText = "Hình như có gì đó dưới chân cửa...";
    [Tooltip("Thêm các khóa kiểu trên cho ngày khác (vd: ngày 3 phải đọc tờ giấy dán trên cửa)")]
    [SerializeField] private ClueLock[] moreClueLocks;

    [System.Serializable]
    public class ClueLock
    {
        [Tooltip("Đang làm quest này thì khóa...")] public string quest;
        [Tooltip("...tới khi có manh mối này")] public string clueId;
        public string text = "Trên cửa có dán tờ giấy gì đó...";
    }
    [Tooltip("Các object chỉ hiện khi đã mở khóa (mũi tên, đèn, cánh cửa sáng...)")]
    [SerializeField] private GameObject[] showWhenUnlocked;

    [Header("=== SU KIEN ===")]
    [Tooltip("Gọi lúc màn hình đang đen, ngay sau khi dịch chuyển (vd: TimeOfDaySwitch.SetNight)")]
    [SerializeField] private UnityEvent onTeleported;
    [Tooltip("Gọi khi đã tới nơi và màn hình sáng lại (vd: bảng lựa chọn, cutscene, ClueBranch)")]
    [SerializeField] private UnityEvent onArrived;

    // Chạy hiệu ứng trên 1 object riêng luôn bật → dù On Teleported có tắt
    // chính cửa này (vd: cửa nằm trong phòng bị SetActive false) thì fade vẫn chạy hết
    static MonoBehaviour runner;
    static MonoBehaviour Runner
    {
        get
        {
            if (runner == null)
                runner = new GameObject("[TeleportRunner]").AddComponent<TeleportRunner>();
            return runner;
        }
    }

    // ──────────────────────────────────────────────
    private bool isTeleporting = false; // tránh tele 2 lần
    private GameObject playerInside;
    private bool unlocked;

    void Start()
    {
        // Ẩn fade image lúc đầu
        if (fadeImage != null)
            SetFadeAlpha(0f);
        SetUnlocked(IsUnlocked());
    }

    bool IsUnlocked()
    {
        if (QuestManager.Instance == null) return string.IsNullOrEmpty(requiredQuestId);
        if (QuestRunning(lockedWhileQuestActive) || ClueLocked()) return false; // đang làm quest đó / chưa nhặt manh mối → khóa
        return string.IsNullOrEmpty(requiredQuestId) || QuestManager.Instance.GetQuest(requiredQuestId) != null;
    }

    static bool QuestRunning(string id) =>
        !string.IsNullOrEmpty(id) && QuestManager.Instance != null &&
        QuestManager.Instance.GetQuest(id) is Quest q && q.isActive && !q.isCompleted;

    // lý do đang khóa vì chưa xem manh mối (null = không khóa)
    string ClueLockReason()
    {
        if (!string.IsNullOrEmpty(clueLockId) && QuestRunning(clueLockQuest) && !ClueItem.HasFound(clueLockId)) return clueLockText;
        if (moreClueLocks != null)
            foreach (ClueLock l in moreClueLocks)
                if (l != null && !string.IsNullOrEmpty(l.clueId) && QuestRunning(l.quest) && !ClueItem.HasFound(l.clueId)) return l.text;
        return null;
    }

    bool ClueLocked() => ClueLockReason() != null;

    // Cửa bị khóa tạm (đã từng mở được) → bấm E hiện lý do
    bool TemporarilyLocked() => QuestRunning(lockedWhileQuestActive) || ClueLocked();

    void SetUnlocked(bool value)
    {
        unlocked = value;
        foreach (GameObject go in showWhenUnlocked)
            if (go != null) go.SetActive(value);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = other.gameObject;
        if (TemporarilyLocked())
        {
            string why = ClueLockReason() ?? lockedText;
            if (QuestUI.Instance != null && !string.IsNullOrEmpty(why)) QuestUI.Instance.ShowNotification(why);
            return;
        }
        if (!unlocked && !string.IsNullOrEmpty(lockedEnterText) && QuestUI.Instance != null)
            QuestUI.Instance.ShowNotification(lockedEnterText);
        if (!unlocked || isTeleporting) return;
        if (destination == null)
        {
            Debug.LogWarning("[TeleportZone] Chưa gán Destination!", this);
            return;
        }

        if (requirePressE)
        {
            if (QuestUI.Instance != null) QuestUI.Instance.ShowNotification(hintText);
        }
        else Runner.StartCoroutine(DoTeleport(other.gameObject));
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = null;
    }

    void Update()
    {
        // Trạng thái khóa có thể đổi bất cứ lúc nào (nhận quest → mở, đang làm quest khóa → khóa)
        bool now = IsUnlocked();
        if (now != unlocked)
        {
            SetUnlocked(now);
            if (now && playerInside != null && requirePressE && QuestUI.Instance != null)
                QuestUI.Instance.ShowNotification(hintText);
            // đang đứng sẵn trong vùng lúc cửa vừa mở (không cần bấm E) → tele luôn
            if (now && playerInside != null && !requirePressE && !isTeleporting && destination != null)
                Runner.StartCoroutine(DoTeleport(playerInside));
        }

        if (!requirePressE || playerInside == null || isTeleporting || DialogueManager.PlayerBusy) return;
        if (!unlocked)
        {
            // bấm E vào cửa đang khóa tạm → nhắc lý do (vd: đọc tờ giấy trước)
            if (Keyboard.current.eKey.wasPressedThisFrame && TemporarilyLocked() && QuestUI.Instance != null)
                QuestUI.Instance.ShowNotification(ClueLockReason() ?? lockedText);
            return;
        }
        if (destination != null && Keyboard.current.eKey.wasPressedThisFrame)
            Runner.StartCoroutine(DoTeleport(playerInside));
    }

    // ──────────────────────────────────────────────

    private IEnumerator DoTeleport(GameObject player)
    {
        isTeleporting = true;
        playerInside = null; // đã rời cửa

        if (useFade && fadeImage != null)
        {
            // Fade ra đen
            yield return Fade(0f, 1f, fadeDuration);
        }

        // Màn hình đang đen → chạy event TRƯỚC khi dịch chuyển
        // (bật phòng, đổi trời...) để sàn nơi đến có sẵn collider, player không rơi xuyên.
        // Bọc try/catch: event lỗi cũng không được làm kẹt màn hình đen
        try { onTeleported?.Invoke(); }
        catch (System.Exception e) { Debug.LogException(e, this); }
        Physics.SyncTransforms();

        // ── Dịch chuyển player ──
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false; // tắt CC trước khi dịch chuyển

        player.transform.position = destination.position;

        // Xoay hướng nhìn nếu có chỉ định
        if (destinationYRotation >= 0f)
            player.transform.rotation = Quaternion.Euler(0f, destinationYRotation, 0f);
        Physics.SyncTransforms();

        // Kiểm tra có sàn dưới điểm đến không (in ra Console để dễ tìm lỗi rơi xuyên)
        if (Physics.Raycast(destination.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 5f,
                            ~0, QueryTriggerInteraction.Ignore))
            Debug.Log($"[TeleportZone] Sàn dưới {destination.name}: {hit.collider.name} (cách {hit.distance - 0.5f:0.00}m)", hit.collider);
        else
            Debug.LogWarning($"[TeleportZone] KHÔNG có sàn (collider) nào dưới {destination.name} trong 5m → player sẽ rơi!", destination);

        // Giữ CC tắt thêm vài frame physics để sàn (collider) của phòng vừa bật kịp có mặt
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        if (cc != null) cc.enabled = true;

        if (useFade && fadeImage != null)
        {
            // Fade trở lại sáng
            yield return Fade(1f, 0f, fadeDuration);
        }

        isTeleporting = false;

        // đã tới nơi + màn hình sáng lại → mới chạy event cần người chơi nhìn thấy
        // (bảng lựa chọn dừng thời gian: chạy trong lúc đang tele sẽ kẹt màn đen)
        try { onArrived?.Invoke(); }
        catch (System.Exception e) { Debug.LogException(e, this); }
    }

    // ──────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        SetFadeAlpha(from);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetFadeAlpha(Mathf.Lerp(from, to, elapsed / duration));
            yield return null;
        }
        SetFadeAlpha(to);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        fadeImage.color = new Color(c.r, c.g, c.b, alpha);
    }

    // Hiện trigger trong Scene view để dễ đặt
    void OnDrawGizmos()
    {
        if (destination == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, destination.position);
        Gizmos.DrawWireSphere(destination.position, 0.4f);
        Gizmos.DrawIcon(destination.position, "sv_icon_dot6_sml", true);
    }
}

/// Object rỗng chỉ để chạy coroutine của TeleportZone.
public class TeleportRunner : MonoBehaviour { }
