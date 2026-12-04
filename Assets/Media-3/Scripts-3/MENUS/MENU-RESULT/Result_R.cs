
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

/// <summary>
/// 오른쪽 영역: 작전 기록, 재출격, 철수, 퇴근.
/// 성공이면 연두색, 실패이면 빨간색으로 강조한다.
/// 작전 시간과 최고 기록도 결과 색상을 따른다.
/// </summary>
public sealed class Result_R : MonoBehaviour
{
    [Header("버튼 이벤트")]
    [SerializeField] private UnityEvent onRedeployRequested = new UnityEvent();
    [SerializeField] private UnityEvent onWithdrawRequested = new UnityEvent();

    // 게임 연결부(MapUiBridge)가 코드로 기능을 잇는 통로
    public UnityEvent OnRedeployRequested => onRedeployRequested;
    public UnityEvent OnWithdrawRequested => onWithdrawRequested;
    // 성공하고 다음 스테이지가 있으면 재출격 버튼이 "다음 작전"이 되어 이 이벤트를 보낸다
    public UnityEvent OnNextRequested { get; } = new UnityEvent();
    private bool nextMode;

    [Header("효과음")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;

    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static Color AccentColor => UiTheme.Accent;

    private static readonly Color FailureColor =
        new Color32(198, 76, 82, 255);

    private static readonly Color InactiveColor =
        new Color32(65, 77, 88, 255);

    private static readonly Color HoverColor =
        new Color32(38, 52, 62, 255);

    private static readonly Color NormalTextColor =
        new Color32(235, 239, 235, 255);

    private static readonly Color SecondaryColor =
        new Color32(155, 169, 177, 255);

    private RectTransform section;
    private TMP_FontAsset hudFont;
    private AudioSource audioSource;

    private Outline sectionOutline;
    private Image topAccent;
    private Image recordLine;

    private TextMeshProUGUI headerText;
    private TextMeshProUGUI operationTimeTitle;
    private TextMeshProUGUI bestRecordTitle;

    private TextMeshProUGUI operationTimeValue;
    private TextMeshProUGUI bestRecordValue;
    private TextMeshProUGUI newRecordText;

    private Color currentResultColor = UiTheme.DefaultAccent;

    public void Build(RectTransform root, TMP_FontAsset font)
    {
        hudFont = font;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.volume = soundVolume;

        section = CreatePanel(
            root,
            new Vector2(0.70f, 0.09f),
            new Vector2(0.955f, 0.77f)
        );

        headerText = CreateText(
            "Header",
            "작전 기록",
            32,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.98f)
        );

        operationTimeTitle = CreateText(
            "OperationTimeTitle",
            "작전 소요 시간",
            25,
            SecondaryColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.76f),
            new Vector2(0.95f, 0.85f)
        );

        operationTimeValue = CreateText(
            "OperationTimeValue",
            "05:32",
            46,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.65f),
            new Vector2(0.95f, 0.76f)
        );

        recordLine = CreateImage(
            "RecordLine",
            AccentColor,
            new Vector2(0.12f, 0.62f),
            new Vector2(0.88f, 0.625f)
        );

        bestRecordTitle = CreateText(
            "BestRecordTitle",
            "최고 기록",
            25,
            SecondaryColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.51f),
            new Vector2(0.95f, 0.60f)
        );

        bestRecordValue = CreateText(
            "BestRecordValue",
            "04:58",
            39,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.41f),
            new Vector2(0.95f, 0.51f)
        );

        newRecordText = CreateText(
            "NewRecordText",
            "★  신기록 달성!",
            22,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.33f),
            new Vector2(0.95f, 0.41f)
        );

        CreateButton(
            "RedeployButton",
            "작전 재출격",
            new Vector2(0.08f, 0.17f),
            new Vector2(0.92f, 0.29f),
            OnRedeployClicked
        );

        CreateButton(
            "WithdrawButton",
            "철수",
            new Vector2(0.08f, 0.055f),
            new Vector2(0.92f, 0.15f),
            OnWithdrawClicked
        );

        // 퇴근 버튼은 우측 상단에 배치
        CreateQuitButton(root);
    }

    public void SetData(
        string operationTime,
        string bestRecord,
        bool isNewRecord,
        bool success)
    {
        if (operationTimeValue == null)
            return;

        currentResultColor = success ? AccentColor : FailureColor;

        operationTimeValue.text = operationTime;
        bestRecordValue.text = bestRecord;

        // 작전 시간과 최고 기록도 성공/실패 색상을 따른다.
        operationTimeValue.color = currentResultColor;
        bestRecordValue.color = currentResultColor;
        newRecordText.color = currentResultColor;

        newRecordText.gameObject.SetActive(isNewRecord);

        // 오른쪽 패널의 강조 요소
        sectionOutline.effectColor = currentResultColor;
        topAccent.color = currentResultColor;
        recordLine.color = currentResultColor;

        headerText.color = currentResultColor;
    }

    private void CreateQuitButton(RectTransform root)
    {
        GameObject obj = new GameObject(
            "QuitButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(Outline)
        );

        obj.transform.SetParent(root, false);

        RectTransform rect = obj.GetComponent<RectTransform>();

        Result.SetRect(
            rect,
            new Vector2(0.84f, 0.89f),
            new Vector2(0.955f, 0.96f)
        );

        Image image = obj.GetComponent<Image>();
        image.color = InactiveColor;

        Outline outline = obj.GetComponent<Outline>();
        outline.effectColor = InactiveColor;
        outline.effectDistance = new Vector2(2, 2);

        Button button = obj.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(OnQuitClicked);

        AddHover(obj, image, outline);

        CreateText(
            "QuitLabel",
            "퇴근",
            24,
            NormalTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.84f, 0.89f),
            new Vector2(0.955f, 0.96f),
            root
        );
    }

    private void CreateButton(
        string name,
        string label,
        Vector2 min,
        Vector2 max,
        UnityAction action)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(Outline)
        );

        obj.transform.SetParent(section, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        Image image = obj.GetComponent<Image>();
        image.color = InactiveColor;

        Outline outline = obj.GetComponent<Outline>();
        outline.effectColor = InactiveColor;
        outline.effectDistance = new Vector2(2, 2);

        Button button = obj.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);

        AddHover(obj, image, outline);

        CreateText(
            name + "_Label",
            label,
            26,
            NormalTextColor,
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one,
            obj.transform
        );
    }

    private void AddHover(
        GameObject target,
        Image image,
        Outline outline)
    {
        EventTrigger trigger = target.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry();
        enter.eventID = EventTriggerType.PointerEnter;

        enter.callback.AddListener(_ =>
        {
            image.color = HoverColor;
            outline.effectColor = currentResultColor;
            PlaySound(hoverSound);
        });

        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;

        exit.callback.AddListener(_ =>
        {
            image.color = InactiveColor;
            outline.effectColor = InactiveColor;
        });

        trigger.triggers.Add(exit);
    }

    private void OnRedeployClicked()
    {
        PlaySound(clickSound);
        if (nextMode) OnNextRequested.Invoke();
        else onRedeployRequested?.Invoke();
    }

    // 성공 + 다음 스테이지가 있으면 첫 버튼을 "다음 작전"으로 바꾼다
    public void SetNextAvailable(bool available)
    {
        nextMode = available;
        Transform button = section != null ? section.Find("RedeployButton") : null;
        TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>() : null;
        if (label != null) label.text = available ? "다음 작전  >" : "작전 재출격";
    }

    private void OnWithdrawClicked()
    {
        PlaySound(clickSound);
        onWithdrawRequested?.Invoke();
    }

    private void OnQuitClicked()
    {
        PlaySound(clickSound);

#if UNITY_EDITOR
        Debug.Log("게임 종료 요청");
#else
        Application.Quit();
#endif
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip, soundVolume);
    }

    private RectTransform CreatePanel(
        RectTransform root,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            "ResultRight",
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline)
        );

        obj.transform.SetParent(root, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        obj.GetComponent<Image>().color = PanelColor;

        sectionOutline = obj.GetComponent<Outline>();
        sectionOutline.effectColor = AccentColor;
        sectionOutline.effectDistance = new Vector2(2, 2);

        GameObject top = new GameObject(
            "TopAccent",
            typeof(RectTransform),
            typeof(Image)
        );

        top.transform.SetParent(rect, false);

        RectTransform topRect = top.GetComponent<RectTransform>();

        Result.SetRect(
            topRect,
            new Vector2(0f, 0.985f),
            Vector2.one
        );

        topAccent = top.GetComponent<Image>();
        topAccent.color = AccentColor;

        return rect;
    }

    private TextMeshProUGUI CreateText(
        string name,
        string value,
        int size,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 min,
        Vector2 max,
        Transform parent = null)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(
            parent != null ? parent : section,
            false
        );

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Truncate;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }

    private Image CreateImage(
        string name,
        Color color,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(section, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        Image image = obj.GetComponent<Image>();
        image.color = color;

        return image;
    }
}
