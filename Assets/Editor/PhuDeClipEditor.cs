using UnityEditor.Timeline;
using UnityEngine.Timeline;

// Khối phụ đề trên Timeline hiện luôn nội dung câu thoại thay vì tên chung chung
[CustomTimelineEditor(typeof(PhuDeClip))]
public class PhuDeClipEditor : ClipEditor
{
    public override void OnClipChanged(TimelineClip clip)
    {
        var a = clip.asset as PhuDeClip;
        if (a != null) clip.displayName = string.IsNullOrEmpty(a.cau) ? "(trống)" : a.cau;
    }
}
