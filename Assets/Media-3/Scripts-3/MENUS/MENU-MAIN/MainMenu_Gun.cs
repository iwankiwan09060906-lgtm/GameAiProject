using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>무기고 화면의 무기, 탄약, 보조 장비, 조작 설명만 담당한다.</summary>
public class MainMenu_Gun : MenuUIBase
{
    // -----------------------------------------------------
    // 무기고 - 주 무장
    // -----------------------------------------------------

    [Header("무기고 - 무기 이름")]
    [SerializeField]
    private string[] weaponNames =
    {
        "P9",
        "P9SD",
        "AR-30"
    };

    [Header("무기고 - 무기 이미지")]
    [Tooltip("순서: P9 / P9SD / AR-30")]
    [SerializeField]
    private Sprite[] weaponImages = new Sprite[3];

    [Header("무기고 - 탄약 발사 방식 이미지")]
    [Tooltip("슬롯 1, 2에 사용할 단발 이미지")]
    [SerializeField] private Sprite ammoSingleImage;

    [Tooltip("슬롯 3에 사용할 연발 이미지")]
    [SerializeField] private Sprite ammoBurstImage;

    [Header("무기고 - 탄약 정보")]
    [Tooltip("각 무기의 현재 탄창 탄약")]
    [SerializeField]
    private int[] magazineCurrent = { 15, 15, 30 };

    [Tooltip("각 무기의 최대 탄창 탄약")]
    [SerializeField]
    private int[] magazineMaximum = { 15, 15, 30 };

    [Tooltip("각 무기의 예비 탄약")]
    [SerializeField]
    private int[] reserveAmmo = { 45, 45, 90 };

    // -----------------------------------------------------
    // 무기고 - 보조 장비
    // -----------------------------------------------------

    [Header("무기고 - 보조 장비 이미지")]
    [SerializeField] private Sprite smokeImage;
    [SerializeField] private Sprite nvgImage;

    [Header("무기고 - 보조 장비 정보")]
    [SerializeField] private int smokeCount = 2;

    [Tooltip("야투경 최대 사용 시간")]
    [SerializeField] private int nvgBatterySeconds = 60;

    // -----------------------------------------------------
    // 무기고 - 기본 조작
    // -----------------------------------------------------

    [Header("기본 조작")]
    [SerializeField]
    private string[] controlActions =
    {
        "이동",
        "조준",
        "사격",
        "재장전",
        "상호작용",
        "일시 정지"
    };

    [SerializeField]
    private string[] controlKeys =
    {
        "W / A / S / D",
        "마우스 커서",
        "마우스 좌클릭",
        "R",
        "Space",
        "ESC"
    };

    // -----------------------------------------------------
    // 무기고 - 추가 조작
    // -----------------------------------------------------

    [Header("추가 조작")]
    [SerializeField]
    private string[] extraControlActions =
    {
        "달리기",
        "앉기",
        "무기 변경",
        "연막탄",
        "야간 투시경",
        "근접 제압"
    };

    [SerializeField]
    private string[] extraControlKeys =
    {
        "Left Shift",
        "Left Ctrl",
        "1 / 2 / 3",
        "G",
        "N",
        "F"
    };

    // -----------------------------------------------------
    // 무기고 - 추가 설명
    // -----------------------------------------------------

    [Header("무기고 - 시스템 설명")]
    [SerializeField]
    private string[] equipmentDescriptions =
    {
        "연막탄 : 연막을 생성하여 적의 시야를 차단합니다.",
        "야투경 : 어두운 환경에서 시야 확보에 사용합니다.",
        "의심도 : 적이 플레이어를 인지하거나 의심하는 정도를 나타냅니다."
    };


    private GameObject sectionObject;
    private bool initialized;

    public void Initialize(Transform canvasRoot, TMP_FontAsset font, TMP_FontAsset fallback, AudioSource source, AudioClip hover, float volume)
    {
        hudFont = font; koreanFallbackFont = fallback; audioSource = source; hoverSound = hover; soundVolume = volume;
        if (initialized) return;
        initialized = true;
        CreateArmorySection(canvasRoot);
    }

    public void Show() { if (sectionObject != null) sectionObject.SetActive(true); }
    public void Hide() { if (sectionObject != null) sectionObject.SetActive(false); }

    private void CreateArmorySection(Transform root)
    {
        sectionObject = new GameObject(
            "ArmorySection",
            typeof(RectTransform)
        );

        sectionObject.transform.SetParent(root, false);

        RectTransform section =
            sectionObject.GetComponent<RectTransform>();

        Stretch(section);
        sectionObject.SetActive(false);

        CreateText(
            "ArmoryTitle",
            "무기고",
            section,
            32,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.34f, 0.725f),
            new Vector2(0.70f, 0.785f)
        );

        CreateWeaponArea(section);
        CreateUtilitySection(section);

        CreatePanel(
            "ArmoryDivider",
            section,
            outlineColor,
            new Vector2(0.625f, 0.08f),
            new Vector2(0.6265f, 0.70f)
        );

        CreateControlArea(section);
    }

    private void CreateWeaponArea(RectTransform parent)
    {
        RectTransform weaponArea = CreatePanel(
            "WeaponArea",
            parent,
            new Color(0, 0, 0, 0),
            new Vector2(0.33f, 0.29f),
            new Vector2(0.61f, 0.70f)
        );

        CreateText(
            "PrimaryWeaponTitle",
            "주 무장",
            weaponArea,
            19,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0f, 0.90f),
            new Vector2(1f, 1f)
        );

        for (int i = 0; i < 3; i++)
        {
            float top = 0.86f - i * 0.285f;
            float bottom = top - 0.265f;

            CreateWeaponRow(
                weaponArea,
                i,
                new Vector2(0f, bottom),
                new Vector2(1f, top)
            );
        }
    }

    private void CreateWeaponRow(
            RectTransform parent,
            int index,
            Vector2 anchorMin,
            Vector2 anchorMax)
    {
        GameObject rowObject = new GameObject(
            "WeaponRow_" + (index + 1),
            typeof(RectTransform),
            typeof(Image)
        );

        rowObject.transform.SetParent(parent, false);

        RectTransform rowRect =
            rowObject.GetComponent<RectTransform>();

        SetRect(rowRect, anchorMin, anchorMax);

        Image rowBackground = rowObject.GetComponent<Image>();
        rowBackground.color = innerPanelColor;
        rowBackground.raycastTarget = false;

        CreateText(
            "WeaponName",
            GetArrayString(weaponNames, index, "무기 " + (index + 1)),
            rowObject.transform,
            17,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.025f, 0.68f),
            new Vector2(0.34f, 0.97f)
        );

        CreateAmmoIndicators(rowObject.transform, index);

        Sprite weaponSprite = GetArraySprite(weaponImages, index);

        CreateSpriteImage(
            "WeaponImage",
            rowObject.transform,
            weaponSprite,
            new Vector2(0.31f, 0.05f),
            new Vector2(0.66f, 0.96f)
        );

        int current = GetArrayInt(magazineCurrent, index);
        int maximum = GetArrayInt(magazineMaximum, index);
        int reserve = GetArrayInt(reserveAmmo, index);

        CreateText(
            "AmmoLabel",
            "현재 / 최대",
            rowObject.transform,
            12,
            subTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.68f, 0.67f),
            new Vector2(0.98f, 0.94f)
        );

        CreateText(
            "AmmoCurrent",
            current + " / " + maximum,
            rowObject.transform,
            19,
            normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.68f, 0.35f),
            new Vector2(0.98f, 0.68f)
        );

        CreateText(
            "AmmoReserve",
            "예비  " + reserve,
            rowObject.transform,
            15,
            subTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.68f, 0.04f),
            new Vector2(0.98f, 0.35f)
        );
    }

    private void CreateAmmoIndicators(
            Transform parent,
            int weaponIndex)
    {
        RectTransform indicatorArea = CreatePanel(
            "AmmoIndicatorArea",
            parent,
            new Color(0, 0, 0, 0),
            new Vector2(0.08f, 0.04f),
            new Vector2(0.34f, 0.94f)
        );

        bool isBurst = weaponIndex == 2;
        Sprite sprite = isBurst ? ammoBurstImage : ammoSingleImage;


        if (isBurst)
        {

            // 2번 - 1번과 기존 2번 사이
            Image ammoImage2 = CreateSpriteImage(
                "AmmoIndicator_1",
                indicatorArea,
                sprite,
                new Vector2(0.03f, 0.495f),
                new Vector2(1.03f, 0.765f)
            );

            // 3번 - 기존 중앙 위치
            Image ammoImage3 = CreateSpriteImage(
                "AmmoIndicator_2",
                indicatorArea,
                sprite,
                new Vector2(0.03f, 0.365f),
                new Vector2(1.03f, 0.635f)
            );

            // 4번 - 기존 2번과 3번 사이
            Image ammoImage4 = CreateSpriteImage(
                "AmmoIndicator_3",
                indicatorArea,
                sprite,
                new Vector2(0.03f, 0.235f),
                new Vector2(1.03f, 0.505f)
            );

            // 5개 총알 모두 동일한 방향과 크기 적용 

            if (ammoImage2 != null)
            {
                ammoImage2.preserveAspect = true;
                ammoImage2.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
                ammoImage2.rectTransform.localScale = new Vector3(3f, 3f, 1f);
            }

            if (ammoImage3 != null)
            {
                ammoImage3.preserveAspect = true;
                ammoImage3.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
                ammoImage3.rectTransform.localScale = new Vector3(3f, 3f, 1f);
            }

            if (ammoImage4 != null)
            {
                ammoImage4.preserveAspect = true;
                ammoImage4.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
                ammoImage4.rectTransform.localScale = new Vector3(3f, 3f, 1f);
            }
        }

        else
        {
            Image ammoImage = CreateSpriteImage(
                "AmmoIndicator_0",
                indicatorArea,
                sprite,
                new Vector2(0.02f, 0.08f),
                new Vector2(0.98f, 0.92f)
            );

            if (ammoImage != null)
            {
                ammoImage.preserveAspect = true;
                ammoImage.rectTransform.localEulerAngles =
                    new Vector3(0f, 0f, -90f);

                ammoImage.rectTransform.localScale =
                    new Vector3(1.15f, 1.15f, 1f);
            }
        }
    }

    private void CreateUtilityArea(RectTransform parent)
    {
        // 이 함수는 CreateWeaponArea 아래에서 호출하지 않고
        // CreateArmorySection에서 별도 영역으로 생성한다.
    }

    private void CreateUtilitySection(RectTransform parent)
    {
        RectTransform utilityArea = CreatePanel(
            "UtilityArea",
            parent,
            new Color(0, 0, 0, 0),
            new Vector2(0.33f, 0.09f),
            new Vector2(0.61f, 0.285f)
        );

        CreateText(
            "UtilityTitle",
            "보조 장비",
            utilityArea,
            19,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0f, 0.83f),
            new Vector2(1f, 1f)
        );

        CreateUtilityCard(
            utilityArea,
            "Smoke",
            "연막탄",
            smokeImage,
            "x" + smokeCount,
            new Vector2(0f, 0.03f),
            new Vector2(0.48f, 0.78f)
        );

        CreateUtilityCard(
            utilityArea,
            "NVG",
            "야투경",
            nvgImage,
            nvgBatterySeconds + "s",
            new Vector2(0.52f, 0.03f),
            new Vector2(1f, 0.78f)
        );
    }

    private void CreateUtilityCard(
        RectTransform parent,
        string objectName,
        string title,
        Sprite sprite,
        string value,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject card = new GameObject(
            objectName + "Card",
            typeof(RectTransform),
            typeof(Image)
        );

        card.transform.SetParent(parent, false);

        RectTransform rect =
            card.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        Image background =
            card.GetComponent<Image>();

        background.color = innerPanelColor;
        background.raycastTarget = false;

        // 왼쪽 절반 중앙에 장비 이미지 배치
        CreateSpriteImage(
            objectName + "Icon",
            card.transform,
            sprite,
            new Vector2(0.10f, 0.15f),
            new Vector2(0.50f, 0.85f)
        );

        // 오른쪽 절반 중앙 위쪽에 장비 이름
        CreateText(
            objectName + "Name",
            title,
            card.transform,
            16,
            normalTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.50f, 0.52f),
            new Vector2(0.98f, 0.85f)
        );

        // 오른쪽 절반 중앙 아래쪽에 개수 및 사용 시간
        CreateText(
            objectName + "Value",
            value,
            card.transform,
            23,
            outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.50f, 0.15f),
            new Vector2(0.98f, 0.48f)
        );
    }

    private void CreateControlArea(RectTransform parent)
    {
        RectTransform area = CreatePanel(
            "ControlArea",
            parent,
            new Color(0, 0, 0, 0),
            new Vector2(0.66f, 0.11f),
            new Vector2(0.93f, 0.75f)
        );

        CreateControlList(
            area,
            "BasicControls",
            "기본 조작",
            controlActions,
            controlKeys,
            new Vector2(0f, 0.67f),
            new Vector2(1f, 1f)
        );

        CreateControlList(
            area,
            "ExtraControls",
            "추가 조작",
            extraControlActions,
            extraControlKeys,
            new Vector2(0f, 0.34f),
            new Vector2(1f, 0.65f)
        );

        CreateDescriptionArea(
            area,
            new Vector2(0f, 0f),
            new Vector2(1f, 0.33f)
        );
    }

    private void CreateControlList(
            RectTransform parent,
            string objectName,
            string title,
            string[] actions,
            string[] keys,
            Vector2 anchorMin,
            Vector2 anchorMax)
    {
        RectTransform listArea = CreatePanel(
            objectName,
            parent,
            new Color(0, 0, 0, 0),
            anchorMin,
            anchorMax
        );

        CreateText(
            objectName + "Title",
            title,
            listArea,
            18,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0f, 0.84f),
            new Vector2(1f, 1f)
        );

        if (actions == null)
            return;

        int count = actions.Length;

        for (int i = 0; i < count; i++)
        {
            float rowHeight = 0.80f / Mathf.Max(count, 1);
            float top = 0.80f - i * rowHeight;
            float bottom = top - rowHeight;

            string action = actions[i];

            string key =
                keys != null && i < keys.Length
                    ? keys[i]
                    : "-";

            CreateText(
                objectName + "_Action_" + i,
                action,
                listArea,
                13,
                normalTextColor,
                TextAlignmentOptions.Left,
                new Vector2(0.02f, bottom),
                new Vector2(0.53f, top)
            );

            CreateText(
                objectName + "_Key_" + i,
                key,
                listArea,
                13,
                outlineColor,
                TextAlignmentOptions.Right,
                new Vector2(0.53f, bottom),
                new Vector2(0.98f, top)
            );
        }
    }

    private void CreateDescriptionArea(
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax)
    {
        RectTransform descriptionArea = CreatePanel(
            "EquipmentDescription",
            parent,
            innerPanelColor,
            anchorMin,
            anchorMax
        );

        CreateText(
            "DescriptionTitle",
            "장비 및 시스템 안내",
            descriptionArea,
            16,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.04f, 0.78f),
            new Vector2(0.96f, 0.98f)
        );

        if (equipmentDescriptions == null)
            return;

        int count = equipmentDescriptions.Length;

        for (int i = 0; i < count; i++)
        {
            float rowHeight = 0.70f / Mathf.Max(count, 1);
            float top = 0.72f - i * rowHeight;
            float bottom = top - rowHeight;

            CreateText(
                "Description_" + i,
                equipmentDescriptions[i],
                descriptionArea,
                12,
                normalTextColor,
                TextAlignmentOptions.Left,
                new Vector2(0.04f, bottom),
                new Vector2(0.96f, top)
            );
        }
    }

}
