using UnityEngine;
using TMPro;
using System.Collections;

public class QuestUI : MonoBehaviour
{
    public static QuestUI Instance;
    [SerializeField] private GameObject questPanel;
    [SerializeField] private TextMeshProUGUI questNameText;
    [SerializeField] private TextMeshProUGUI questDescText;
    [SerializeField] private TextMeshProUGUI questStatusText;
    [SerializeField] private GameObject questNotificationPanel;
    [SerializeField] private TextMeshProUGUI questNotificationText;

    void Awake()
    {
        Instance = this;
        questPanel.SetActive(false);
        UIPopIn.Add(questPanel);
        UIPopIn.Add(questNotificationPanel);
    }
    // Hàm tổng quát — hiện bất kỳ thông báo nào
    Coroutine hideRoutine;
    public void ShowNotification(string message) => ShowNotification(message, 3f);
    /// seconds: hiện bao lâu rồi tắt (vd: báo xong việc dọn nhà chỉ cần ~1s)
    public void ShowNotification(string message, float seconds)
    {
        // gợi ý bấm phím ("Bấm [E] để xem") → hiện kiểu thanh phím E + icon dưới tâm màn hình, không dùng khung thông báo
        if (message != null && message.Contains("[E]")) { InteractPrompt.ShowTimed(message, 3f); return; }
        questPanel.SetActive(false);
        questNotificationText.text = message;
        if (questNotificationPanel.activeSelf) UIPopIn.Replay(questNotificationPanel); // đang hiện mà đổi chữ → nảy lại
        questNotificationPanel.SetActive(true);
        if (hideRoutine != null) StopCoroutine(hideRoutine); // thông báo mới → hẹn giờ tắt tính lại từ đầu, không bị cái cũ tắt sớm
        hideRoutine = StartCoroutine(HideQuestNotification(seconds));
    }
    // Cập nhật chữ thông báo liên tục (vd: tiến độ "Đang quét... 60%") mà không tạo thêm hẹn giờ ẩn
    public void SetNotificationText(string message)
    {
        questNotificationText.text = message;
        questNotificationPanel.SetActive(true);
    }
    // Ẩn hết UI nhiệm vụ + thông báo (vd: lúc hiện màn hình kết thúc)
    public void HideAll()
    {
        StopAllCoroutines();
        questPanel.SetActive(false);
        questNotificationPanel.SetActive(false);
    }
    // Hàm nhận quest — thêm prefix
    // nhận quest mới → không bật khung "Nhiệm vụ mới: ...", chỉ cập nhật bảng nhiệm vụ góc trái (nảy nhẹ cho người chơi để ý)
    public void ShowQuestNotification(string questName)
    {
        UpdateUI();
        UIPopIn.Replay(questPanel);
    }
    IEnumerator HideQuestNotification(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        questNotificationPanel.SetActive(false);
        UpdateUI();
    }
    // hoàn thành quest → không bật khung "Hoàn thành nhiệm vụ: ..." (QuestManager tự gọi UpdateUI để bảng góc trái đổi sang quest tiếp)
    public void ShowQuestComplete(string questName) { }
    public void UpdateUI()
    {
        // đang nói chuyện → ẩn bảng nhiệm vụ góc trái, nói xong Update tự hiện lại
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsActive) { questPanel.SetActive(false); return; }
        Quest activeQuest = null;
        // Hiện quest MỚI NHẤT chưa xong (quest cũ lỡ chưa hoàn thành cũng không che quest mới)
        var quests = QuestManager.Instance.GetActiveQuests();
        for(int i = quests.Count - 1; i >= 0; i--)
        {
            Quest q = quests[i];
            if(q.isActive && !q.isCompleted)
            {
                activeQuest = q;
                break;
            }
        }
        if(activeQuest == null)
        {
            questPanel.SetActive(false);
            return;
        }
        questPanel.SetActive(true);
        questNameText.text = activeQuest.questName;
        questDescText.text = activeQuest.description;
        questStatusText.text = activeQuest.isCompleted ? "[Xong] Đã hoàn thành" : "[...] Đang thực hiện";
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    bool dangNoi;
    void Update()
    {
        bool noi = DialogueManager.Instance != null && DialogueManager.Instance.IsActive;
        if (noi == dangNoi) return;
        dangNoi = noi;
        if (noi) questPanel.SetActive(false);
        else UpdateUI();
    }
}
