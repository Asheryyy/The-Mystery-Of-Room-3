using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// Một câu phụ đề trên Timeline: bấm vào khối trên track "Phụ đề" để sửa chữ, kéo khối để đổi thời gian.
[System.Serializable]
public class PhuDeClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("Tên người nói, hiện in đậm phía trước. Để trống nếu là lời kể")]
    public string nguoiNoi;
    [TextArea(2, 4)] public string cau;

    public ClipCaps clipCaps => ClipCaps.None;

    public string NoiDung => string.IsNullOrEmpty(nguoiNoi) ? cau : "<b>" + nguoiNoi + ":</b> " + cau;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var p = ScriptPlayable<PhuDeBehaviour>.Create(graph);
        p.GetBehaviour().noiDung = NoiDung;
        return p;
    }
}

public class PhuDeBehaviour : PlayableBehaviour
{
    public string noiDung;
}
