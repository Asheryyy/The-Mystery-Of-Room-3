using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TMPro;

/// Track phụ đề: gán 1 ô chữ TextMeshProUGUI, mỗi khối trên track là 1 câu thoại.
[TrackColor(0.95f, 0.8f, 0.2f)]
[TrackBindingType(typeof(TextMeshProUGUI))]
[TrackClipType(typeof(PhuDeClip))]
public class PhuDeTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return ScriptPlayable<PhuDeMixer>.Create(graph, inputCount);
    }
}

public class PhuDeMixer : PlayableBehaviour
{
    TextMeshProUGUI text;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        text = playerData as TextMeshProUGUI;
        if (text == null) return;
        string s = null;
        for (int i = 0; i < playable.GetInputCount(); i++)
            if (playable.GetInputWeight(i) > 0f)
            {
                s = ((ScriptPlayable<PhuDeBehaviour>)playable.GetInput(i)).GetBehaviour().noiDung;
                break;
            }
        bool show = !string.IsNullOrEmpty(s);
        if (show && text.text != s) text.text = s;
        if (text.gameObject.activeSelf != show) text.gameObject.SetActive(show);
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (text != null) text.gameObject.SetActive(false);
    }
}
