
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAi;

[DisallowMultipleComponent]
public sealed class WeaponHUD : MonoBehaviour
{
    [Header("MVP")]
    [SerializeField] private GameManager gameManager;

    [Header("Font")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("Weapon Sprites")]
    [SerializeField] private Sprite pistolImage;
    [SerializeField] private Sprite silencedPistolImage;
    [SerializeField] private Sprite rifleImage;

    [Header("Ammo Indicator Sprites")]
    [Tooltip("슬롯 1, 2에 사용할 단발 표시 이미지")]
    [SerializeField] private Sprite ammoSingleImage;

    [Tooltip("슬롯 3에 사용할 연발 표시 이미지")]
    [SerializeField] private Sprite ammoBurstImage;

    [Header("Utility Sprites")]
    [SerializeField] private Sprite smokeImage;
    [SerializeField] private Sprite nvgImage;

    [Header("Reload Animation")]
    [SerializeField] private float reloadFadeSpeed = 3f;
    [SerializeField] private float reloadMinAlpha = 0.2f;

    // HUD 색상
    private static readonly Color32 PanelColor =
        new Color32(23, 29, 36, 225);

    private static readonly Color32 AccentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color32 InactiveColor =
        new Color32(65, 77, 88, 255);

    private static readonly Color White = Color.white;

    private const float NvgMaxBatterySeconds = 60f;

    // 패널 크기
    private const float PanelWidth = 390f;
    private const float PanelHeight = 225f;

    private const float WeaponImageWidth = 255f;
    private const float WeaponImageHeight = 100f;

    private readonly Image[] ammoIndicators = new Image[3];
    private readonly TMP_Text[] slotTexts = new TMP_Text[3];

    private Image weaponImage;
    private Image nvgIcon;

    private TMP_Text weaponNameText;
    private TMP_Text ammoInfoText;
    private TMP_Text smokeCountText;
    private TMP_Text nvgBatteryText;

    private WeaponInventory inventory;

    // 현재 무기 및 슬롯
    private string currentWeaponId;
    private int currentWeaponSlot = -1;

    // UI 상태
    private bool connected;
    private bool hudCreated;
    private bool isReloading;

    // 무기 정보 캐시
    private string lastWeaponName;
    private int lastMag = int.MinValue;
    private int lastMagSize = int.MinValue;
    private int lastReserve = int.MinValue;

    // 유틸리티 정보 캐시
    private int lastSmokeCount = int.MinValue;
    private int lastNvgSeconds = int.MinValue;

    // --------------------------------------------------
    // 생명주기
    // --------------------------------------------------

    private void OnEnable()
    {
        EventBus.Subscribe<AmmoChangedEvent>(OnAmmoChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<AmmoChangedEvent>(OnAmmoChanged);
    }

    private void Start()
    {
        CreateHUD();
        hudCreated = true;

        TryConnectToMVP();
    }

    private void Update()
    {
        if (!hudCreated)
            return;

        if (!connected)
        {
            TryConnectToMVP();
            return;
        }

        RefreshWeapon();
        RefreshUtility();
        UpdateReloadAnimation();
    }

    // --------------------------------------------------
    // MVP 연결
    // --------------------------------------------------

    private void TryConnectToMVP()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        if (gameManager == null || gameManager.Weapons == null)
            return;

        inventory = gameManager.Weapons.Inventory;

        if (inventory == null || inventory.Current == null)
            return;

        connected = true;

        RefreshWeapon();
        RefreshUtility();
    }

    private void OnAmmoChanged(AmmoChangedEvent evt)
    {
        if (!hudCreated)
            return;

        if (!connected)
        {
            TryConnectToMVP();
            return;
        }

        RefreshWeapon();
    }

    // --------------------------------------------------
    // 무기 정보
    // --------------------------------------------------

    private void RefreshWeapon()
    {
        if (inventory == null || inventory.Current == null)
            return;

        WeaponSlot slot = inventory.Current;
        WeaponDef def = slot.Def;

        if (def == null)
            return;

        if (lastWeaponName != def.display_name)
        {
            lastWeaponName = def.display_name;
            weaponNameText.text = def.display_name;
        }

        if (lastMag != slot.Mag ||
            lastMagSize != def.mag_size ||
            lastReserve != slot.Reserve)
        {
            lastMag = slot.Mag;
            lastMagSize = def.mag_size;
            lastReserve = slot.Reserve;

            ammoInfoText.text =
                "MAG  " + slot.Mag + " / " + def.mag_size +
                "       RES  " + slot.Reserve;
        }

        UpdateWeaponImage(def.id);
        UpdateSelectedSlot(inventory.CurrentIndex + 1);
    }

    private void UpdateWeaponImage(string weaponId)
    {
        if (weaponId == currentWeaponId)
            return;

        currentWeaponId = weaponId;

        Sprite sprite = null;

        switch (weaponId)
        {
            case "pistol":
                sprite = pistolImage;
                break;

            case "silenced_pistol":
                sprite = silencedPistolImage;
                break;

            case "rifle":
                sprite = rifleImage;
                break;
        }

        weaponImage.sprite = sprite;
        weaponImage.enabled = sprite != null;
        weaponImage.color = White;

        if (sprite == null)
        {
            Debug.LogWarning(
                "[WeaponHUD] Missing weapon sprite: " + weaponId
            );
        }
    }

    // --------------------------------------------------
    // 무기 슬롯 및 탄약 표시
    // --------------------------------------------------

    private void UpdateSelectedSlot(int selectedSlot)
    {
        // 슬롯이 바뀐 경우에만 탄약 이미지와 슬롯 색상을 갱신한다.
        if (currentWeaponSlot == selectedSlot)
            return;

        currentWeaponSlot = selectedSlot;

        // 기존 탄약 이미지 초기화
        for (int i = 0; i < ammoIndicators.Length; i++)
        {
            Image icon = ammoIndicators[i];

            icon.enabled = false;
            icon.sprite = null;
            icon.color = White;

            icon.rectTransform.localRotation = Quaternion.identity;
            icon.rectTransform.localScale = Vector3.one;
        }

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
            rect.localRotation = Quaternion.Euler(0f, 0f, -90f);
            rect.localScale = new Vector3(1.5f, 1.5f, 1f);
        }
        // 슬롯 3 : 연발 이미지 3개
        else if (selectedSlot == 3)
        {
            float[,] yAnchors =
            {
                { 0.515f, 0.785f },
                { 0.385f, 0.655f },
                { 0.255f, 0.525f }
            };

            for (int i = 0; i < ammoIndicators.Length; i++)
            {
                Image icon = ammoIndicators[i];

                icon.sprite = ammoBurstImage;
                icon.enabled = ammoBurstImage != null;

                RectTransform rect = icon.rectTransform;

                rect.anchorMin = new Vector2(0.28f, yAnchors[i, 0]);
                rect.anchorMax = new Vector2(1.28f, yAnchors[i, 1]);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.localRotation = Quaternion.Euler(0f, 0f, -90f);
                rect.localScale = new Vector3(2.5f, 2.5f, 1f);
            }
        }

        // 슬롯 선택 색상
        for (int i = 0; i < slotTexts.Length; i++)
        {
            slotTexts[i].color =
                selectedSlot == i + 1 ? AccentColor : InactiveColor;
        }
    }

    // --------------------------------------------------
    // 재장전 애니메이션
    // --------------------------------------------------

    public void SetReloadingVisual(bool reloading)
    {
        if (isReloading == reloading)
            return;

        isReloading = reloading;

        if (!isReloading)
        {
            for (int i = 0; i < ammoIndicators.Length; i++)
            {
                if (ammoIndicators[i] != null)
                    ammoIndicators[i].color = White;
            }
        }
    }

    private void UpdateReloadAnimation()
    {
        if (!isReloading)
            return;

        float alpha = Mathf.Lerp(
            reloadMinAlpha,
            1f,
            Mathf.PingPong(Time.unscaledTime * reloadFadeSpeed, 1f)
        );

        Color fadeColor = new Color(1f, 1f, 1f, alpha);

        for (int i = 0; i < ammoIndicators.Length; i++)
        {
            if (ammoIndicators[i] != null && ammoIndicators[i].enabled)
                ammoIndicators[i].color = fadeColor;
        }
    }

    // --------------------------------------------------
    // 연막탄 / NVG
    // --------------------------------------------------

    private void RefreshUtility()
    {
        if (gameManager == null)
            return;

        // 연막탄 개수가 변경된 경우에만 갱신
        if (gameManager.Smokes != null)
        {
            int smokeCount = gameManager.Smokes.Count;

            if (lastSmokeCount != smokeCount)
            {
                lastSmokeCount = smokeCount;
                smokeCountText.text = "x" + smokeCount;
            }
        }

        // NVG 배터리 표시
        float batterySeconds =
            Mathf.Clamp01(gameManager.NightVisionRatio) *
            NvgMaxBatterySeconds;

        int displayedSeconds = Mathf.CeilToInt(batterySeconds);

        if (lastNvgSeconds != displayedSeconds)
        {
            lastNvgSeconds = displayedSeconds;
            nvgBatteryText.text = displayedSeconds + "s";
        }

        Color targetColor =
            batterySeconds > 0f ? White : InactiveColor;

        if (nvgIcon.color != targetColor)
            nvgIcon.color = targetColor;
    }

    // --------------------------------------------------
    // HUD 생성
    // --------------------------------------------------

    private void CreateHUD()
    {
        GameObject canvasObject = new GameObject("WeaponHUDCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 전체 무기 패널
        GameObject panel = new GameObject(
            "WeaponPanel",
            typeof(RectTransform)
        );

        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panelRect.anchoredPosition = new Vector2(735f, -397.5f);

        Image background = panel.AddComponent<Image>();
        background.color = PanelColor;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = AccentColor;
        outline.effectDistance = new Vector2(1, -1);

        Transform root = panel.transform;

        // 무기 이름
        weaponNameText = CreateText(
            "WeaponName", root, "", 20, AccentColor,
            new Vector2(16, -12), new Vector2(260, 28),
            TextAlignmentOptions.Left
        );

        // 탄약 표시 영역
        GameObject ammoArea = CreateUIObject(
            "AmmoIndicatorArea", root,
            new Vector2(55, 100), new Vector2(0, 1),
            new Vector2(5, -48)
        );

        ammoArea.GetComponent<RectTransform>().pivot =
            new Vector2(0, 1);

        for (int i = 0; i < ammoIndicators.Length; i++)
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
        CreateUtilityImage(
            "SmokeIcon", root, smokeImage,
            new Vector2(25, -140), new Vector2(35, 35)
        );

        smokeCountText = CreateText(
            "SmokeCount", root, "x0", 16, White,
            new Vector2(66, -142), new Vector2(55, 30),
            TextAlignmentOptions.Left
        );

        // 야간 투시경
        nvgIcon = CreateUtilityImage(
            "NVGIcon", root, nvgImage,
            new Vector2(25, -187), new Vector2(35, 35)
        );

        nvgBatteryText = CreateText(
            "NVGBattery", root, "60s", 16, White,
            new Vector2(66, -189), new Vector2(55, 30),
            TextAlignmentOptions.Left
        );

        // 무기 이미지 영역
        GameObject imageArea = CreateUIObject(
            "WeaponImageArea", root,
            new Vector2(WeaponImageWidth, WeaponImageHeight),
            new Vector2(0, 1),
            new Vector2(125, -32)
        );

        Image imageBackground = imageArea.AddComponent<Image>();
        imageBackground.color = new Color32(35, 45, 54, 255);
        imageBackground.raycastTarget = false;

        weaponImage = CreateImage(
            "WeaponSprite", imageArea.transform,
            null, Vector2.zero, new Vector2(188, 68)
        );

        RectTransform weaponRect = weaponImage.rectTransform;
        weaponRect.anchorMin = new Vector2(0.5f, 0.5f);
        weaponRect.anchorMax = new Vector2(0.5f, 0.5f);
        weaponRect.pivot = new Vector2(0.5f, 0.5f);
        weaponRect.anchoredPosition = Vector2.zero;

        weaponImage.preserveAspect = true;
        weaponImage.enabled = false;

        // 탄약 수치
        ammoInfoText = CreateText(
            "AmmoInfo", root, "MAG  0 / 0       RES  0", 14, White,
            new Vector2(140, -155), new Vector2(235, 30),
            TextAlignmentOptions.Center
        );

        // 무기 슬롯 1 / 2 / 3
        for (int i = 0; i < slotTexts.Length; i++)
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

            RectTransform slotRect = slotTexts[i].rectTransform;

            slotRect.anchorMin = new Vector2(258f / PanelWidth, 0f);
            slotRect.anchorMax = new Vector2(258f / PanelWidth, 0f);
            slotRect.pivot = new Vector2(0.5f, 0.5f);
            slotRect.anchoredPosition = new Vector2((i - 1) * 58, 25);
        }
    }

    // --------------------------------------------------
    // UI 생성 보조 함수
    // --------------------------------------------------

    private Image CreateUtilityImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size)
    {
        Image image = CreateImage(
            objectName, parent, sprite, position, size
        );

        image.color = sprite != null ? White : InactiveColor;

        return image;
    }

    private Image CreateImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size)
    {
        GameObject obj = CreateUIObject(
            objectName, parent, size,
            new Vector2(0, 1), position
        );

        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = White;
        image.raycastTarget = false;

        return image;
    }

    private GameObject CreateUIObject(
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

        RectTransform rect = obj.GetComponent<RectTransform>();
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
        GameObject obj = CreateUIObject(
            objectName, parent, size,
            new Vector2(0, 1), position
        );

        TMP_Text text = obj.AddComponent<TextMeshProUGUI>();

        text.font = hudFont != null
            ? hudFont
            : TMP_Settings.defaultFontAsset;

        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.enableAutoSizing = false;

        return text;
    }
}
