
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAi;

[DisallowMultipleComponent]
public sealed class WeaponHUDPreview : MonoBehaviour
{
    [Header("MVP")]
    [SerializeField] private GameManager gameManager;

    [Header("Font")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("Weapon Sprites")]
    [SerializeField] private Sprite pistolImage;
    [SerializeField] private Sprite shotgunImage;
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

    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 225);

    private static Color AccentColor => UiTheme.Accent;

    private static readonly Color InactiveColor =
        new Color32(65, 77, 88, 255);

    private static readonly Color White = Color.white;

    // 현재 MVP 설정: NVG 최대 배터리 60초
    private const float NvgMaxBatterySeconds = 60f;

    // 연발 표시용 이미지 3개
    private readonly Image[] ammoIndicators = new Image[3];

    // 무기 슬롯 숫자
    private readonly TMP_Text[] slotTexts = new TMP_Text[3];

    private Image weaponImage;
    private Image smokeIcon;
    private Image nvgIcon;

    private TMP_Text weaponNameText;
    private TMP_Text ammoInfoText;
    private TMP_Text smokeCountText;
    private TMP_Text nvgBatteryText;

    private WeaponInventory inventory;

    private string currentWeaponId;
    private int currentWeaponSlot = -1;

    // 매 프레임 문자열을 새로 만들지 않도록 마지막으로 쓴 값(바뀔 때만 글자를 다시 만든다)
    private int shownMag = -1, shownReserve = -1, shownMagSize = -1, shownSmoke = -1, shownBattery = -1;
    private string shownName;

    private bool connected;
    private bool hudCreated;
    private bool isReloading;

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

        // 무기 전환 및 탄약 정보 갱신
        RefreshWeapon();

        // 연막탄과 NVG 정보 갱신
        RefreshUtility();

        // 재장전 중일 때만 탄약 표시 이미지 애니메이션
        UpdateReloadAnimation();
    }

    // --------------------------------------------------
    // MVP 연결
    // --------------------------------------------------

    private void TryConnectToMVP()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        if (gameManager == null)
            return;

        if (gameManager.Weapons == null)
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

        // 무기 이름
        if (shownName != def.display_name)
        {
            shownName = def.display_name;
            weaponNameText.text = def.display_name;
        }

        // 실제 탄창 / 최대 탄창 / 예비 탄약
        if (shownMag != slot.Mag || shownReserve != slot.Reserve || shownMagSize != def.mag_size)
        {
            shownMag = slot.Mag;
            shownReserve = slot.Reserve;
            shownMagSize = def.mag_size;
            ammoInfoText.text =
                "MAG  " + slot.Mag + " / " + def.mag_size +
                "       RES  " + slot.Reserve;
        }

        // 현재 무기 슬롯
        int selectedSlot = inventory.CurrentIndex + 1;

        UpdateWeaponImage(def.id);
        UpdateAmmoIndicator(selectedSlot);
        UpdateSlots(selectedSlot);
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

            case "rifle":
                sprite = rifleImage;
                break;
            case "shotgun":
                // 아이콘이 비어 있으면 게임 픽셀 그림으로 대신한다
                sprite = shotgunImage != null ? shotgunImage : gameManager.GetSprite("weapon_shotgun");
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
    // 탄약 표시 이미지
    // --------------------------------------------------

    private void UpdateAmmoIndicator(int selectedSlot)
    {
        if (currentWeaponSlot == selectedSlot)
            return;

        currentWeaponSlot = selectedSlot;

        // 모든 이미지 초기화
        for (int i = 0; i < ammoIndicators.Length; i++)
        {
            ammoIndicators[i].enabled = false;
            ammoIndicators[i].color = White;
            ammoIndicators[i].transform.localRotation =
                Quaternion.identity;
        }

        // 슬롯 1(권총): 단발 표시 이미지 하나
        if (selectedSlot == 1)
        {
            Image icon = ammoIndicators[0];

            icon.sprite = ammoSingleImage;
            icon.enabled = ammoSingleImage != null;

            // 오른쪽 방향으로 90도 회전
            icon.transform.localRotation =
                Quaternion.Euler(0f, 0f, -90f);

            icon.rectTransform.sizeDelta =
                new Vector2(36f, 20f);
        }
        // 슬롯 2(소총)·3(샷건): 연발·산탄 표시 이미지 세 개
        else
        {
            for (int i = 0; i < 3; i++)
            {
                Image icon = ammoIndicators[i];

                icon.sprite = selectedSlot == 3 ? gameManager.GetSprite("bullet_pellet") : ammoBurstImage;
                icon.enabled = icon.sprite != null;

                icon.transform.localRotation =
                    Quaternion.identity;

                icon.rectTransform.sizeDelta =
                    new Vector2(18f, 24f);
            }
        }
    }

    // --------------------------------------------------
    // 재장전 표시 애니메이션
    // --------------------------------------------------

    /// <summary>
    /// 외부에서 재장전 시작/종료 상태를 전달할 때 호출한다.
    /// true: 흐려졌다 밝아지는 애니메이션 시작
    /// false: 원래 밝기로 복구
    /// </summary>
    public void SetReloadingVisual(bool reloading)
    {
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
            Mathf.PingPong(
                Time.unscaledTime * reloadFadeSpeed,
                1f
            )
        );

        Color fadeColor = new Color(
            1f, 1f, 1f, alpha
        );

        for (int i = 0; i < ammoIndicators.Length; i++)
        {
            if (ammoIndicators[i] != null &&
                ammoIndicators[i].enabled)
            {
                ammoIndicators[i].color = fadeColor;
            }
        }
    }

    // --------------------------------------------------
    // 무기 슬롯
    // --------------------------------------------------

    private void UpdateSlots(int selected)
    {
        for (int i = 0; i < slotTexts.Length; i++)
        {
            bool active = selected == i + 1;

            // 선택 슬롯은 연두색
            // 나머지는 어두운 회색
            slotTexts[i].color =
                active ? AccentColor : InactiveColor;
        }
    }

    // --------------------------------------------------
    // 연막탄 / NVG
    // --------------------------------------------------

    private void RefreshUtility()
    {
        if (gameManager == null)
            return;

        // 연막탄 보유 개수
        if (gameManager.Smokes != null)
        {
            int smokeCount = gameManager.Smokes.Count;
            if (shownSmoke != smokeCount)
            {
                shownSmoke = smokeCount;
                smokeCountText.text = "x" + smokeCount;
            }
        }

        // NVG 배터리 비율을 남은 시간으로 변환
        float ratio = Mathf.Clamp01(
            gameManager.NightVisionRatio
        );

        float batterySeconds =
            ratio * NvgMaxBatterySeconds;

        int battery = Mathf.CeilToInt(batterySeconds);
        if (shownBattery != battery)
        {
            shownBattery = battery;
            nvgBatteryText.text = battery + "s";
        }

        nvgIcon.color =
            batterySeconds > 0f
                ? White
                : InactiveColor;
    }

    // --------------------------------------------------
    // HUD 생성
    // --------------------------------------------------

    private void CreateHUD()
    {
        GameObject canvasObject =
            new GameObject("WeaponHUDCanvas");

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas =
            canvasObject.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = UiTheme.HudReference;

        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = CreateUIObject(
            "WeaponPanel",
            canvasObject.transform,
            new Vector2(430, 245),
            new Vector2(1, 0),
            new Vector2(-30, 55)
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.pivot = new Vector2(1, 0);

        Image background =
            panel.AddComponent<Image>();

        background.color = PanelColor;

        Outline outline =
            panel.AddComponent<Outline>();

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

        // ----------------------------------------------
        // 탄약 표시 영역
        // ----------------------------------------------

        // 단발용 이미지 1개
        // 연발용 이미지 3개
        for (int i = 0; i < ammoIndicators.Length; i++)
        {
            Vector2 position = new Vector2(
                25,
                -55 - (i * 24)
            );

            ammoIndicators[i] = CreateImage(
                "AmmoIndicator_" + i,
                root,
                null,
                position,
                new Vector2(18, 24)
            );

            ammoIndicators[i].enabled = false;
        }

        // ----------------------------------------------
        // 연막탄
        // ----------------------------------------------

        smokeIcon = CreateUtilityImage(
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

        // ----------------------------------------------
        // 야간 투시경
        // ----------------------------------------------

        nvgIcon = CreateUtilityImage(
            "NVGIcon",
            root,
            nvgImage,
            new Vector2(25, -187),
            new Vector2(35, 35)
        );

        nvgBatteryText = CreateText(
            "NVGBattery",
            root,
            "60s",
            16,
            White,
            new Vector2(66, -189),
            new Vector2(55, 30),
            TextAlignmentOptions.Left
        );

        // ----------------------------------------------
        // 무기 이미지
        // ----------------------------------------------

        GameObject imageArea = CreateUIObject(
            "WeaponImageArea",
            root,
            new Vector2(275, 105),
            new Vector2(0, 1),
            new Vector2(140, -42)
        );

        Image imageBackground =
            imageArea.AddComponent<Image>();

        imageBackground.color =
            new Color32(35, 45, 54, 255);

        imageBackground.raycastTarget = false;

        weaponImage = CreateImage(
            "WeaponSprite",
            imageArea.transform,
            null,
            Vector2.zero,
            new Vector2(275, 105)
        );

        weaponImage.preserveAspect = true;
        weaponImage.enabled = false;

        // ----------------------------------------------
        // 탄약 수치
        // ----------------------------------------------

        ammoInfoText = CreateText(
            "AmmoInfo",
            root,
            "MAG  0 / 0       RES  0",
            14,
            White,
            new Vector2(140, -155),
            new Vector2(275, 30),
            TextAlignmentOptions.Center
        );

        // ----------------------------------------------
        // 무기 슬롯 1 / 2 / 3
        // ----------------------------------------------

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

            RectTransform slotRect =
                slotTexts[i].rectTransform;

            slotRect.anchorMin =
                new Vector2(0.5f, 0f);

            slotRect.anchorMax =
                new Vector2(0.5f, 0f);

            slotRect.pivot =
                new Vector2(0.5f, 0.5f);

            slotRect.anchoredPosition =
                new Vector2((i - (slotTexts.Length - 1) / 2f) * 54, 25);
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
            objectName,
            parent,
            sprite,
            position,
            size
        );

        image.color =
            sprite != null ? White : InactiveColor;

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
        GameObject obj = CreateUIObject(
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
        text.enableAutoSizing = false;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }
}
