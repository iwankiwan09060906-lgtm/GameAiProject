
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 결과 화면 전체 관리자.
/// 좌측, 중앙, 우측 UI를 생성하고 결과 데이터를 전달한다.
/// 성공/실패 색상도 이 클래스에서 통합 관리한다.
/// </summary>
public sealed class Result : MonoBehaviour
{
    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("UI 컴포넌트")]
    [SerializeField] private Result_L leftUI;
    [SerializeField] private Result_C centerUI;
    [SerializeField] private Result_R rightUI;

    [Tooltip("시작할 때 바로 보일지. 결과 화면 단독 시험용")]
    [SerializeField] private bool openOnStart = true;

    [Header("테스트 데이터")]
    [SerializeField] private string mapName = "작전 지역";
    [SerializeField] private string missionType = "clear";
    [SerializeField] private string difficulty = "보통";
    [SerializeField] private bool missionSuccess = true;
    [SerializeField] private int kills = 8;
    [SerializeField] private int totalEnemies = 12;
    [SerializeField] private int detections = 2;
    [SerializeField] private bool stolen = true;
    [SerializeField] private int remainingHp = 75;
    [SerializeField] private int remainingArmor = 40;
    [SerializeField] private string operationTime = "05:32";
    [SerializeField] private string bestRecord = "04:58";
    [SerializeField] private bool isNewRecord;

    private Canvas resultCanvas;
    private GameObject resultRoot;

    private TextMeshProUGUI resultSubtitle;
    private Image titleLine;

    public static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    // 맵 분위기 강조색(맵 JSON ui_color)
    public static Color AccentColor => UiTheme.Accent;

    public static readonly Color FailureColor =
        new Color32(198, 76, 82, 255);

    public static readonly Color TextColor =
        new Color32(235, 239, 235, 255);

    private Color CurrentResultColor =>
        missionSuccess ? AccentColor : FailureColor;

    private void Start()
    {
        CreateEventSystem();
        CreateCanvas();
        BuildUI();

        // 독립 테스트용 자동 표시. 게임 씬에서는 ProjectBuilder가 끄고, 결과가 나올 때 MapUiBridge가 연다
        SetOpen(openOnStart);
    }

    private void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        new GameObject(
            "ResultEventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule)
        );
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject(
            "ResultCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        canvasObject.transform.SetParent(transform, false);

        resultCanvas = canvasObject.GetComponent<Canvas>();
        resultCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        resultCanvas.overrideSorting = true;
        resultCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void BuildUI()
    {
        resultRoot = new GameObject(
            "ResultRoot",
            typeof(RectTransform)
        );

        resultRoot.transform.SetParent(resultCanvas.transform, false);

        RectTransform root = resultRoot.GetComponent<RectTransform>();
        Stretch(root);

        Image dimmer = CreateImage(
            "BackgroundDimmer",
            root,
            new Color(0, 0, 0, 0.82f)
        );

        Stretch(dimmer.rectTransform);
        dimmer.raycastTarget = true;

        resultSubtitle = CreateText(
            "ResultSubtitle",
            "작전 종료 보고",
            root,
            48,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.25f, 0.88f),
            new Vector2(0.75f, 0.96f)
        );

        CreateText(
            "ResultSubLabel",
            "AFTER ACTION REPORT",
            root,
            14,
            new Color32(155, 169, 177, 255),
            TextAlignmentOptions.Center,
            new Vector2(0.35f, 0.855f),
            new Vector2(0.65f, 0.89f)
        );

        titleLine = CreateImage(
            "TitleLine",
            root,
            AccentColor
        );

        SetRect(
            titleLine.rectTransform,
            new Vector2(0.045f, 0.82f),
            new Vector2(0.955f, 0.823f)
        );

        // 세 영역 컴포넌트 준비
        if (leftUI == null)
            leftUI = GetComponent<Result_L>();

        if (leftUI == null)
            leftUI = gameObject.AddComponent<Result_L>();

        if (centerUI == null)
            centerUI = GetComponent<Result_C>();

        if (centerUI == null)
            centerUI = gameObject.AddComponent<Result_C>();

        if (rightUI == null)
            rightUI = GetComponent<Result_R>();

        if (rightUI == null)
            rightUI = gameObject.AddComponent<Result_R>();

        leftUI.Build(root, hudFont);
        centerUI.Build(root, hudFont);
        rightUI.Build(root, hudFont);

        RefreshResultUI();
    }

    /// <summary>
    /// 팀장 측에서 결과 데이터를 전달할 때 호출하는 통합 메서드.
    /// </summary>
    private int score;
    private string grade = "";

    public void SetResultData(
        string newMapName,
        string newMissionType,
        string newDifficulty,
        bool success,
        int newKills,
        int newTotalEnemies,
        int newDetections,
        bool newStolen,
        int newHp,
        int newArmor,
        string newOperationTime,
        string newBestRecord,
        bool newRecord,
        int newScore = 0,
        string newGrade = "")
    {
        score = newScore;
        grade = newGrade;
        mapName = newMapName;
        missionType = newMissionType;
        difficulty = newDifficulty;
        missionSuccess = success;
        kills = newKills;
        totalEnemies = newTotalEnemies;
        detections = newDetections;
        stolen = newStolen;
        remainingHp = newHp;
        remainingArmor = newArmor;
        operationTime = newOperationTime;
        bestRecord = newBestRecord;
        isNewRecord = newRecord;

        RefreshResultUI();
    }

    /// <summary>
    /// 저장된 결과 데이터를 각 영역에 다시 적용한다.
    /// </summary>
    public void RefreshResultUI()
    {
        if (leftUI == null || centerUI == null || rightUI == null)
            return;

        Color resultColor = CurrentResultColor;

        if (resultSubtitle != null)
            resultSubtitle.color = resultColor;

        if (titleLine != null)
            titleLine.color = resultColor;

        leftUI.SetData(
            mapName,
            missionType,
            difficulty,
            missionSuccess,
            score,
            grade
        );

        centerUI.SetData(
            missionType,
            missionSuccess,
            kills,
            totalEnemies,
            detections,
            stolen,
            remainingHp,
            remainingArmor
        );

        rightUI.SetData(
            operationTime,
            bestRecord,
            isNewRecord,
            missionSuccess
        );
    }

    public void SetOpen(bool open)
    {
        if (resultRoot != null)
            resultRoot.SetActive(open);
    }

    public bool IsOpen => resultRoot != null && resultRoot.activeSelf;

    private Image CreateImage(
        string objectName,
        Transform parent,
        Color color)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        Image image = obj.GetComponent<Image>();
        image.color = color;

        return image;
    }

    private TextMeshProUGUI CreateText(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        SetRect(rect, min, max);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.enableAutoSizing = false;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Truncate;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }

    internal static void SetRect(
        RectTransform rect,
        Vector2 min,
        Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    internal static void Stretch(RectTransform rect)
    {
        SetRect(rect, Vector2.zero, Vector2.one);
    }
}
