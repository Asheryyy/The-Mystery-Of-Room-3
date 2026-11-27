using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minigame nhỏ ở bồn cầu: đứng gần → GIỮ E để đi tiểu (thanh %), buông giữa chừng là dừng.
/// Xong thì nhân vật nói 1 câu (xoay vòng các câu), chờ cooldown mới đi lại được.
/// Gắn vào object có Collider (Is Trigger) quanh bồn cầu.
/// </summary>
public class DiTieu : MonoBehaviour
{
    [SerializeField] private float holdTime = 4f;
    [Tooltip("Đi xong bao lâu (giây) mới đi lại được")]
    [SerializeField] private float cooldown = 60f;
    [Tooltip("Tiếng nước chảy khi đang giữ E (Loop)")]
    [SerializeField] private AudioSource tiengNuoc;
    [Tooltip("Tiếng xả nước khi xong")]
    [SerializeField] private AudioSource tiengXa;
    [Tooltip("Tia nước tiểu (LineRenderer, vật liệu vàng trong suốt) — hiện khi đang giữ E")]
    [SerializeField] private LineRenderer tia;
    [Tooltip("Chỗ tia rơi vào (giữa lòng bồn cầu)")]
    [SerializeField] private Transform diemRoi;
    [SerializeField] private string[] cauNoi = { "Phù... nhẹ cả người.", "Xả nước xong rồi, đi thôi.", "Nhà vệ sinh gì mà lạnh sống lưng..." };

    bool gan;
    Transform player;
    float progress, lanCuoi = -999f;
    int cau;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) { gan = true; player = other.transform; } }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        gan = false;
        Dung();
        InteractPrompt.Hide(this);
    }

    void Update()
    {
        if (!gan || DialogueManager.PlayerBusy || Time.time - lanCuoi < cooldown) { InteractPrompt.Hide(this); return; }

        if (Keyboard.current.eKey.isPressed)
        {
            if (progress == 0f && tiengNuoc != null) tiengNuoc.Play();
            progress += Time.deltaTime;
            InteractPrompt.Show(this, $"Đang đi tiểu... {Mathf.Clamp(Mathf.RoundToInt(progress / holdTime * 100f), 0, 100)}%");
            VeTia();
            if (progress >= holdTime) Xong();
        }
        else
        {
            Dung();
            InteractPrompt.Show(this, "Giữ [E] để đi tiểu");
        }
    }

    void Dung()
    {
        progress = 0f;
        if (tiengNuoc != null) tiengNuoc.Stop();
        if (tia != null) tia.enabled = false;
    }

    // tia cong từ ngang hông người chơi rơi xuống lòng bồn, rung nhẹ cho giống thật
    void VeTia()
    {
        if (tia == null || diemRoi == null || player == null) return;
        Vector3 huong = diemRoi.position - player.position; huong.y = 0f;
        Vector3 dau = player.position + Vector3.up * 0.9f + huong.normalized * 0.2f;
        float t = Time.time;
        Vector3 cuoi = diemRoi.position + new Vector3(Mathf.PerlinNoise(t * 3f, 0f) - 0.5f, 0f, Mathf.PerlinNoise(0f, t * 3f) - 0.5f) * 0.08f;
        Vector3 giua = (dau + cuoi) * 0.5f + Vector3.up * 0.2f;
        tia.enabled = true;
        tia.positionCount = 12;
        for (int i = 0; i < 12; i++)
        {
            float k = i / 11f;
            tia.SetPosition(i, Vector3.Lerp(Vector3.Lerp(dau, giua, k), Vector3.Lerp(giua, cuoi, k), k)); // Bezier bậc 2
        }
    }

    void Xong()
    {
        Dung();
        lanCuoi = Time.time;
        InteractPrompt.Hide(this);
        if (tiengXa != null) tiengXa.Play();
        if (cauNoi.Length > 0 && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartDialogue(new[] { new DialogueLine { speakerName = "Tôi", text = cauNoi[cau % cauNoi.Length], questToGive = new Quest() } });
            cau++;
        }
    }
}
