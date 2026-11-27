using UnityEngine;
using System.Collections;

/// <summary>
/// Người chơi bước vào vùng trigger (vd: nhà vệ sinh 303) → đèn chớp tắt loạn trong vài giây;
/// mỗi lần đèn chớp sáng thì vệt máu trên gương hiện ra, đèn tắt thì máu biến mất.
/// Hết thời gian: đèn sáng lại bình thường, máu ẩn hẳn. Chỉ chạy 1 lần.
/// Gắn vào object có Collider (Is Trigger) phủ trong phòng.
/// </summary>
public class DenChopGuongMau : MonoBehaviour
{
    [SerializeField] private Light lamp;
    [Tooltip("Bóng đèn phát sáng (mesh) — tắt/bật theo đèn (để trống = bỏ qua)")]
    [SerializeField] private Renderer bulb;
    [Tooltip("Vệt máu trên gương — chỉ hiện lúc đèn chớp sáng")]
    [SerializeField] private GameObject blood;
    [SerializeField] private float duration = 5f;
    [Tooltip("Tiếng rè/chập điện lúc đèn chớp (để trống = không)")]
    [SerializeField] private AudioSource buzz;
    [Tooltip("Tắt luôn các đèn khác trong bán kính này lúc chớp tối (để phòng tối đen thật)")]
    [SerializeField] private float tatDenTrongBanKinh = 8f;

    bool done;
    Light[] denPhu;
    float[] sangPhu;
    Color ambientGoc;
    float ambientIntensityGoc, reflectGoc;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (blood != null) blood.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (done || !other.CompareTag("Player")) return;
        done = true;
        StartCoroutine(Flicker());
    }

    IEnumerator Flicker()
    {
        float baseIntensity = lamp != null ? lamp.intensity : 1f;
        // gom các đèn gần đó (trừ đèn trời) để tắt cùng, và nhớ ánh sáng môi trường
        var list = new System.Collections.Generic.List<Light>();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l != lamp && l.enabled && l.type != LightType.Directional &&
                Vector3.Distance(l.transform.position, transform.position) <= tatDenTrongBanKinh) list.Add(l);
        denPhu = list.ToArray();
        sangPhu = new float[denPhu.Length];
        for (int i = 0; i < denPhu.Length; i++) sangPhu[i] = denPhu[i].intensity;
        ambientGoc = RenderSettings.ambientLight;
        ambientIntensityGoc = RenderSettings.ambientIntensity;
        reflectGoc = RenderSettings.reflectionIntensity;
        if (buzz != null) buzz.Play();
        float end = Time.time + duration;
        while (Time.time < end)
        {
            Set(false, baseIntensity);
            yield return new WaitForSeconds(Random.Range(0.25f, 0.8f));    // tối đen
            Set(true, baseIntensity);
            yield return new WaitForSeconds(Random.Range(0.08f, 0.3f));    // chớp sáng → thấy máu
        }
        Set(true, baseIntensity);
        if (blood != null) blood.SetActive(false);
        if (buzz != null) buzz.Stop();
    }

    void Set(bool on, float baseIntensity)
    {
        if (lamp != null) lamp.intensity = on ? baseIntensity : 0f;
        if (bulb != null) bulb.enabled = on;
        if (blood != null) blood.SetActive(on);
        if (denPhu != null)
            for (int i = 0; i < denPhu.Length; i++) if (denPhu[i] != null) denPhu[i].intensity = on ? sangPhu[i] : 0f;
        RenderSettings.ambientLight = on ? ambientGoc : Color.black;
        RenderSettings.ambientIntensity = on ? ambientIntensityGoc : 0f;
        RenderSettings.reflectionIntensity = on ? reflectGoc : 0f;
    }
}
