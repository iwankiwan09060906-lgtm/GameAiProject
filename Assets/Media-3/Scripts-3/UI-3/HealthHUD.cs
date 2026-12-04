using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAi;

[DisallowMultipleComponent]
public sealed class HealthHUD : MonoBehaviour
{

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("게임 데이터 연결")]
    [SerializeField] private GameManager gameManager;

    [Header("체력 설정")]
    [SerializeField] private float maxHealth = 70f;
    [SerializeField] private float maxArmor = 20f;

    [Header("자세 이미지")]
    [SerializeField] private Sprite stanceIdleImage;
    [SerializeField] private Sprite stanceWalkImage;
    [SerializeField] private Sprite stanceRunImage;
    [SerializeField] private Sprite stanceCrouchImage;

    // HUD 색상
    private static readonly Color panelColor =
        new Color32(23, 29, 36, 225);

    private static readonly Color accentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color inactiveColor =
        new Color32(65, 77, 88, 255);

    private static readonly Color healthColor =
        new Color32(198, 76, 82, 255);

    private static readonly Color armorColor =
        new Color32(74, 144, 217, 255);

    // GameManager 재탐색 주기
    private const float GameManagerSearchInterval = 1f;

    // 플레이어 상태
    private float health;
    private float armor;

    private bool hasInitialSync;
    private float nextGameManagerSearch;

    // UI 참조
    private TMP_Text healthText;
    private TMP_Text armorText;

    private RectTransform healthFill;
    private RectTransform armorFill;

    private RectTransform hudRoot;
    private Image stanceImage;

    private void OnEnable()
    {
        EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void Start()
    {
        CreateHUD();
        CreateStanceHUD();

        FindGameManager();

        nextGameManagerSearch =
            Time.unscaledTime + GameManagerSearchInterval;

        // 최초 UI 표시
        RefreshHealth();
        RefreshArmor();
    }

    private void Update()
    {
        // GameManager를 찾지 못했다면 1초 간격으로 재탐색
        if (gameManager == null)
        {
            if (Time.unscaledTime >= nextGameManagerSearch)
            {
                FindGameManager();

                nextGameManagerSearch =
                    Time.unscaledTime + GameManagerSearchInterval;
            }

            return;
        }

        // 게임 초기화 전에는 플레이어 데이터를 읽지 않는다
        if (!gameManager.IsReady || gameManager.Player == null)
            return;

        // 최초 한 번만 플레이어 체력 데이터 동기화
        if (!hasInitialSync)
        {
            Health playerHealth = gameManager.Player.Health;

            if (playerHealth != null &&
                gameManager.Player.Target != null)
            {
                SetStatus(
                    playerHealth.Hp,
                    playerHealth.Armor
                );

                hasInitialSync = true;
            }
        }

        // 플레이어 자세 이미지 갱신
        RefreshStanceHUD();
    }

    // GameManager 탐색
    private void FindGameManager()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
    }

    // 체력 변경 이벤트 처리
    private void OnHealthChanged(HealthChangedEvent evt)
    {
        if (gameManager == null || !gameManager.IsReady)
            return;

        if (gameManager.Player == null ||
            gameManager.Player.Target == null)
            return;

        // 현재 플레이어의 체력 이벤트만 처리
        if (evt.entityId != gameManager.Player.Target.Id)
            return;

        SetStatus(evt.hp, evt.armor);

        hasInitialSync = true;
    }

    // HP와 Armor 변경 여부 확인
    private void SetStatus(float currentHealth, float currentArmor)
    {
        float newHealth =
            Mathf.Clamp(currentHealth, 0f, maxHealth);

        float newArmor =
            Mathf.Clamp(currentArmor, 0f, maxArmor);

        // 체력이 변경된 경우에만 HP UI 갱신
        if (!Mathf.Approximately(health, newHealth))
        {
            health = newHealth;
            RefreshHealth();
        }

        // 방어도가 변경된 경우에만 Armor UI 갱신
        if (!Mathf.Approximately(armor, newArmor))
        {
            armor = newArmor;
            RefreshArmor();
        }
    }

    // 외부에서 HP 갱신
    public void SetHealth(float current, float maximum)
    {
        float newMaximum = Mathf.Max(0f, maximum);
        float newHealth = Mathf.Clamp(current, 0f, newMaximum);

        bool changed =
            !Mathf.Approximately(maxHealth, newMaximum) ||
            !Mathf.Approximately(health, newHealth);

        if (!changed)
            return;

        maxHealth = newMaximum;
        health = newHealth;

        RefreshHealth();
    }

    // 외부에서 Armor 갱신
    public void SetArmor(float current, float maximum)
    {
        float newMaximum = Mathf.Max(0f, maximum);
        float newArmor = Mathf.Clamp(current, 0f, newMaximum);

        bool changed =
            !Mathf.Approximately(maxArmor, newMaximum) ||
            !Mathf.Approximately(armor, newArmor);

        if (!changed)
            return;

        maxArmor = newMaximum;
        armor = newArmor;

        RefreshArmor();
    }

    // HP UI 갱신
    private void RefreshHealth()
    {
        if (healthText == null)
            return;

        healthText.text =
            $"{Mathf.CeilToInt(health)} / {Mathf.CeilToInt(maxHealth)}";

        SetBar(healthFill, health, maxHealth);
    }

    // Armor UI 갱신
    private void RefreshArmor()
    {
        if (armorText == null)
            return;

        armorText.text =
            $"{Mathf.CeilToInt(armor)} / {Mathf.CeilToInt(maxArmor)}";

        SetBar(armorFill, armor, maxArmor);
    }

    // 게이지 길이 갱신
    private void SetBar(
        RectTransform fill,
        float current,
        float maximum)
    {
        if (fill == null)
            return;

        float ratio = maximum > 0f
            ? Mathf.Clamp01(current / maximum)
            : 0f;

        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(ratio, 1f);

        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }

    // HUD 전체 UI 생성
    private void CreateHUD()
    {
        // Canvas 생성
        GameObject canvasObject = new GameObject(
            "HealthHUDCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Canvas 전체 화면 설정
        RectTransform canvasRect =
            canvasObject.GetComponent<RectTransform>();

        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        // HealthHUD 전체 그룹 생성
        GameObject rootObject = new GameObject(
            "HealthHUDRoot",
            typeof(RectTransform)
        );

        rootObject.transform.SetParent(canvasObject.transform, false);

        hudRoot = rootObject.GetComponent<RectTransform>();

        hudRoot.anchorMin = new Vector2(0.5f, 0.5f);
        hudRoot.anchorMax = new Vector2(0.5f, 0.5f);
        hudRoot.pivot = new Vector2(0.5f, 0.5f);

        hudRoot.sizeDelta = new Vector2(445f, 125f);

        // 화면 좌측 아래 배치
        hudRoot.anchoredPosition =
            new Vector2(-707.5f, -422.5f);

        // HP / Armor 패널
        GameObject panel = CreateObject(
            "HealthPanel",
            hudRoot,
            new Vector2(320, 125),
            Vector2.zero,
            Vector2.zero
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.pivot = Vector2.zero;

        // 패널 배경
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = panelColor;

        // 패널 외곽선
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = accentColor;
        outline.effectDistance = new Vector2(1, -1);

        // HP 제목
        CreateText(
            "HP Label",
            panel.transform,
            "HP",
            18,
            accentColor,
            new Vector2(20, -18),
            new Vector2(55, 25)
        );

        // HP 수치
        healthText = CreateText(
            "HP Value",
            panel.transform,
            "70 / 70",
            18,
            Color.white,
            new Vector2(215, -18),
            new Vector2(85, 25),
            TextAlignmentOptions.Right
        );

        // HP 게이지
        healthFill = CreateBar(
            "HP Bar",
            panel.transform,
            new Vector2(280, 12),
            new Vector2(20, -48),
            healthColor
        );

        // Armor 제목
        CreateText(
            "Armor Label",
            panel.transform,
            "ARMOR",
            18,
            accentColor,
            new Vector2(20, -70),
            new Vector2(85, 25)
        );

        // Armor 수치
        armorText = CreateText(
            "Armor Value",
            panel.transform,
            "20 / 20",
            18,
            Color.white,
            new Vector2(215, -70),
            new Vector2(85, 25),
            TextAlignmentOptions.Right
        );

        // Armor 게이지
        armorFill = CreateBar(
            "Armor Bar",
            panel.transform,
            new Vector2(280, 12),
            new Vector2(20, -100),
            armorColor
        );
    }

    // 게이지 배경과 Fill 생성
    private RectTransform CreateBar(
        string objectName,
        Transform parent,
        Vector2 size,
        Vector2 position,
        Color fillColor)
    {
        // 게이지 배경
        GameObject background = CreateObject(
            objectName + " Background",
            parent,
            size,
            new Vector2(0, 1),
            position
        );

        Image backgroundImage =
            background.AddComponent<Image>();

        backgroundImage.color = inactiveColor;

        // 게이지 Fill
        GameObject fillObject = CreateObject(
            objectName + " Fill",
            background.transform,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero
        );

        RectTransform fillRect =
            fillObject.GetComponent<RectTransform>();

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;

        fillRect.sizeDelta = Vector2.zero;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.color = fillColor;

        return fillRect;
    }

    // TextMeshPro 텍스트 생성
    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string value,
        int fontSize,
        Color color,
        Vector2 position,
        Vector2 size,
        TextAlignmentOptions alignment =
            TextAlignmentOptions.Left)
    {
        GameObject textObject = CreateObject(
            objectName,
            parent,
            size,
            new Vector2(0, 1),
            position
        );

        TMP_Text tmpText =
            textObject.AddComponent<TextMeshProUGUI>();

        // TextMeshPro 기본 폰트 사용
        tmpText.font = hudFont != null
    ? hudFont
    : TMP_Settings.defaultFontAsset;

        tmpText.text = value;
        tmpText.fontSize = fontSize;
        tmpText.color = color;
        tmpText.alignment = alignment;
        tmpText.raycastTarget = false;
        tmpText.enableAutoSizing = false;

        return tmpText;
    }

    // 기본 UI 오브젝트 생성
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

    // 캐릭터 자세 표시 UI 생성
    private void CreateStanceHUD()
    {
        if (stanceImage != null || hudRoot == null)
            return;

        GameObject stanceObject = new GameObject(
            "StanceImage",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        stanceObject.transform.SetParent(hudRoot, false);

        stanceImage = stanceObject.GetComponent<Image>();

        RectTransform rect = stanceImage.rectTransform;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;

        // HP / Armor 패널 오른쪽
        rect.anchoredPosition = new Vector2(365f, 0f);
        rect.sizeDelta = new Vector2(80f, 110f);

        stanceImage.preserveAspect = true;
        stanceImage.raycastTarget = false;
        stanceImage.sprite = stanceIdleImage;
    }

    // 현재 플레이어 자세에 맞는 이미지 갱신
    private void RefreshStanceHUD()
    {
        if (stanceImage == null ||
            gameManager == null ||
            gameManager.Player == null)
            return;

        MoveMode mode = gameManager.Player.Mode;
        bool moving = gameManager.Player.IsMoving;

        Sprite currentStance;

        if (!moving)
        {
            currentStance = mode == MoveMode.Crouch
                ? stanceCrouchImage
                : stanceIdleImage;
        }
        else if (mode == MoveMode.Run)
        {
            currentStance = stanceRunImage;
        }
        else if (mode == MoveMode.Crouch)
        {
            currentStance = stanceCrouchImage;
        }
        else
        {
            currentStance = stanceWalkImage;
        }

        // 이미지가 실제로 변경된 경우에만 갱신
        if (currentStance != null &&
            stanceImage.sprite != currentStance)
        {
            stanceImage.sprite = currentStance;
        }
    }
}
