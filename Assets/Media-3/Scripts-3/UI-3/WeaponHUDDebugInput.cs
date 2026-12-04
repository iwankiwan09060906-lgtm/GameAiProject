
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 실제 WeaponHUD와 독립적으로 작동하는 테스트용 HUD.
/// MVP 데이터나 기존 WeaponHUD를 수정하지 않는다.
/// Inspector에서 무기와 수치를 직접 변경할 수 있다.
/// </summary>
[DisallowMultipleComponent]
public sealed class WeaponHUDDebugInput : MonoBehaviour
{
    [Header("무기 슬롯")]
    [Range(1, 3)]
    [SerializeField] private int selectedSlot = 1;

    [Header("무기 이미지")]
    [SerializeField] private Sprite pistolImage;
    [SerializeField] private Sprite silencedPistolImage;
    [SerializeField] private Sprite rifleImage;

    [Header("탄약 이미지")]
    [SerializeField] private Sprite ammoSingleImage;
    [SerializeField] private Sprite ammoBurstImage;

    [Header("보조 장비 이미지")]
    [SerializeField] private Sprite smokeImage;
    [SerializeField] private Sprite nvgImage;

    [Header("탄약 수치")]
    [SerializeField] private int magazine = 12;
    [SerializeField] private int maxMagazine = 15;
    [SerializeField] private int reserveAmmo = 60;

    [Header("보조 장비 수치")]
    [SerializeField] private int smokeCount = 3;
    [SerializeField] private int nvgSeconds = 60;

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("테스트 HUD 위치")]
    [SerializeField]
    private Vector2 panelPosition = new Vector2(-30f, 320f);

    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static readonly Color AccentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color InactiveColor =
        new Color32(65, 77, 88, 255);

    private static readonly Color White = Color.white;

    // 전체 판넬 크기
    private const float PanelWidth = 390f;
    private const float PanelHeight = 225f;

    // 무기 이미지 판넬 크기
    private const float WeaponImageWidth = 255f;
    private const float WeaponImageHeight = 100f;

    private Canvas canvas;

    private Image weaponImage;
    private Image[] ammoIndicators = new Image[3];

    private Image smokeIcon;
    private Image nvgIcon;

    private TMP_Text weaponNameText;
    private TMP_Text ammoInfoText;
    private TMP_Text smokeCountText;
    private TMP_Text nvgTimeText;

    private TMP_Text[] slotTexts = new TMP_Text[3];

    private int previousSlot = -1;

    private void Start()
    {
        CreateHUD();
        RefreshHUD();
    }

    private void Update()
    {
        // Inspector에서 값을 바꾸면 화면에 즉시 반영
        RefreshHUD();
    }

    // --------------------------------------------------
    // HUD 갱신
    // --------------------------------------------------

    private void RefreshHUD()
    {
        if (weaponImage == null)
            return;

        selectedSlot = Mathf.Clamp(selectedSlot, 1, 3);

        Sprite selectedWeaponImage = null;
        string weaponName = "";

        switch (selectedSlot)
        {
            case 1:
                selectedWeaponImage = pistolImage;
                weaponName = "P9";
                break;

            case 2:
                selectedWeaponImage = silencedPistolImage;
                weaponName = "P9SD";
                break;

            case 3:
                selectedWeaponImage = rifleImage;
                weaponName = "AR-30";
                break;
        }

        // 무기 이름과 이미지
        weaponNameText.text = weaponName;

        weaponImage.sprite = selectedWeaponImage;
        weaponImage.enabled = selectedWeaponImage != null;

        // 탄약 정보
        magazine = Mathf.Max(0, magazine);
        maxMagazine = Mathf.Max(0, maxMagazine);
        reserveAmmo = Mathf.Max(0, reserveAmmo);

        ammoInfoText.text =
            "MAG  " + magazine + " / " + maxMagazine +
            "       RES  " + reserveAmmo;

        // 탄약 이미지
        if (previousSlot != selectedSlot)
        {
            UpdateAmmoIndicators();
            previousSlot = selectedSlot;
        }

        // 무기 슬롯 강조
        for (int i = 0; i < slotTexts.Length; i++)
        {
            slotTexts[i].color =
                selectedSlot == i + 1
                    ? AccentColor
                    : InactiveColor;
        }

        // 연막탄
        smokeCount = Mathf.Max(0, smokeCount);
        smokeCountText.text = "x" + smokeCount;

        smokeIcon.color =
            smokeImage != null ? White : InactiveColor;

        // NVG
        nvgSeconds = Mathf.Max(0, nvgSeconds);
        nvgTimeText.text = nvgSeconds + "s";

        nvgIcon.color =
            nvgSeconds > 0 ? White : InactiveColor;
    }

    // --------------------------------------------------
    // 탄약 이미지
    // --------------------------------------------------

    private void UpdateAmmoIndicators()
    {
        // 첫 번째 탄약 이미지 초기화
        ammoIndicators[0].enabled = false;
        ammoIndicators[0].sprite = null;
        ammoIndicators[0].rectTransform.localRotation =
            Quaternion.identity;
        ammoIndicators[0].rectTransform.localScale = Vector3.one;

        // 두 번째 탄약 이미지 초기화
        ammoIndicators[1].enabled = false;
        ammoIndicators[1].sprite = null;
        ammoIndicators[1].rectTransform.localRotation =
            Quaternion.identity;
        ammoIndicators[1].rectTransform.localScale = Vector3.one;

        // 세 번째 탄약 이미지 초기화
        ammoIndicators[2].enabled = false;
        ammoIndicators[2].sprite = null;
        ammoIndicators[2].rectTransform.localRotation =
            Quaternion.identity;
        ammoIndicators[2].rectTransform.localScale = Vector3.one;

        // 슬롯 1, 2 : 단발 이미지
        if (selectedSlot == 1 || selectedSlot == 2)
        {
            Image icon = ammoIndicators[0];

            icon.sprite = ammoSingleImage;
            icon.enabled = ammoSingleImage != null;

            RectTransform rect = icon.rectTransform;

            rect.anchorMin = new Vector2(0.28f, 0.12f);
            rect.anchorMax = new Vector2(1.24f, 0.96f);

            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            rect.localRotation =
                Quaternion.Euler(0f, 0f, -90f);

            rect.localScale =
                new Vector3(1.5f, 1.5f, 1f);
        }

        // 슬롯 3 : 연발 이미지 3개
        else if (selectedSlot == 3)
        {
            // 첫 번째 탄약 이미지
            Image icon1 = ammoIndicators[0];

            icon1.sprite = ammoBurstImage;
            icon1.enabled = ammoBurstImage != null;

            RectTransform rect1 = icon1.rectTransform;

            rect1.anchorMin = new Vector2(0.28f, 0.515f);
            rect1.anchorMax = new Vector2(1.28f, 0.785f);

            rect1.offsetMin = Vector2.zero;
            rect1.offsetMax = Vector2.zero;

            rect1.localRotation =
                Quaternion.Euler(0f, 0f, -90f);

            rect1.localScale =
                new Vector3(2.5f, 2.5f, 1f);

            // 두 번째 탄약 이미지
            Image icon2 = ammoIndicators[1];

            icon2.sprite = ammoBurstImage;
            icon2.enabled = ammoBurstImage != null;

            RectTransform rect2 = icon2.rectTransform;

            rect2.anchorMin = new Vector2(0.28f, 0.385f);
            rect2.anchorMax = new Vector2(1.28f, 0.655f);

            rect2.offsetMin = Vector2.zero;
            rect2.offsetMax = Vector2.zero;

            rect2.localRotation =
                Quaternion.Euler(0f, 0f, -90f);

            rect2.localScale =
                new Vector3(2.5f, 2.5f, 1f);

            // 세 번째 탄약 이미지
            Image icon3 = ammoIndicators[2];

            icon3.sprite = ammoBurstImage;
            icon3.enabled = ammoBurstImage != null;

            RectTransform rect3 = icon3.rectTransform;

            // 1, 2번 탄약 이미지와 X 좌표 통일
            rect3.anchorMin = new Vector2(0.28f, 0.255f);
            rect3.anchorMax = new Vector2(1.28f, 0.525f);

            rect3.offsetMin = Vector2.zero;
            rect3.offsetMax = Vector2.zero;

            rect3.localRotation =
                Quaternion.Euler(0f, 0f, -90f);

            rect3.localScale =
                new Vector3(2.5f, 2.5f, 1f);
        }
    }

    // --------------------------------------------------
    // HUD 생성
    // --------------------------------------------------

    private void CreateHUD()
    {
        GameObject canvasObject =
            new GameObject("WeaponHUD_DebugCanvas");

        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;

        // ----------------------------------------------
        // 전체 판넬
        // ----------------------------------------------

        GameObject panel = CreateObject(
            "DebugWeaponPanel",
            canvasObject.transform,
            new Vector2(PanelWidth, PanelHeight),
            new Vector2(1, 0),
            panelPosition
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.pivot = new Vector2(1, 0);

        Image background = panel.AddComponent<Image>();
        background.color = PanelColor;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = AccentColor;
        outline.effectDistance = new Vector2(1, -1);

        Transform root = panel.transform;

        // 무기 이름
        weaponNameText = CreateText(
            "WeaponName",
            root,
            "",
            20,
            AccentColor,
            new Vector2(16, -12),
            new Vector2(260, 28),
            TextAlignmentOptions.Left
        );

        // 탄약 표시 영역
        GameObject ammoArea = CreateObject(
            "AmmoIndicatorArea",
            root,
            new Vector2(55, 100),
            new Vector2(0, 1),
            new Vector2(5, -48)
        );

        for (int i = 0; i < 3; i++)
        {
            ammoIndicators[i] = CreateImage(
                "AmmoIndicator_" + i,
                ammoArea.transform,
                null,
                Vector2.zero,
                Vector2.zero
            );

            ammoIndicators[i].rectTransform.pivot =
                new Vector2(0.5f, 0.5f);

            ammoIndicators[i].enabled = false;
        }

        // 연막탄
        smokeIcon = CreateImage(
            "SmokeIcon",
            root,
            smokeImage,
            new Vector2(25, -140),
            new Vector2(35, 35)
        );

        smokeCountText = CreateText(
            "SmokeCount",
            root,
            "x0",
            16,
            White,
            new Vector2(66, -142),
            new Vector2(55, 30),
            TextAlignmentOptions.Left
        );

        // NVG
        nvgIcon = CreateImage(
            "NVGIcon",
            root,
            nvgImage,
            new Vector2(25, -187),
            new Vector2(35, 35)
        );

        nvgTimeText = CreateText(
            "NVGTime",
            root,
            "60s",
            16,
            White,
            new Vector2(66, -189),
            new Vector2(55, 30),
            TextAlignmentOptions.Left
        );

        // ----------------------------------------------
        // 무기 이미지 영역
        // 판넬만 살짝 키우고 오른쪽과 위쪽 여백 축소
        // ----------------------------------------------

        GameObject imageArea = CreateObject(
            "WeaponImageArea",
            root,
            new Vector2(
                WeaponImageWidth,
                WeaponImageHeight
            ),
            new Vector2(0, 1),
            new Vector2(125, -32)
        );

        Image imageBackground =
            imageArea.AddComponent<Image>();

        imageBackground.color =
            new Color32(35, 45, 54, 255);

        imageBackground.raycastTarget = false;

        // 총 이미지 크기는 기존 188 x 68 유지
        weaponImage = CreateImage(
            "WeaponSprite",
            imageArea.transform,
            null,
            Vector2.zero,
            new Vector2(188, 68)
        );

        RectTransform weaponRect =
            weaponImage.rectTransform;

        // 무기 이미지 영역의 중앙에 배치
        weaponRect.anchorMin = new Vector2(0.5f, 0.5f);
        weaponRect.anchorMax = new Vector2(0.5f, 0.5f);
        weaponRect.pivot = new Vector2(0.5f, 0.5f);
        weaponRect.anchoredPosition = Vector2.zero;

        weaponImage.preserveAspect = true;
        weaponImage.enabled = false;

        // 탄약 수치
        ammoInfoText = CreateText(
            "AmmoInfo",
            root,
            "",
            14,
            White,
            new Vector2(140, -155),
            new Vector2(235, 30),
            TextAlignmentOptions.Center
        );

        // 무기 슬롯
        for (int i = 0; i < 3; i++)
        {
            slotTexts[i] = CreateText(
                "WeaponSlot_" + (i + 1),
                root,
                (i + 1).ToString(),
                17,
                InactiveColor,
                Vector2.zero,
                new Vector2(48, 27),
                TextAlignmentOptions.Center
            );

            RectTransform rect = slotTexts[i].rectTransform;

            // 기존 슬롯의 화면상 X 위치를 유지
            rect.anchorMin = new Vector2(258f / PanelWidth, 0f);
            rect.anchorMax = new Vector2(258f / PanelWidth, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.anchoredPosition =
                new Vector2((i - 1) * 58, 25);
        }
    }

    // --------------------------------------------------
    // UI 생성 보조 함수
    // --------------------------------------------------

    private Image CreateImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size)
    {
        GameObject obj = CreateObject(
            objectName,
            parent,
            size,
            new Vector2(0, 1),
            position
        );

        Image image = obj.AddComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = White;
        image.raycastTarget = false;

        return image;
    }

    private GameObject CreateObject(
        string objectName,
        Transform parent,
        Vector2 size,
        Vector2 anchor,
        Vector2 position)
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
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        return obj;
    }

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string value,
        float fontSize,
        Color color,
        Vector2 position,
        Vector2 size,
        TextAlignmentOptions alignment)
    {
        GameObject obj = CreateObject(
            objectName,
            parent,
            size,
            new Vector2(0, 1),
            position
        );

        TMP_Text text =
            obj.AddComponent<TextMeshProUGUI>();

        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }
}
