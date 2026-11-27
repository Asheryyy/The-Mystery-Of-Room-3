using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Slow motion 1 đoạn trong Timeline (vd: cú bay lên đá ở BadEnd2): trong đoạn [batDau, ketThuc] giảm tốc độ phát
/// của Timeline → mọi diễn viên + camera cùng chậm lại, ngoài đoạn đó chạy tốc độ thường.
/// Track nhạc trong Timeline phải TẮT (mute): script tự phát nhạc thẳng trên AudioSource để nhạc không méo lúc chậm.
/// Gắn cùng object có PlayableDirector (để Update Method = Game Time như cũ).
/// </summary>
[RequireComponent(typeof(PlayableDirector))]
public class SlowMoCutscene : MonoBehaviour
{
    [SerializeField] private float batDau = 7.3f;
    [SerializeField] private float ketThuc = 8f;
    [Tooltip("Tốc độ trong đoạn slow motion (0.3 = chậm còn 30%)")]
    [SerializeField] private float tocDo = 0.3f;
    [Tooltip("Thời gian (giây timeline) để chậm dần vào / nhanh dần ra cho mượt")]
    [SerializeField] private float chuyenTiep = 0.12f;
    [SerializeField] private AudioSource nhac;
    [SerializeField] private AudioClip nhacClip;

    PlayableDirector director;

    void Awake()
    {
        director = GetComponent<PlayableDirector>();
        director.played += _ => { if (nhac != null && nhacClip != null) { nhac.clip = nhacClip; nhac.time = 0f; nhac.Play(); } };
        director.stopped += _ => { if (nhac != null && nhac.clip == nhacClip) nhac.Stop(); };
    }

    void Update()
    {
        if (director.state != PlayState.Playing || !director.playableGraph.IsValid()) return;
        float t = (float)director.time;
        // 0 ngoài đoạn, 1 trong đoạn, chuyển mượt ở 2 đầu
        float k = Mathf.Min(Mathf.InverseLerp(batDau - chuyenTiep, batDau, t), Mathf.InverseLerp(ketThuc + chuyenTiep, ketThuc, t));
        director.playableGraph.GetRootPlayable(0).SetSpeed(Mathf.Lerp(1f, tocDo, Mathf.SmoothStep(0f, 1f, k)));
    }
}
