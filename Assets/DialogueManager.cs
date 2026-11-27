using UnityEngine;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [Header("=== CHU HIEN TUNG KY TU ===")]
    [Tooltip("Số ký tự hiện mỗi giây (0 = hiện cả câu ngay)")]
    [SerializeField] private float charsPerSecond = 45f;
    [Tooltip("Tiếng 'tít' mỗi khi hiện chữ (để trống = tự tạo tiếng bíp ngắn)")]
    [SerializeField] private AudioClip blipClip;
    [SerializeField] [Range(0f, 1f)] private float blipVolume = 0.25f;
    [Tooltip("Cứ mấy ký tự thì kêu 1 tiếng")]
    [SerializeField] private int blipEvery = 2;
    AudioSource blipSource;
    Coroutine typing;
    private DialogueLine[] lines;
    private int currentLine = 0;
    public bool IsActive {get; private set;}

    /// Đang thoại / bảng lựa chọn / đọc giấy / bị đánh ngất / đang giao hàng → khóa di chuyển, nhìn và mọi tương tác bấm E
    public static bool PlayerBusy =>
        (Instance != null && Instance.IsActive) || ChoiceEvent.IsOpen ||
        (DocumentViewer.Instance != null && DocumentViewer.Instance.IsOpen) ||
        KnockoutEvent.AnyRunning || DeliveryDoor.AnyBusy;
    private Quest pendingQuest = null;
    void Awake()
    {
        Instance = this;
        dialoguePanel.SetActive(false);
        UIPopIn.Add(dialoguePanel);
        SetupBlip();
    }

    void SetupBlip()
    {
        blipSource = gameObject.AddComponent<AudioSource>();
        blipSource.playOnAwake = false;
        blipSource.spatialBlend = 0f;
        blipSource.ignoreListenerPause = true;
        // đi qua kênh SFX của mixer để thanh âm lượng Hiệu ứng chỉnh được
        foreach (AudioSource a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a.outputAudioMixerGroup != null && a.outputAudioMixerGroup.name.ToUpper().Contains("SFX")) { blipSource.outputAudioMixerGroup = a.outputAudioMixerGroup; break; }
        if (blipClip == null)
        {
            // tiếng "tít" mỏng: sóng sin cao 1600Hz, rất ngắn (25ms), vào êm + tắt nhanh → không đanh như sóng vuông
            int rate = 44100, n = rate * 25 / 1000;
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float time = (float)i / rate;
                float attack = Mathf.Clamp01(time / 0.002f);
                float decay = Mathf.Exp(-time / 0.008f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 1600f * time) * attack * decay * 0.6f;
            }
            blipClip = AudioClip.Create("DialogueBlip", n, 1, rate, false);
            blipClip.SetData(data, 0);
        }
    }

    System.Collections.IEnumerator TypeLine()
    {
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int total = dialogueText.textInfo.characterCount;
        float shown = 0f;
        int lastBlip = 0;
        while ((int)shown < total)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime;
            int vis = Mathf.Min(total, (int)shown);
            dialogueText.maxVisibleCharacters = vis;
            if (vis - lastBlip >= blipEvery && vis > 0 && !char.IsWhiteSpace(dialogueText.textInfo.characterInfo[vis - 1].character))
            {
                lastBlip = vis;
                blipSource.pitch = Random.Range(0.97f, 1.03f);
                blipSource.PlayOneShot(blipClip, blipVolume);
            }
            yield return null;
        }
        dialogueText.maxVisibleCharacters = 99999;
        typing = null;
    }
    int startFrame = -10;
    public void StartDialogue(DialogueLine[] lines)
    {
        startFrame = Time.frameCount;
        this.lines = lines;
        currentLine = 0;
        ShowLine();
        dialoguePanel.SetActive(true);
        IsActive = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    void ShowLine()
    {
        nameText.text = lines[currentLine].speakerName;
        dialogueText.text = lines[currentLine].text;
        if (typing != null) StopCoroutine(typing);
        typing = null;
        dialogueText.maxVisibleCharacters = 99999;
        if (charsPerSecond > 0f && isActiveAndEnabled) typing = StartCoroutine(TypeLine());
        if(!string.IsNullOrEmpty(lines[currentLine].questToGive.questId))
        {
            pendingQuest = lines[currentLine].questToGive;
        }
    }
    public void EndDialogue()
    {
        if (typing != null) { StopCoroutine(typing); typing = null; }
        dialoguePanel.SetActive(false);
        IsActive = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if(pendingQuest != null && !string.IsNullOrEmpty(pendingQuest.questId) && QuestManager.Instance != null)
        {
            QuestManager.Instance.StartQuest(pendingQuest);
            pendingQuest = null;
        }
    }
    public void NextLine()
    {
        // đang hiện chữ dở → bấm lần đầu chỉ hiện hết câu
        if (typing != null)
        {
            StopCoroutine(typing);
            typing = null;
            dialogueText.maxVisibleCharacters = 99999;
            return;
        }
        currentLine++;
        if(currentLine < lines.Length)
        {
            ShowLine();
        }   
        else
        {
            EndDialogue();
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // bấm chuột trái vào chỗ trống bất kỳ cũng sang câu (bấm trúng nút ▼ thì để nút tự lo, khỏi nhảy 2 câu)
    void Update()
    {
        if (!IsActive || UnityEngine.InputSystem.Mouse.current == null) return;
        if (Time.frameCount <= startFrame + 1) return; // cú click vừa mở thoại (chọn lựa chọn...) không tính là bỏ qua câu đầu
        if (!UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame || PointerOverButton()) return;
        NextLine();
    }

    static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    static bool PointerOverButton()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return false;
        var data = new UnityEngine.EventSystems.PointerEventData(es) { position = UnityEngine.InputSystem.Mouse.current.position.ReadValue() };
        hits.Clear();
        es.RaycastAll(data, hits);
        foreach (var h in hits) if (h.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return true;
        return false;
    }
}
