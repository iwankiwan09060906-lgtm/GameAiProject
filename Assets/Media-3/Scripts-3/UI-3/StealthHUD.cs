
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StealthHUD : MonoBehaviour
{
    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("아이콘 이미지")]
    [SerializeField] private Sprite suspicionImage;
    [SerializeField] private Sprite soundImage;
    [SerializeField] private Sprite soundWaveImage;

    [Header("색상")]
    [SerializeField]
    private Color panelColor =
        new Color32(23, 29, 36, 225);

    [SerializeField]
    private Color accentColor =
        new Color32(164, 214, 164, 255);

    [SerializeField]
    private Color suspicionColor =
        new Color32(213, 168, 76, 255);

    [SerializeField]
    private Color inactiveColor =
        new Color32(65, 77, 88, 255);


    // --------------------------------------------------
    // 패널 크기 및 위치
    // --------------------------------------------------

    private const float PanelWidth = 170f;
    private const float PanelHeight = 225f;

    private const float PanelPositionX = 845f;
    private const float PanelPositionY = -162.5f;

    // 게이지 위치
    private const float GaugeLeftX = -30f;
    private const float GaugeRightX = 40f;


    // --------------------------------------------------
    // UI 참조
    // --------------------------------------------------

    private Image suspicionFill;
    private Image soundFill;

    private TMP_Text suspicionValue;
    private TMP_Text soundValue;


    // --------------------------------------------------
    // 마지막 표시 값
    // --------------------------------------------------

    private int lastSuspicionText = int.MinValue;
    private int lastSoundText = int.MinValue;


    // --------------------------------------------------
    // 초기화
    // --------------------------------------------------

    private void Start()
    {
        CreateHUD();

        SetSuspicion(0f);
        SetSound(0f);
    }


    // --------------------------------------------------
    // 외부 시스템에서 전달받은 의심도 표시
    // --------------------------------------------------

    public void SetSuspicion(float value)
    {
        SetGauge(
            suspicionFill,
            suspicionValue,
            value,
            suspicionColor,
            ref lastSuspicionText
        );
    }


    // --------------------------------------------------
    // 외부 시스템에서 전달받은 소음 표시
    // --------------------------------------------------

    public void SetSound(float value)
    {
        SetGauge(
            soundFill,
            soundValue,
            value,
            accentColor,
            ref lastSoundText
        );
    }


    // --------------------------------------------------
    // 게이지 갱신
    // --------------------------------------------------

    private void SetGauge(
        Image fill,
        TMP_Text valueText,
        float value,
        Color activeColor,
        ref int lastDisplayedValue)
    {
        if (fill == null || valueText == null)
            return;

        value = Mathf.Clamp(value, 0f, 100f);

        Color targetColor =
            value > 0f ? activeColor : inactiveColor;

        if (fill.color != targetColor)
            fill.color = targetColor;

        float fillAmount = value / 100f;

        if (!Mathf.Approximately(
            fill.fillAmount,
            fillAmount))
        {
            fill.fillAmount = fillAmount;
        }

        int displayedValue = Mathf.RoundToInt(value);

        if (lastDisplayedValue != displayedValue)
        {
            lastDisplayedValue = displayedValue;
            valueText.text = displayedValue + "%";
        }
    }


    // --------------------------------------------------
    // HUD 생성
    // --------------------------------------------------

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

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;


        // 패널
        GameObject panel = CreateObject(
            "StealthPanel",
            canvasObject.transform,
            new Vector2(PanelWidth, PanelHeight),
            new Vector2(0.5f, 0.5f),
            new Vector2(PanelPositionX, PanelPositionY),
            new Vector2(0.5f, 0.5f)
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
            soundImage,
            soundWaveImage,
            out soundFill,
            out soundValue
        );
    }


    // --------------------------------------------------
    // 게이지 생성
    // --------------------------------------------------

    private void CreateGauge(
        Transform parent,
        string objectName,
        string title,
        float centerX,
        Sprite iconSprite,
        Sprite secondIconSprite,
        out Image fill,
        out TMP_Text valueText)
    {
        // 제목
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


        // 게이지 채움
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


        // 첫 번째 아이콘
        if (iconSprite != null)
        {
            Vector2 iconPosition =
                secondIconSprite == null
                    ? new Vector2(centerX, -148)
                    : new Vector2(centerX - 8, -148);

            Vector2 iconSize =
                secondIconSprite == null
                    ? new Vector2(42, 42)
                    : new Vector2(28, 28);

            CreateIcon(
                objectName + "Icon",
                parent,
                iconSprite,
                iconPosition,
                iconSize
            );
        }


        // 두 번째 아이콘
        if (secondIconSprite != null)
        {
            CreateIcon(
                objectName + "WaveIcon",
                parent,
                secondIconSprite,
                new Vector2(centerX + 8, -148),
                new Vector2(28, 28)
            );
        }


        // 수치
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


    // --------------------------------------------------
    // 아이콘 생성
    // --------------------------------------------------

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

        Image image = icon.AddComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = inactiveColor;
        image.raycastTarget = false;
    }


    // --------------------------------------------------
    // UI 오브젝트 생성
    // --------------------------------------------------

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


    // --------------------------------------------------
    // TMP 텍스트 생성
    // --------------------------------------------------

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

        text.font =
            hudFont != null
                ? hudFont
                : TMP_Settings.defaultFontAsset;

        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.enableAutoSizing = false;

        return text;
    }
}
