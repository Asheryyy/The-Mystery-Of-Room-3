using UnityEngine;

/// <summary>
/// NPC ngồi cúi đầu (tư thế trong clip); khi đang hội thoại và người chơi ở gần → từ từ ngẩng đầu nhìn người chơi,
/// nói xong cúi xuống lại. Gắn cùng object có Animator; layer chứa tư thế phải bật IK Pass.
/// </summary>
[RequireComponent(typeof(Animator))]
public class NgangDauKhiNoi : MonoBehaviour
{
    [Tooltip("Người chơi trong bán kính này (m) lúc đang hội thoại thì ngẩng lên")]
    [SerializeField] private float banKinh = 2.5f;
    [Tooltip("Tốc độ ngẩng/cúi")]
    [SerializeField] private float tocDo = 3f;

    Animator anim;
    Transform player;
    float w;

    void Awake() => anim = GetComponent<Animator>();

    void Update()
    {
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p != null) player = p.transform; }
        bool noi = player != null && DialogueManager.Instance != null && DialogueManager.Instance.IsActive &&
                   Vector3.Distance(player.position, transform.position) < banKinh;
        w = Mathf.MoveTowards(w, noi ? 1f : 0f, tocDo * Time.deltaTime);
    }

    void OnAnimatorIK(int layer)
    {
        if (player == null || w <= 0f) { anim.SetLookAtWeight(0f); return; }
        anim.SetLookAtWeight(w, 0.1f, 1f, 0f, 0.5f); // chủ yếu đầu, thân nhích nhẹ
        anim.SetLookAtPosition(player.position + Vector3.up * 1.6f);
    }
}
