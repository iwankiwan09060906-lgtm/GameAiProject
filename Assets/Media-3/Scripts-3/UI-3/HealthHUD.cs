
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameAi;

public class HealthHUD : MonoBehaviour
{
    // =========================================================
    // 1. 게임 데이터 연결 및 최대 수치 설정
    // =========================================================

    [Header("Game Connection")]

    // Inspector에서 GameManager를 직접 연결할 수 있다.
    // 연결하지 않으면 씬에서 자동으로 찾는다.
    [SerializeField] private GameManager gameManager;

    [Header("Health Settings")]

    // 최대 HP와 Armor는 현재 Health.cs에서 제공하지 않으므로
    // 플레이어 기본 설정값인 70과 20을 사용한다.
    [SerializeField] private float maxHealth = 70f;
    [SerializeField] private float maxArmor = 20f;

    // 실제 게임에서 전달받은 현재 HP와 Armor
    private float health;
    private float armor;

    // 플레이어의 초기 데이터 연결이 완료되었는지 확인한다.
    private bool hasInitialSync;


    // =========================================================
    // 2. 공통 폰트 설정
    // =========================================================

    // Inspector에서 지정한 TMP 폰트를 모든 HUD 글씨에 적용한다.
    [SerializeField] private TMP_FontAsset hudFont;


    // =========================================================
    // 3. HUD 디자인 색상 설정
    // =========================================================

    // 패널 내부 배경색
    private readonly Color panelColor =
        new Color32(23, 29, 36, 225);

    // 패널 테두리와 제목 글씨 색상
    private readonly Color outlineColor =
        new Color32(164, 214, 164, 255);

    private readonly Color accentColor =
        new Color32(164, 214, 164, 255);

    // 게이지가 비어 있는 부분의 색상
    private readonly Color inactiveColor =
        new Color32(65, 77, 88, 255);

    // HP 게이지 색상
    private readonly Color healthColor =
        new Color32(198, 76, 82, 255);

    // Armor 게이지 색상
    private readonly Color armorColor =
        new Color32(74, 144, 217, 255);


    // =========================================================
    // 4. UI 오브젝트 참조
    // =========================================================

    private TMP_Text healthText;
    private TMP_Text armorText;

    private RectTransform healthFill;
    private RectTransform armorFill;


    // =========================================================
    // 5. 초기화 및 이벤트 연결
    // =========================================================

    private void OnEnable()
    {
        // 플레이어의 HP 또는 Armor가 변경되면 알림을 받는다.
        EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void OnDisable()
    {
        // HUD가 비활성화되면 이벤트 구독을 해제한다.
        EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);
    }

    private void Start()
    {
        // HUD 화면을 생성한다.
        CreateHUD();

        // 캐릭터 자세 표시 HUD를 생성한다.
        CreateStanceHUD();

        // GameManager를 Inspector에서 찾지 못했다면 씬에서 검색한다.
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        // 현재 저장된 값을 우선 화면에 표시한다.
        Refresh();
    }

    private void Update()
    {
        // 최초 데이터 연결이 끝났다면 더 이상 확인하지 않는다.
        if (hasInitialSync)
            return;

        // GameManager를 아직 찾지 못했다면 다시 검색한다.
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();

            if (gameManager == null)
                return;
        }

        // GameManager의 월드 생성이 끝날 때까지 기다린다.
        if (!gameManager.IsReady || gameManager.Player == null)
            return;

        // 플레이어의 Health 컴포넌트를 가져온다.
        Health playerHealth = gameManager.Player.Health;

        if (playerHealth == null || gameManager.Player.Target == null)
            return;

        // 실제 게임의 현재 HP와 Armor를 HUD에 반영한다.
        SetStatus(playerHealth.Hp, playerHealth.Armor);

        // 최초 데이터 연결 완료
        hasInitialSync = true;
    }


    // =========================================================
    // 6. 플레이어 체력 변경 이벤트 처리
    // =========================================================

    // 기존 Health.cs에서 발행하는 HealthChangedEvent를 전달받는다.
    private void OnHealthChanged(HealthChangedEvent evt)
    {
        // 게임 데이터가 준비되지 않았다면 처리하지 않는다.
        if (gameManager == null || !gameManager.IsReady)
            return;

        if (gameManager.Player == null || gameManager.Player.Target == null)
            return;

        // 다른 캐릭터의 체력 변경 이벤트는 무시한다.
        if (evt.entityId != gameManager.Player.Target.Id)
            return;

        // HP와 Armor를 한 번에 갱신한다.
        // 각각 따로 Refresh하지 않으므로 화면 갱신도 한 번만 실행된다.
        SetStatus(evt.hp, evt.armor);

        // 이벤트로 데이터가 들어왔다면 초기 연결도 완료된 상태다.
        hasInitialSync = true;
    }


    // =========================================================
    // 7. HP 및 Armor 데이터 갱신
    // =========================================================

    // HP와 Armor를 동시에 변경할 때 사용하는 함수다.
    private void SetStatus(float currentHealth, float currentArmor)
    {
        health = Mathf.Clamp(currentHealth, 0f, maxHealth);
        armor = Mathf.Clamp(currentArmor, 0f, maxArmor);

        // 두 데이터를 모두 변경한 뒤 한 번만 화면을 갱신한다.
        Refresh();
    }

    // 외부 스크립트에서 HP만 변경할 때 사용할 수 있다.
    public void SetHealth(float current, float maximum)
    {
        maxHealth = Mathf.Max(0f, maximum);
        health = Mathf.Clamp(current, 0f, maxHealth);

        Refresh();
    }

    // 외부 스크립트에서 Armor만 변경할 때 사용할 수 있다.
    public void SetArmor(float current, float maximum)
    {
        maxArmor = Mathf.Max(0f, maximum);
        armor = Mathf.Clamp(current, 0f, maxArmor);

        Refresh();
    }


    // =========================================================
    // 8. HP 및 Armor 화면 갱신
    // =========================================================

    private void Refresh()
    {
        // UI가 아직 생성되지 않았다면 갱신하지 않는다.
        if (healthText == null || armorText == null)
            return;

        // 현재 HP / 최대 HP
        healthText.text =
            $"{Mathf.CeilToInt(health)} / {Mathf.CeilToInt(maxHealth)}";

        // 현재 Armor / 최대 Armor
        armorText.text =
            $"{Mathf.CeilToInt(armor)} / {Mathf.CeilToInt(maxArmor)}";

        // 각 게이지의 채워지는 비율을 갱신한다.
        SetBar(healthFill, health, maxHealth);
        SetBar(armorFill, armor, maxArmor);
    }


    // =========================================================
    // 9. 게이지 길이 계산
    // =========================================================

    private void SetBar(
        RectTransform fill,
        float current,
        float maximum)
    {
        if (fill == null)
            return;

        float ratio = maximum > 0f
            ? current / maximum
            : 0f;

        ratio = Mathf.Clamp01(ratio);

        // 왼쪽을 고정하고 현재 수치에 따라 오른쪽 길이를 조절한다.
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(ratio, 1f);

        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }


    // =========================================================
    // 10. HUD 전체 UI 생성
    // =========================================================

    private void CreateHUD()
    {
        // -----------------------------------------------------
        // Canvas 생성
        // -----------------------------------------------------

        GameObject canvasObject = new GameObject("HealthHUDCanvas");

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        // 해상도에 따라 UI 크기를 조절한다.
        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;

        // HUD에는 클릭 기능이 없으므로 GraphicRaycaster를 추가하지 않는다.

        RectTransform canvasRect =
            canvasObject.GetComponent<RectTransform>();

        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;


        // -----------------------------------------------------
        // HP / Armor 패널 생성
        // -----------------------------------------------------

        GameObject panel = CreateObject(
            "HealthPanel",
            canvasObject.transform,
            new Vector2(320, 125),
            new Vector2(0, 0),
            new Vector2(30, 55)
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.pivot = new Vector2(0, 0);

        // 패널 배경
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = panelColor;

        // 패널 외곽선
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(1, -1);


        // -----------------------------------------------------
        // HP 제목 및 숫자
        // -----------------------------------------------------

        CreateText(
            "HP Label",
            panel.transform,
            "HP",
            18,
            accentColor,
            new Vector2(20, -18),
            new Vector2(55, 25)
        );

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


        // -----------------------------------------------------
        // HP 게이지
        // -----------------------------------------------------

        healthFill = CreateBar(
            "HP Bar",
            panel.transform,
            new Vector2(280, 12),
            new Vector2(20, -48),
            healthColor
        );


        // -----------------------------------------------------
        // Armor 제목 및 숫자
        // -----------------------------------------------------

        CreateText(
            "Armor Label",
            panel.transform,
            "ARMOR",
            18,
            accentColor,
            new Vector2(20, -70),
            new Vector2(85, 25)
        );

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


        // -----------------------------------------------------
        // Armor 게이지
        // -----------------------------------------------------

        armorFill = CreateBar(
            "Armor Bar",
            panel.transform,
            new Vector2(280, 12),
            new Vector2(20, -100),
            armorColor
        );
    }


    // =========================================================
    // 11. 게이지 배경 및 Fill 생성
    // =========================================================

    private RectTransform CreateBar(
        string objectName,
        Transform parent,
        Vector2 size,
        Vector2 position,
        Color fillColor)
    {
        // 게이지 배경 생성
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

        // 실제 수치를 표시하는 Fill 생성
        GameObject fill = CreateObject(
            objectName + " Fill",
            background.transform,
            size,
            Vector2.zero,
            Vector2.zero
        );

        RectTransform fillRect =
            fill.GetComponent<RectTransform>();

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = fillColor;

        return fillRect;
    }


    // =========================================================
    // 12. TextMeshPro 텍스트 생성
    // =========================================================

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        string text,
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

        // Inspector에 지정한 한글 폰트를 적용한다.
        if (hudFont != null)
        {
            tmpText.font = hudFont;
        }

        tmpText.text = text;
        tmpText.fontSize = fontSize;
        tmpText.color = color;
        tmpText.alignment = alignment;

        return tmpText;
    }


    // =========================================================
    // 13. 기본 UI 오브젝트 생성
    // =========================================================

    private GameObject CreateObject(
        string objectName,
        Transform parent,
        Vector2 size,
        Vector2 anchor,
        Vector2 position)
    {
        GameObject obj = new GameObject(objectName);

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.AddComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;

        rect.pivot = new Vector2(0, 1);

        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        return obj;
    }

    // ============================================================
    // 14. 캐릭터 자세 표시 HUD
    // ============================================================

    // [Inspector 설정]
    // 팀장님 MVP에서 사용하는 자세 이미지 4개를 등록한다.
    // Idle : 정지 상태
    // Walk : 걷기 상태
    // Run  : 달리기 상태
    // Crouch : 앉기 상태

    [SerializeField] private Sprite stanceIdleImage;
    [SerializeField] private Sprite stanceWalkImage;
    [SerializeField] private Sprite stanceRunImage;
    [SerializeField] private Sprite stanceCrouchImage;

    // 화면 오른쪽에 표시할 캐릭터 자세 이미지
    private Image stanceImage;


    // 캐릭터 자세 이미지 UI 생성
    private void CreateStanceHUD()
    {
        // 기존 HealthHUD Canvas를 찾아서 그 안에 생성한다.
        // HP와 Armor UI의 생성 방식은 변경하지 않는다.
        if (stanceImage != null)
            return;

        Canvas canvas = GetComponentInChildren<Canvas>();

        if (canvas == null)
        {
            Debug.LogWarning("[HealthHUD] 자세 HUD를 생성할 Canvas를 찾을 수 없습니다.");
            return;
        }

        GameObject stanceObject = new GameObject(
            "StanceImage",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        stanceObject.transform.SetParent(canvas.transform, false);

        stanceImage = stanceObject.GetComponent<Image>();

        RectTransform rect = stanceImage.rectTransform;

        // 화면 오른쪽 아래에 배치한다.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);

        // HP·Armor 패널 오른쪽에 배치
        rect.anchoredPosition = new Vector2(365f, 55f);
        rect.sizeDelta = new Vector2(80f, 110f);

        stanceImage.preserveAspect = true;

        // 처음에는 정지 자세를 표시한다.
        stanceImage.sprite = stanceIdleImage;
    }


    // 현재 플레이어 자세에 맞는 이미지 갱신
    private void RefreshStanceHUD()
    {
        if (gameManager == null || gameManager.Player == null)
            return;

        if (stanceImage == null)
            return;

        // 팀장님 MVP에서 현재 이동 모드와 이동 여부를 가져온다.
        MoveMode mode = gameManager.Player.Mode;
        bool moving = gameManager.Player.IsMoving;

        Sprite currentStance;

        // 팀장님 Hud.cs의 자세 판별 방식을 그대로 적용한다.
        if (!moving)
        {
            // 이동하지 않을 때는 앉아 있는지 확인한다.
            currentStance = mode == MoveMode.Crouch
                ? stanceCrouchImage
                : stanceIdleImage;
        }
        else if (mode == MoveMode.Run)
        {
            // 달리는 중이면 달리기 이미지
            currentStance = stanceRunImage;
        }
        else if (mode == MoveMode.Crouch)
        {
            // 앉은 상태로 이동하면 앉기 이미지
            currentStance = stanceCrouchImage;
        }
        else
        {
            // 그 외 이동 상태는 걷기 이미지
            currentStance = stanceWalkImage;
        }

        // 현재 자세에 해당하는 이미지 적용
        if (currentStance != null)
            stanceImage.sprite = currentStance;
    }

}
