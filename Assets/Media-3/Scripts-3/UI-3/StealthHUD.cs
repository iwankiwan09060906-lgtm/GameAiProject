
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAi;

[DisallowMultipleComponent]
public sealed class StealthHUD : MonoBehaviour
{
    [Header("게임 데이터 연결")]
    [SerializeField] private GameManager gameManager;

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("아이콘 이미지")]
    [SerializeField] private Sprite suspicionImage;
    [SerializeField] private Sprite soundImage;
    [SerializeField] private Sprite soundWaveImage;

    [Header("색상")]
    [SerializeField]
    private Color panelColor = new Color32(23, 29, 36, 225);

    [SerializeField]
    private Color accentColor = new Color32(164, 214, 164, 255);

    [SerializeField]
    private Color suspicionColor = new Color32(213, 168, 76, 255);

    [SerializeField]
    private Color inactiveColor = new Color32(65, 77, 88, 255);

    // 팀장 HUD와 동일한 소음 계산 기준
    private const float NoiseScale = 25f;
    private const float NoiseWindow = 0.5f;

    // 의심도 갱신 주기
    private const float SuspicionUpdateInterval = 0.1f;

    // GameManager 재탐색 주기
    private const float GameManagerSearchInterval = 1f;

    // 패널 크기와 게이지 배치
    private const float PanelWidth = 170f;
    private const float GaugeLeftX = -30f;
    private const float GaugeRightX = 40f;

    private Image suspicionFill;
    private Image soundFill;

    private TMP_Text suspicionValue;
    private TMP_Text soundValue;

    private float noiseLevel;
    private float noiseTime = float.NegativeInfinity;

    private float nextSuspicionUpdate;
    private float nextGameManagerSearch;

    private int lastSuspicionText = int.MinValue;
    private int lastSoundText = int.MinValue;

    private void OnEnable()
    {
        // 플레이어 소음 이벤트 수신
        EventBus.Subscribe<NoiseEvent>(OnNoise);
    }

    private void OnDisable()
    {
        // 비활성화 시 이벤트 구독 해제
        EventBus.Unsubscribe<NoiseEvent>(OnNoise);
    }

    private void Start()
    {
        CreateHUD();

        // Inspector에 지정되지 않았다면 GameManager 탐색
        FindGameManager();

        SetSuspicion(0f);
        SetSound(0f);

        nextSuspicionUpdate = Time.unscaledTime;
        nextGameManagerSearch =
            Time.unscaledTime + GameManagerSearchInterval;
    }

    private void Update()
    {
        // GameManager를 찾지 못했다면 일정 간격으로 재탐색
        if (gameManager == null)
        {
            if (Time.unscaledTime >= nextGameManagerSearch)
            {
                FindGameManager();

                nextGameManagerSearch =
                    Time.unscaledTime + GameManagerSearchInterval;
            }

            if (gameManager == null)
            {
                SetSuspicion(0f);
                UpdateSound();
                return;
            }
        }

        // 게임 초기화 전에는 적 데이터를 읽지 않는다
        if (!gameManager.IsReady)
        {
            SetSuspicion(0f);
            UpdateSound();
            return;
        }

        // 의심도는 0.1초 간격으로 갱신
        if (Time.unscaledTime >= nextSuspicionUpdate)
        {
            UpdateSuspicion();

            nextSuspicionUpdate =
                Time.unscaledTime + SuspicionUpdateInterval;
        }

        UpdateSound();
    }

    // GameManager 탐색
    private void FindGameManager()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
    }

    // 살아 있는 적 중 가장 높은 의심도를 표시
    private void UpdateSuspicion()
    {
        float highestSuspicion = 0f;

        foreach (EnemyController enemy in gameManager.Enemies)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            float value = enemy.Suspicion.Value;

            if (value > highestSuspicion)
                highestSuspicion = value;
        }

        SetSuspicion(highestSuspicion);
    }

    // 플레이어가 발생시킨 소음 이벤트 수신
    private void OnNoise(NoiseEvent e)
    {
        if (e.sourceId != EntityIds.Player)
            return;

        // 팀장 HUD와 동일한 방식으로 소음 수치 계산
        float level = e.radius / NoiseScale;

        // 최근 0.5초 동안 가장 큰 소음 유지
        if (GameClock.Time - noiseTime > NoiseWindow ||
            level >= noiseLevel)
        {
            noiseLevel = level;
            noiseTime = GameClock.Time;
        }
    }

    // 소음 발생 후 시간이 지나면 게이지 감소
    private void UpdateSound()
    {
        if (GameClock.Time - noiseTime > NoiseWindow)
            noiseLevel = 0f;

        SetSound(noiseLevel * 100f);
    }

    // 의심도 게이지와 수치 갱신
    public void SetSuspicion(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);

        if (suspicionFill == null || suspicionValue == null)
            return;

        // 0이면 회색, 수치가 생기면 의심도 색상 표시
        suspicionFill.color =
            value > 0f ? suspicionColor : inactiveColor;

        suspicionFill.fillAmount = value / 100f;

        int displayedValue = Mathf.RoundToInt(value);

        if (lastSuspicionText != displayedValue)
        {
            suspicionValue.text = displayedValue + "%";
            lastSuspicionText = displayedValue;
        }
    }

    // 소음 게이지와 수치 갱신
    public void SetSound(float value)
    {
        value = Mathf.Clamp(value, 0f, 100f);

        if (soundFill == null || soundValue == null)
            return;

        // 0이면 회색, 수치가 생기면 소음 색상 표시
        soundFill.color =
            value > 0f ? accentColor : inactiveColor;

        soundFill.fillAmount = value / 100f;

        int displayedValue = Mathf.RoundToInt(value);

        if (lastSoundText != displayedValue)
        {
            soundValue.text = displayedValue + "%";
            lastSoundText = displayedValue;
        }
    }

    // Canvas와 HUD 패널 생성
    private void CreateHUD()
    {
        GameObject canvasObject =
            new GameObject("StealthHUDCanvas");

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 화면 오른쪽 위에 패널 배치
        GameObject panel = CreateObject(
            "StealthPanel",
            canvasObject.transform,
            new Vector2(PanelWidth, 225),
            new Vector2(1, 1),
            new Vector2(-30, -30),
            new Vector2(1, 1)
        );

        Image background = panel.AddComponent<Image>();
        background.color = panelColor;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = accentColor;
        outline.effectDistance = new Vector2(1, -1);

        // 왼쪽: 적 의심도
        CreateGauge(
            panel.transform,
            "Suspicion",
            "SUS",
            GaugeLeftX,
            suspicionColor,
            suspicionImage,
            null,
            out suspicionFill,
            out suspicionValue
        );

        // 오른쪽: 플레이어 소음
        CreateGauge(
            panel.transform,
            "Sound",
            "SND",
            GaugeRightX,
            accentColor,
            soundImage,
            soundWaveImage,
            out soundFill,
            out soundValue
        );
    }

    // 제목, 게이지, 아이콘, 수치 생성
    private void CreateGauge(
        Transform parent,
        string objectName,
        string title,
        float centerX,
        Color fillColor,
        Sprite iconSprite,
        Sprite secondIconSprite,
        out Image fill,
        out TMP_Text valueText)
    {
        // 게이지 제목
        CreateText(
            objectName + "Title",
            parent,
            title,
            16,
            Color.white,
            new Vector2(centerX, -12),
            new Vector2(70, 24)
        );

        // 게이지 배경
        GameObject bar = CreateObject(
            objectName + "Bar",
            parent,
            new Vector2(13, 95),
            new Vector2(0.5f, 1),
            new Vector2(centerX, -42),
            new Vector2(0.5f, 1)
        );

        Image barBackground = bar.AddComponent<Image>();
        barBackground.color = inactiveColor;

        // 게이지 채움 영역
        GameObject fillObject = CreateObject(
            objectName + "Fill",
            bar.transform,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            new Vector2(0.5f, 0.5f)
        );

        RectTransform fillRect =
            fillObject.GetComponent<RectTransform>();

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        fill = fillObject.AddComponent<Image>();
        fill.color = inactiveColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Vertical;
        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
        fill.fillAmount = 0f;

        // 의심도 아이콘은 하나만 중앙 배치
        if (secondIconSprite == null)
        {
            CreateIcon(
                objectName + "Icon",
                parent,
                iconSprite,
                new Vector2(centerX, -148),
                new Vector2(42, 42)
            );
        }
        else
        {
            // 소음 아이콘 두 개를 중앙에 가깝게 가로 배치
            CreateIcon(
                objectName + "Icon",
                parent,
                iconSprite,
                new Vector2(centerX - 8, -148),
                new Vector2(28, 28)
            );

            CreateIcon(
                objectName + "WaveIcon",
                parent,
                secondIconSprite,
                new Vector2(centerX + 8, -148),
                new Vector2(28, 28)
            );
        }

        // 게이지 수치
        valueText = CreateText(
            objectName + "Value",
            parent,
            "0%",
            13,
            Color.white,
            new Vector2(centerX, -195),
            new Vector2(70, 20)
        );
    }

    // 아이콘 이미지 생성
    private void CreateIcon(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size)
    {
        GameObject icon = CreateObject(
            objectName,
            parent,
            size,
            new Vector2(0.5f, 1),
            position,
            new Vector2(0.5f, 1)
        );

        Image iconImage = icon.AddComponent<Image>();

        iconImage.sprite = sprite;
        iconImage.preserveAspect = true;

        // 모든 아이콘은 처음에 회색으로 표시
        iconImage.color = inactiveColor;
        iconImage.raycastTarget = false;
    }

    // UI 오브젝트와 RectTransform 생성
    private GameObject CreateObject(
        string objectName,
        Transform parent,
        Vector2 size,
        Vector2 anchor,
        Vector2 position,
        Vector2 pivot)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        return obj;
    }

    // TMP 텍스트 생성
    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string value,
        float fontSize,
        Color color,
        Vector2 position,
        Vector2 size)
    {
        GameObject obj = CreateObject(
            objectName,
            parent,
            size,
            new Vector2(0.5f, 1),
            position,
            new Vector2(0.5f, 1)
        );

        TMP_Text text =
            obj.AddComponent<TextMeshProUGUI>();

        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.enableAutoSizing = false;

        text.font = hudFont != null
            ? hudFont
            : TMP_Settings.defaultFontAsset;

        return text;
    }
}
