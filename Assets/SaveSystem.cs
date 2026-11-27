using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// Script nào có trạng thái riêng cần lưu (đã ngủ, đã mở cửa...) thì implement interface này.
public interface ISaveable
{
    string CaptureState();
    void RestoreState(string state);
}

[Serializable]
public class SaveData
{
    public string scene;        
    public string savedAt;
    public Vector3 playerPos;
    public float playerYaw;
    public int timeOfDay = -1;
    public List<Quest> quests = new List<Quest>();
    public List<string> clues = new List<string>();
    public List<string> activeOn = new List<string>();   // object bật khác lúc đầu scene
    public List<string> activeOff = new List<string>();  // object tắt khác lúc đầu scene
    public List<string> stateKeys = new List<string>();
    public List<string> stateValues = new List<string>();
}

/// <summary>
/// Lưu / tải game ra file JSON (Application.persistentDataPath/save.json).
/// Tự tạo khi chạy game, không cần gắn vào scene.
/// - Save(): lưu nhiệm vụ, manh mối, vị trí player, giờ trong ngày, object bật/tắt, trạng thái các script.
/// - Tự lưu mỗi khi nhận nhiệm vụ mới (checkpoint).
/// - Menu "Tiếp tục": LoadOnNextScene = true rồi load scene → tự khôi phục.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    static SaveSystem inst;

    /// Đặt TRUE trước khi load scene từ menu "Tiếp tục"
    public static bool LoadOnNextScene;
    /// Đang khôi phục save (StoryIntro... dùng để bỏ qua đoạn mở đầu)
    public static bool IsLoading { get; private set; }

    static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
    public static bool HasSave => File.Exists(FilePath);

    // ── Chọn ngày ở menu: mỗi ngày là 1 bản lưu "điểm khởi đầu" đóng gói sẵn (Resources/Checkpoints/*.json) ──
    /// quest bắt đầu ngày → tên file checkpoint
    public static readonly Dictionary<string, string> DayCheckpoints = new Dictionary<string, string>
    {
        { "giao_hang_ngay2", "Ngay2" },   // ngủ dậy sáng ngày 2 (nhận việc giao hàng luôn, không còn tờ phiếu)
        { "giao_hang_ngay3", "Ngay3" },   // ngủ dậy sáng ngày 3
        { "tieng_go",        "Dem3"  },   // ngủ dậy "Đêm hôm đó..."
    };
    static string pendingJson;

    public static TextAsset FindCheckpoint(string name) => Resources.Load<TextAsset>("Checkpoints/" + name);

    /// Nút chọn ngày ở menu chỉ mở khi người chơi đã tự chơi tới đầu ngày đó (lưu trong PlayerPrefs, không mất khi xóa save)
    public static bool DayUnlocked(string checkpointName) => PlayerPrefs.GetInt("MoNgay_" + checkpointName, 0) == 1;

    public static void UnlockDayFor(string questId)
    {
        if (questId == null || !DayCheckpoints.TryGetValue(questId, out string cp) || DayUnlocked(cp)) return;
        PlayerPrefs.SetInt("MoNgay_" + cp, 1);
        PlayerPrefs.Save();
    }

    /// Nạp checkpoint ở lần load scene tới (giống nút Tiếp tục nhưng lấy từ checkpoint, KHÔNG đụng save.json)
    public static string PrepareCheckpoint(string json)
    {
        SaveData d = null;
        try { d = JsonUtility.FromJson<SaveData>(json); } catch (Exception e) { Debug.LogWarning("[Save] Checkpoint hỏng: " + e.Message); }
        if (d == null || string.IsNullOrEmpty(d.scene)) return null;
        pendingJson = json;
        LoadOnNextScene = true;
        return d.scene;
    }

    public static SaveData ReadSave()
    {
        try { return HasSave ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : null; }
        catch (Exception e) { Debug.LogWarning("[Save] Không đọc được file save: " + e.Message); return null; }
    }                                           

    public static void DeleteSave()
    {
        if (HasSave) File.Delete(FilePath);
    }

    // trạng thái bật/tắt lúc scene vừa load → chỉ lưu những gì đã thay đổi
    readonly Dictionary<string, bool> defaults = new Dictionary<string, bool>();
    Coroutine autoSave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        GameObject go = new GameObject("[SaveSystem]");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<SaveSystem>();
        SceneManager.sceneLoaded += inst.OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        defaults.Clear();
        // manh mối do cutscene trao (tin_tuong, giay_so_dien_thoai...) không có ClueItem tự xóa → chơi lại/chơi mới phải sạch; tải save thì LoadRoutine nạp lại
        ClueItem.RestoreFound(null);
        var paths = BuildPaths(scene);
        foreach (Transform t in AllTransforms(scene)) defaults[paths[t]] = t.gameObject.activeSelf;

        IsLoading = false;
        if (!LoadOnNextScene) return;
        LoadOnNextScene = false;

        SaveData d = pendingJson != null ? JsonUtility.FromJson<SaveData>(pendingJson) : ReadSave();
        pendingJson = null;
        if (d == null || d.scene != scene.name) return;
        IsLoading = true;
        StartCoroutine(LoadRoutine(scene, d));
    }

    // ──────────────────────────────────────────────
    //  LƯU
    // ──────────────────────────────────────────────

    /// Có lưu được lúc này không (không đang thoại / đọc giấy / bị đuổi / bị đánh ngất)
    public static bool CanSave(out string reason)
    {
        reason = null;
        if (QuestManager.Instance == null) { reason = "Không có gì để lưu ở đây"; return false; }
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsActive) { reason = "Đang hội thoại"; return false; }
        if (DocumentViewer.Instance != null && DocumentViewer.Instance.IsOpen) { reason = "Đang đọc giấy tờ"; return false; }
        if (KnockoutEvent.AnyRunning || ChoiceEvent.IsOpen) { reason = "Không thể lưu lúc này"; return false; }
        foreach (ChaserEnemy c in FindObjectsByType<ChaserEnemy>(FindObjectsSortMode.None))
            if (c.isActiveAndEnabled) { reason = "Không thể lưu khi đang bị truy đuổi!"; return false; }
        return true;
    }

    /// Lưu ngay. Trả về false nếu không lưu được (lý do ở reason)
    public static bool Save(out string reason)
    {
        if (inst == null) { reason = "Lỗi hệ thống lưu"; return false; }
        if (!CanSave(out reason)) return false;
        inst.WriteSave();
        return true;
    }

    /// Tự lưu (checkpoint): chờ tới lúc lưu được rồi mới lưu, không báo gì
    public static void RequestAutoSave(string startedQuestId = null)
    {
        UnlockDayFor(startedQuestId);
        if (inst == null || IsLoading) return;
        if (inst.autoSave != null) inst.StopCoroutine(inst.autoSave);
        inst.autoSave = inst.StartCoroutine(inst.AutoSaveRoutine(startedQuestId));
    }

    IEnumerator AutoSaveRoutine(string startedQuestId)
    {
        yield return null;
        float waited = 0f;
        string reason;
        while (!CanSave(out reason) && waited < 30f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        if (CanSave(out reason))
        {
            string json = WriteSave();
#if UNITY_EDITOR
            // chơi thử trong Editor: tới đầu mỗi ngày → tự chụp checkpoint cho nút chọn ngày ở menu
            if (startedQuestId != null && DayCheckpoints.TryGetValue(startedQuestId, out string cp))
            {
                Directory.CreateDirectory("Assets/Resources/Checkpoints");
                File.WriteAllText("Assets/Resources/Checkpoints/" + cp + ".json", json);
                UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/Checkpoints/" + cp + ".json");
                Debug.Log("[Save] Đã chụp checkpoint " + cp);
            }
#endif
        }
        autoSave = null;
    }

    string WriteSave()
    {
        Scene scene = SceneManager.GetActiveScene();
        SaveData d = new SaveData { scene = scene.name, savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm") };

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) { d.playerPos = player.transform.position; d.playerYaw = player.transform.eulerAngles.y; }
        if (TimeOfDaySwitch.Instance != null) d.timeOfDay = (int)TimeOfDaySwitch.Instance.Current;
        if (QuestManager.Instance != null) d.quests = new List<Quest>(QuestManager.Instance.GetActiveQuests());
        d.clues = new List<string>(ClueItem.AllFound);

        var paths = BuildPaths(scene);
        foreach (Transform t in AllTransforms(scene))
        {
            string p = paths[t];
            bool a = t.gameObject.activeSelf;
            if (defaults.TryGetValue(p, out bool def) && def == a) continue;
            (a ? d.activeOn : d.activeOff).Add(p);
        }

        foreach (var (key, _, s) in AllSaveables(scene, paths))
        {
            d.stateKeys.Add(key);
            d.stateValues.Add(s.CaptureState());
        }

        string json = JsonUtility.ToJson(d);
        File.WriteAllText(FilePath, json);
        Debug.Log($"[Save] Đã lưu ({d.quests.Count} nhiệm vụ, {d.clues.Count} manh mối) → {FilePath}");
        return json;
    }

    // ──────────────────────────────────────────────
    //  TẢI
    // ──────────────────────────────────────────────

    IEnumerator LoadRoutine(Scene scene, SaveData d)
    {
        yield return null; // chờ các Start() chạy xong

        // 1. bật/tắt object
        var paths = BuildPaths(scene);
        var map = new Dictionary<string, GameObject>();
        foreach (Transform t in AllTransforms(scene))
        {
            map[paths[t]] = t.gameObject;
            map.TryAdd(LegacyPathOf(t), t.gameObject); // save cũ (kiểu đường dẫn theo số thứ tự)
        }
        foreach (string p in d.activeOff) if (map.TryGetValue(p, out GameObject go)) go.SetActive(false);
        foreach (string p in d.activeOn)  if (map.TryGetValue(p, out GameObject go)) go.SetActive(true);

        // 2. nhiệm vụ + manh mối
        if (QuestManager.Instance != null) QuestManager.Instance.RestoreQuests(d.quests);
        ClueItem.RestoreFound(d.clues);

        // 3. trạng thái từng script
        var states = new Dictionary<string, string>();
        for (int i = 0; i < d.stateKeys.Count && i < d.stateValues.Count; i++) states[d.stateKeys[i]] = d.stateValues[i];
        foreach (var (key, legacyKey, s) in AllSaveables(scene, paths))
            if (states.TryGetValue(key, out string v) || states.TryGetValue(legacyKey, out v))
            {
                try { s.RestoreState(v); }
                catch (Exception e) { Debug.LogWarning($"[Save] Lỗi khôi phục {key}: {e.Message}"); }
            }

        // 4. giờ trong ngày
        if (TimeOfDaySwitch.Instance != null && d.timeOfDay >= 0) TimeOfDaySwitch.Instance.SetMode(d.timeOfDay);

        // 5. vị trí player
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.SetPositionAndRotation(d.playerPos, Quaternion.Euler(0f, d.playerYaw, 0f));
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            if (cc != null) cc.enabled = true;
        }

        if (QuestUI.Instance != null)
        {
            QuestUI.Instance.UpdateUI();
            QuestUI.Instance.ShowNotification("Đã tải game (" + d.savedAt + ")");
        }
        IsLoading = false;
        Debug.Log("[Save] Đã tải save " + d.savedAt);
    }

    // ──────────────────────────────────────────────
    //  Tiện ích
    // ──────────────────────────────────────────────

    // Bỏ qua UI (RectTransform): panel thông báo, tờ giấy... không cần lưu
    static IEnumerable<Transform> AllTransforms(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (!(t is RectTransform)) yield return t;
    }

    static IEnumerable<(string, string, ISaveable)> AllSaveables(Scene scene, Dictionary<Transform, string> paths)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(mb is ISaveable s)) continue;
                // nhiều component cùng loại trên 1 object → thêm số thứ tự
                string suffix = "|" + mb.GetType().Name + "|" + Array.IndexOf(mb.GetComponents(mb.GetType()), mb);
                yield return (paths[mb.transform] + suffix, LegacyPathOf(mb.transform) + suffix, s);
            }
    }

    /// Đường dẫn mỗi object: "/tên#k" với k = thứ tự trong các anh em CÙNG TÊN.
    /// Thêm/xóa/đổi chỗ object khác không làm lệch, và không phụ thuộc thứ tự object gốc
    /// (bản build có thể xếp object gốc khác Editor → kiểu cũ theo số thứ tự bị lệch hết).
    public static Dictionary<Transform, string> BuildPaths(Scene scene)
    {
        var paths = new Dictionary<Transform, string>();
        var rootCount = new Dictionary<string, int>();
        foreach (GameObject root in scene.GetRootGameObjects()) AddPath(root.transform, "", rootCount, paths);
        return paths;
    }

    static void AddPath(Transform t, string parentPath, Dictionary<string, int> siblingCount, Dictionary<Transform, string> paths)
    {
        siblingCount.TryGetValue(t.name, out int k);
        siblingCount[t.name] = k + 1;
        string p = parentPath + "/" + t.name + "#" + k;
        paths[t] = p;
        var childCount = new Dictionary<string, int>();
        foreach (Transform c in t) AddPath(c, p, childCount, paths);
    }

    // kiểu cũ: tên + vị trí trong cha — chỉ để đọc file save cũ
    static string LegacyPathOf(Transform t)
    {
        var sb = new StringBuilder();
        for (; t != null; t = t.parent) sb.Insert(0, "/" + t.name + "#" + t.GetSiblingIndex());
        return sb.ToString();
    }

    static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
    public static string Rot(Quaternion q) => string.Join(",", q.x.ToString(IC), q.y.ToString(IC), q.z.ToString(IC), q.w.ToString(IC));
    public static Quaternion ParseRot(string s)
    {
        string[] p = s.Split(',');
        return new Quaternion(float.Parse(p[0], IC), float.Parse(p[1], IC), float.Parse(p[2], IC), float.Parse(p[3], IC));
    }
}
