
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 메인 메뉴 UI 전체 관리
///
/// [메뉴]
/// 전투 / 무기고 / 퇴근
///
/// [전투]
/// 오른쪽에 맵 선택 화면 표시
///
/// [무기고]
/// 왼쪽: 주 무장 3종(권총·소총·샷건, weapons.json 값) 및 보조 장비
/// 오른쪽: 기본 조작 / 추가 조작 / 장비 설명
///
/// 기존 팀장 MVP의 전투 및 무기 로직은 수정하지 않는다.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    // =====================================================
    // 1. Inspector 설정
    // =====================================================

    [Header("폰트 설정")]
    [Tooltip("기본 HUD 폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Tooltip("한글 글리프가 포함된 TMP 폰트. 기본 폰트에 한글이 없을 때 폴백으로 사용")]
    [SerializeField] private TMP_FontAsset koreanFallbackFont;

    [Header("게임 타이틀")]
    [SerializeField] private string gameTitle = "GAME TITLE";

    [Header("맵 이미지")]
    [SerializeField] private Sprite[] mapImages = new Sprite[4];

    [Header("맵 이름")]
    [SerializeField]
    private string[] mapNames =
    {
        "맵 01 - 적 소탕",
        "맵 02 - 자료 탈취",
        "맵 03 - 탈취 후 탈출",
        "맵 04 - 최종 소탕"
    };

    [Header("맵 씬 이름")]
    [SerializeField] private string[] mapSceneNames = new string[4];

    [Header("맵 ID (씬 이름이 비어 있으면 이 맵으로 게임 씬을 연다)")]
    [SerializeField] private string[] mapIds = { "map_01", "map_02", "map_03", "map_04" };

    // -----------------------------------------------------
    // 무기고 - 주 무장
    // -----------------------------------------------------

    [Header("무기고 - 무기 이름 (실행 시 weapons.json 값으로 바뀐다)")]
    [SerializeField]
    private string[] weaponNames =
    {
        "권총  P-9",
        "소총  AR-30",
        "샷건  SG-6"
    };

    [Header("무기고 - 무기 이미지")]
    [Tooltip("순서: 권총 / 소총 / 샷건 (weapons.json 순서)")]
    [SerializeField]
    private Sprite[] weaponImages = new Sprite[3];

    [Header("무기고 - 탄약 발사 방식 이미지")]
    [Tooltip("단발 무기에 사용할 이미지")]
    [SerializeField] private Sprite ammoSingleImage;

    [Tooltip("연사 무기에 사용할 이미지")]
    [SerializeField] private Sprite ammoBurstImage;

    [Tooltip("산탄 무기에 사용할 이미지. 비어 있으면 연발 이미지")]
    [SerializeField] private Sprite ammoShellImage;

    [Header("무기고 - 탄약 정보 (실행 시 weapons.json 값으로 바뀐다)")]
    [Tooltip("각 무기의 현재 탄창 탄약")]
    [SerializeField]
    private int[] magazineCurrent = { 12, 30, 6 };

    [Tooltip("각 무기의 최대 탄창 탄약")]
    [SerializeField]
    private int[] magazineMaximum = { 12, 30, 6 };

    [Tooltip("각 무기의 예비 탄약")]
    [SerializeField]
    private int[] reserveAmmo = { 36, 90, 24 };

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

    // -----------------------------------------------------
    // 효과음
    // -----------------------------------------------------

    [Header("효과음")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip mapSelectSound;
    [SerializeField] private AudioClip backSound;

    [Header("효과음 크기")]
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;

    // =====================================================
    // 2. 색상
    // =====================================================

    private readonly Color panelColor =
        new Color32(23, 29, 36, 245);

    private readonly Color outlineColor =
        new Color32(164, 214, 164, 255);

    private readonly Color inactiveColor =
        new Color32(65, 77, 88, 255);

    private readonly Color hoverColor =
        new Color32(38, 52, 62, 255);

    private readonly Color normalTextColor =
        new Color32(235, 239, 235, 255);

    private readonly Color subTextColor =
        new Color32(165, 178, 185, 255);

    private readonly Color innerPanelColor =
        new Color32(30, 39, 47, 255);

    // =====================================================
    // 3. 내부 참조
    // =====================================================

    private Canvas mainCanvas;
    private AudioSource audioSource;

    private GameObject mapSection;
    private RectTransform mapRoot;
    private GameAi.ScoreConfig scoreConfig;
    private MenuBackdrop backdrop;
    private GameObject armorySection;

    // weapons.json의 무기 정의(발사 방식 표시용). 읽지 못하면 null
    private GameAi.WeaponDef[] weaponDefs;

    private readonly Dictionary<Transform, Coroutine> scaleCoroutines =
        new Dictionary<Transform, Coroutine>();

    // =====================================================
    // 4. 초기 실행
    // =====================================================

    private void Awake()
    {
        CreateAudioSource();
        CreateCanvas();
        CreateEventSystem();
        ApplyWeaponConfig();
        BuildMainMenu();

        // 시작할 때 전투(맵 선택) 화면을 자동으로 열지 않는다.
        // 맵 선택과 무기고 화면은 모두 비활성 상태로 시작한다.
    }

    // 무기고 표시를 실제 무기 설정(weapons.json)에 맞춘다. 인스펙터 값은 파일이 없을 때만 쓴다
    private void ApplyWeaponConfig()
    {
        GameAi.WeaponConfig config = GameAi.ConfigLoader.Load<GameAi.WeaponConfig>("weapons.json");
        if (config == null || config.weapons == null || config.weapons.Length == 0)
            return;

        int count = Mathf.Min(3, config.weapons.Length);
        weaponDefs = new GameAi.WeaponDef[count];
        weaponNames = new string[count];
        magazineCurrent = new int[count];
        magazineMaximum = new int[count];
        reserveAmmo = new int[count];

        for (int i = 0; i < count; i++)
        {
            GameAi.WeaponDef def = config.weapons[i];
            weaponDefs[i] = def;
            weaponNames[i] = WeaponKind(def.id) + "  " + def.display_name;
            magazineCurrent[i] = def.mag_size;
            magazineMaximum[i] = def.mag_size;
            reserveAmmo[i] = def.reserve;
        }
    }

    private static string WeaponKind(string id)
    {
        switch (id)
        {
            case "pistol": return "권총";
            case "rifle": return "소총";
            case "shotgun": return "샷건";
            default: return id;
        }
    }

    private GameAi.WeaponDef GetWeaponDef(int index)
    {
        return weaponDefs != null && index >= 0 && index < weaponDefs.Length ? weaponDefs[index] : null;
    }

    // =====================================================
    // 5. 오디오
    // =====================================================

    private void CreateAudioSource()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.volume = soundVolume;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip, soundVolume);
    }

    // =====================================================
    // 6. Canvas
    // =====================================================

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject(
            "MainMenuCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        canvasObject.transform.SetParent(transform, false);

        mainCanvas = canvasObject.GetComponent<Canvas>();
        mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        scaler.matchWidthOrHeight = 0.5f;
    }

    // =====================================================
    // 7. EventSystem
    // =====================================================

    private void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        new GameObject(
            "MainMenuEventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule)
        );
    }

    // =====================================================
    // 8. 메인 메뉴 구성
    // =====================================================

    private void BuildMainMenu()
    {
        RectTransform root = CreatePanel(
            "MainBackground",
            mainCanvas.transform,
            panelColor
        );

        Stretch(root);

        // 맵 설계도·격자·스캔선 배경(맵 분위기 색을 따라 바뀐다)
        backdrop = MenuBackdrop.Create(root, outlineColor, mapIds);
        CreateText(
            "OpsStatus",
            "",
            root,
            14,
            subTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.03f, 0.015f),
            new Vector2(0.6f, 0.05f)
        );
        backdrop.SetStatus(root.Find("OpsStatus").GetComponent<TextMeshProUGUI>(), OpsSummary());

        CreateText(
            "GameTitle",
            gameTitle,
            root,
            48,
            outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.2f, 0.83f),
            new Vector2(0.8f, 0.96f)
        );

        CreatePanel(
            "TitleLine",
            root,
            outlineColor,
            new Vector2(0.2f, 0.815f),
            new Vector2(0.8f, 0.819f)
        );

        CreateText(
            "GameSubtitle",
            "야간 단독 침투 작전",
            root,
            18,
            subTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.2f, 0.775f),
            new Vector2(0.8f, 0.81f)
        );

        CreateMenuButton(
            "CombatButton",
            "전투",
            root,
            new Vector2(0.07f, 0.57f),
            new Vector2(0.28f, 0.69f),
            OnCombatClicked
        );

        CreateMenuButton(
            "ArmoryButton",
            "무기고",
            root,
            new Vector2(0.07f, 0.40f),
            new Vector2(0.28f, 0.52f),
            OnArmoryClicked
        );

        CreateMenuButton(
            "QuitButton",
            "퇴근",
            root,
            new Vector2(0.07f, 0.23f),
            new Vector2(0.28f, 0.35f),
            OnQuitClicked
        );

        CreateMapSection(root);
        CreateArmorySection(root);
    }

    private void CreateDifficultyButton(RectTransform section, string level, string label, Vector2 min, Vector2 max)
    {
        bool selected = GameAi.SceneFlow.SelectedDifficulty == level;
        RectTransform rect = CreatePanel("Difficulty_" + level, section, selected ? outlineColor : new Color(0f, 0f, 0f, 0.55f), min, max);
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(1f, -1f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            if (GameAi.SceneFlow.SelectedDifficulty == level) return;
            PlaySound(mapSelectSound);
            GameAi.SceneFlow.SelectedDifficulty = level;
            RebuildMapSection();
        });
        CreateText("Label", label, rect, 17, selected ? (Color)new Color32(20, 24, 28, 255) : outlineColor,
            TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
    }

    // 난이도를 바꾸면 카드 기록이 달라지므로 맵 영역을 다시 만든다
    private void RebuildMapSection()
    {
        bool active = mapSection != null && mapSection.activeSelf;
        if (mapSection != null) Destroy(mapSection);
        CreateMapSection(mapRoot);
        mapSection.SetActive(active);
    }

    // =====================================================
    // 9. 오른쪽 콘텐츠 전환
    // =====================================================

    private void ShowMapSection()
    {
        if (mapSection != null)
            mapSection.SetActive(true);

        if (armorySection != null)
            armorySection.SetActive(false);
    }

    private void ShowArmorySection()
    {
        if (mapSection != null)
            mapSection.SetActive(false);

        if (armorySection != null)
            armorySection.SetActive(true);
    }

    // =====================================================
    // 10. 맵 선택 영역
    // =====================================================

    private void CreateMapSection(RectTransform root)
    {
        GameObject sectionObject = new GameObject(
            "MapSelectionSection",
            typeof(RectTransform)
        );

        sectionObject.transform.SetParent(root, false);

        RectTransform section =
            sectionObject.GetComponent<RectTransform>();

        Stretch(section);

        mapRoot = root;
        mapSection = sectionObject;
        mapSection.SetActive(false);

        // 작전 선택 제목: 기존보다 조금 아래, 왼쪽으로 이동
        CreateText(
            "MapTitle",
            "작전 선택",
            section,
            29,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.33f, 0.70f),
            new Vector2(0.55f, 0.76f)
        );

        int clearedCount = 0;
        if (mapIds != null)
            foreach (string id in mapIds)
                if (!string.IsNullOrEmpty(id) && GameAi.GameSession.Data.HasCleared(id)) clearedCount++;
        CreateText(
            "MapProgress",
            "작전 진행  " + clearedCount + " / " + (mapIds != null ? mapIds.Length : 0),
            section,
            18,
            subTextColor,
            TextAlignmentOptions.Right,
            new Vector2(0.55f, 0.765f),
            new Vector2(0.85f, 0.80f)
        );

        // 난이도: 쉬움 · 보통 · 어려움. 카드의 CLEAR 기록은 고른 난이도 기준
        string[] levels = { "easy", "normal", "hard" };
        string[] levelNames = { "쉬움", "보통", "어려움" };
        for (int i = 0; i < levels.Length; i++)
        {
            string level = levels[i];
            float x0 = 0.56f + i * 0.1f;
            CreateDifficultyButton(section, level, levelNames[i], new Vector2(x0, 0.705f), new Vector2(x0 + 0.09f, 0.755f));
        }

        // 맵 패널 위치
        Vector2[] mapMin =
        {
        new Vector2(0.33f, 0.38f),
        new Vector2(0.61f, 0.38f),
        new Vector2(0.33f, 0.07f),
        new Vector2(0.61f, 0.07f)
    };

        Vector2[] mapMax =
        {
        new Vector2(0.57f, 0.65f),
        new Vector2(0.85f, 0.65f),
        new Vector2(0.57f, 0.34f),
        new Vector2(0.85f, 0.34f)
    };

        for (int i = 0; i < 4; i++)
        {
            CreateMapCard(section, i, mapMin[i], mapMax[i]);
        }
    }

    // =====================================================
    // 11. 맵 카드
    // =====================================================

    private void CreateMapCard(
        RectTransform parent,
        int index,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject cardObject = new GameObject(
            "MapCard_" + index,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        cardObject.transform.SetParent(parent, false);

        RectTransform cardRect =
            cardObject.GetComponent<RectTransform>();

        SetRect(cardRect, anchorMin, anchorMax);

        Image background =
            cardObject.GetComponent<Image>();

        background.color = innerPanelColor;

        Button button =
            cardObject.GetComponent<Button>();

        button.transition = Selectable.Transition.None;

        // 스테이지는 1 → 2 → 3 → 4 순서로 연다(앞 스테이지를 한 번이라도 깨야 열림)
        GameAi.SaveData save = GameAi.GameSession.Data;
        bool unlocked = save.IsUnlocked(mapIds, index);
        string cardMapId = mapIds != null && index < mapIds.Length ? mapIds[index] : null;
        GameAi.MissionRecord record = cardMapId != null ? save.Find(cardMapId, GameAi.SceneFlow.SelectedDifficulty) : null;

        button.onClick.AddListener(() =>
        {
            if (!unlocked)
            {
                PlaySound(backSound);
                return;
            }
            PlaySound(mapSelectSound);
            LoadMap(index);
        });

        if (unlocked)
            AddHoverEffect(cardObject, background);
        else
            cardObject.AddComponent<EventTrigger>().triggers = new List<EventTrigger.Entry>();

        // 맵 JSON에서 분위기 색·이름·규모를 읽는다. 없으면 기본 색과 인스펙터 이름
        string mapId = mapIds != null && index < mapIds.Length ? mapIds[index] : null;
        GameAi.MapData data = UiTheme.LoadMap(mapId);
        Color accent = UiTheme.AccentFor(mapId);

        // 카드에 올리면 배경 설계도와 색이 그 맵으로 바뀐다
        EventTrigger cardTrigger = cardObject.GetComponent<EventTrigger>();
        var focusEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        focusEnter.callback.AddListener(_ => { if (backdrop != null) backdrop.Focus(mapId); });
        cardTrigger.triggers.Add(focusEnter);
        var focusExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        focusExit.callback.AddListener(_ => { if (backdrop != null) backdrop.Focus(null); });
        cardTrigger.triggers.Add(focusExit);

        CreatePanel(
            "MapAccent",
            cardObject.transform,
            unlocked ? accent : inactiveColor,
            new Vector2(0f, 0.97f),
            new Vector2(1f, 1f)
        );

        // 카드 테두리: 열린 카드는 맵 분위기 색, 잠긴 카드는 회색
        Outline cardOutline = cardObject.AddComponent<Outline>();
        cardOutline.effectColor = unlocked ? new Color(accent.r, accent.g, accent.b, 0.55f) : inactiveColor;
        cardOutline.effectDistance = new Vector2(2f, -2f);

        Sprite mapSprite = GetArraySprite(mapImages, index);
        if (mapSprite == null)
            mapSprite = UiTheme.MiniMap(data, accent, innerPanelColor);

        if (mapSprite != null)
        {
            CreateSpriteImage(
                "MapImage",
                cardObject.transform,
                mapSprite,
                new Vector2(0.02f, 0.28f),
                new Vector2(0.98f, 0.76f)
            );
        }

        CreateText(
            "MapNumber",
            "STAGE 0" + (index + 1),
            cardObject.transform,
            19,
            accent,
            TextAlignmentOptions.Left,
            new Vector2(0.06f, 0.80f),
            new Vector2(0.50f, 0.97f)
        );

        CreateText(
            "MapStats",
            MapStats(data),
            cardObject.transform,
            13,
            subTextColor,
            TextAlignmentOptions.Right,
            new Vector2(0.45f, 0.80f),
            new Vector2(0.94f, 0.97f)
        );

        string missionLabel = GetMapName(index);
        int dash = missionLabel.LastIndexOf(" - ");
        if (dash >= 0)
            missionLabel = missionLabel.Substring(dash + 3);

        CreateText(
            "MapName",
            data != null && !string.IsNullOrEmpty(data.name) ? data.name + "  ·  " + missionLabel : GetMapName(index),
            cardObject.transform,
            19,
            normalTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.04f, 0.04f),
            new Vector2(0.96f, 0.24f)
        );

        // 상태 표시: 클리어(최고 기록) / 다음 작전 / 잠김
        if (record != null)
            CreateStageChip(cardObject.transform, "CLEAR  " + RecordLabel(record), accent, true);
        else if (unlocked)
            CreateStageChip(cardObject.transform, "NEXT OP", accent, false);
        else
            CreateLockOverlay(cardObject.transform, index);
    }

    // 카드 이미지 오른쪽 아래의 작은 상태 표시
    private void CreateStageChip(Transform card, string label, Color accent, bool filled)
    {
        RectTransform chip = CreatePanel(
            "StageChip",
            card,
            filled ? accent : new Color(0f, 0f, 0f, 0.65f),
            new Vector2(0.60f, 0.30f),
            new Vector2(0.96f, 0.41f)
        );
        Outline outline = chip.gameObject.AddComponent<Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(1f, -1f);

        CreateText(
            "StageChipText",
            label,
            chip,
            14,
            filled ? (Color)new Color32(20, 24, 28, 255) : accent,
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one
        );
    }

    // 잠긴 스테이지: 카드 전체를 어둡게 덮고 열리는 조건을 적는다
    private void CreateLockOverlay(Transform card, int index)
    {
        RectTransform overlay = CreatePanel(
            "LockOverlay",
            card,
            new Color(0.02f, 0.03f, 0.04f, 0.78f),
            Vector2.zero,
            Vector2.one
        );

        CreateText(
            "LockTitle",
            "LOCKED",
            overlay,
            30,
            subTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.50f),
            new Vector2(0.95f, 0.68f)
        );

        CreateText(
            "LockHint",
            "STAGE 0" + index + " 클리어 시 개방",
            overlay,
            15,
            subTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.36f),
            new Vector2(0.95f, 0.49f)
        );
    }

    // 고른 난이도의 기록: 점수가 있으면 "S 4,320", 점수 없는 옛 기록은 시간 "02:31"
    private string RecordLabel(GameAi.MissionRecord record)
    {
        if (record.score > 0)
        {
            if (scoreConfig == null) scoreConfig = GameAi.ConfigLoader.Load<GameAi.GameConfig>("game.json").score;
            return GameAi.ScoreRules.Grade(scoreConfig, record.score) + " " + record.score.ToString("N0");
        }
        int seconds = Mathf.FloorToInt(record.clear_time_s);
        return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    // 아래 상태 줄: "NIGHT OPS  ·  작전 구역 4  ·  적 80"
    private string OpsSummary()
    {
        int sites = 0, hostiles = 0;
        if (mapIds != null)
            foreach (string id in mapIds)
            {
                GameAi.MapData data = UiTheme.LoadMap(id);
                if (data == null) continue;
                UiTheme.CountEnemies(data, out int enemies, out _);
                sites++;
                hostiles += enemies;
            }
        return "NIGHT OPS  ·  작전 구역 " + sites + "  ·  적 " + hostiles;
    }

    // "81×52m · 적 20 · 소총병 4"
    private static string MapStats(GameAi.MapData data)
    {
        if (data == null || data.rows == null || data.rows.Length == 0)
            return "";

        UiTheme.CountEnemies(data, out int enemies, out int riflemen);
        float cell = data.cell_m > 0f ? data.cell_m : 1f;
        return Mathf.RoundToInt(data.rows[0].Length * cell) + "×" + Mathf.RoundToInt(data.rows.Length * cell) + "m  ·  적 " + enemies + "  ·  소총병 " + riflemen;
    }

    // =====================================================
    // 12. 무기고 전체 영역
    // =====================================================

    private void CreateArmorySection(RectTransform root)
    {
        GameObject sectionObject = new GameObject(
            "ArmorySection",
            typeof(RectTransform)
        );

        sectionObject.transform.SetParent(root, false);

        RectTransform section =
            sectionObject.GetComponent<RectTransform>();

        Stretch(section);

        armorySection = sectionObject;
        armorySection.SetActive(false);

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

    // =====================================================
    // 13. 왼쪽 - 주 무장 영역
    // =====================================================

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

    // =====================================================
    // 14. 개별 무기 행
    // =====================================================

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

        CreateText(
            "WeaponMode",
            FireModeText(GetWeaponDef(index), index),
            rowObject.transform,
            12,
            subTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.025f, 0.03f),
            new Vector2(0.30f, 0.22f)
        );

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

    // =====================================================
    // 15. 단발 / 연발 이미지
    // =====================================================


    private void CreateAmmoIndicators(
        Transform parent,
        int weaponIndex)
    {
        RectTransform indicatorArea = CreatePanel(
            "AmmoIndicatorArea",
            parent,
            new Color(0, 0, 0, 0),
            new Vector2(0.10f, 0.04f),
            new Vector2(0.36f, 0.94f)
        );

        // 연사·산탄 무기는 탄 그림 3개, 단발 무기는 1개
        GameAi.WeaponDef def = GetWeaponDef(weaponIndex);
        bool isShell = def != null && def.pellets > 1;
        bool isBurst = def != null ? def.auto || isShell : weaponIndex == 1;
        Sprite sprite = isShell && ammoShellImage != null ? ammoShellImage : isBurst ? ammoBurstImage : ammoSingleImage;


        if (isBurst)
        {

            // 2번 - 1번과 기존 2번 사이
            Image ammoImage2 = CreateSpriteImage(
                "AmmoIndicator_1",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.495f),
                new Vector2(1.04f, 0.765f)
            );

            // 3번 - 기존 중앙 위치
            Image ammoImage3 = CreateSpriteImage(
                "AmmoIndicator_2",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.365f),
                new Vector2(1.04f, 0.635f)
            );

            // 4번 - 기존 2번과 3번 사이
            Image ammoImage4 = CreateSpriteImage(
                "AmmoIndicator_3",
                indicatorArea,
                sprite,
                new Vector2(0.04f, 0.235f),
                new Vector2(1.04f, 0.505f)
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


    private static string FireModeText(GameAi.WeaponDef def, int index)
    {
        if (def == null)
            return index == 1 ? "연사" : "단발";

        string mode = def.pellets > 1 ? "산탄 " + def.pellets + "발" : def.auto ? "연사" : "단발";
        return mode + "  ·  사거리 " + Mathf.RoundToInt(def.range_m) + "m";
    }

    // =====================================================
    // 16. 왼쪽 아래 - 보조 장비
    // =====================================================

    private void CreateUtilityArea(RectTransform parent)
    {
        // 이 함수는 CreateWeaponArea 아래에서 호출하지 않고
        // CreateArmorySection에서 별도 영역으로 생성한다.
    }

    // =====================================================
    // 17. 보조 장비 영역 생성
    // =====================================================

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

    // =====================================================
    // 18. 보조 장비 카드
    // =====================================================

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

    // =====================================================
    // 19. 오른쪽 - 조작 안내 영역
    // =====================================================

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

    // =====================================================
    // 20. 조작 목록
    // =====================================================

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

    // =====================================================
    // 21. 장비 및 시스템 설명
    // =====================================================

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

    // =====================================================
    // 22. 왼쪽 메뉴 버튼
    // =====================================================

    private void CreateMenuButton(
        string objectName,
        string label,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(parent, false);

        RectTransform rect =
            buttonObject.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        Image background =
            buttonObject.GetComponent<Image>();

        background.color = inactiveColor;

        Button button =
            buttonObject.GetComponent<Button>();

        button.transition = Selectable.Transition.None;

        button.onClick.AddListener(() =>
        {
            PlaySound(clickSound);
            action?.Invoke();
        });

        AddHoverEffect(buttonObject, background);

        CreateText(
            "ButtonText",
            label,
            buttonObject.transform,
            24,
            normalTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.02f, 0.02f),
            new Vector2(0.98f, 0.98f)
        );
    }

    // =====================================================
    // 23. 버튼 호버 효과
    // =====================================================

    private void AddHoverEffect(
    GameObject target,
    Image background)
    {
        EventTrigger trigger =
            target.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = target.AddComponent<EventTrigger>();

        trigger.triggers = new List<EventTrigger.Entry>();

        // 각 버튼과 패널의 원래 색상 저장
        Color originalColor = background.color;

        EventTrigger.Entry enter =
            new EventTrigger.Entry();

        enter.eventID = EventTriggerType.PointerEnter;

        enter.callback.AddListener((data) =>
        {
            background.color = hoverColor;

            PlaySound(hoverSound);
            StartScaleAnimation(target.transform, 1.025f);
        });

        trigger.triggers.Add(enter);

        EventTrigger.Entry exit =
            new EventTrigger.Entry();

        exit.eventID = EventTriggerType.PointerExit;

        exit.callback.AddListener((data) =>
        {
            // 호버 전 원래 색상으로 복구
            background.color = originalColor;

            StartScaleAnimation(target.transform, 1f);
        });

        trigger.triggers.Add(exit);
    }

    // =====================================================
    // 24. 버튼 크기 애니메이션
    // =====================================================

    private void StartScaleAnimation(
        Transform target,
        float targetScale)
    {
        if (target == null)
            return;

        if (scaleCoroutines.TryGetValue(
            target,
            out Coroutine runningCoroutine))
        {
            if (runningCoroutine != null)
                StopCoroutine(runningCoroutine);
        }

        scaleCoroutines[target] =
            StartCoroutine(
                ScaleAnimation(target, targetScale)
            );
    }

    private IEnumerator ScaleAnimation(
        Transform target,
        float targetScale)
    {
        if (target == null)
            yield break;

        Vector3 startScale = target.localScale;
        Vector3 endScale = Vector3.one * targetScale;

        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (target == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            target.localScale =
                Vector3.Lerp(startScale, endScale, t);

            yield return null;
        }

        if (target != null)
            target.localScale = endScale;

        scaleCoroutines.Remove(target);
    }

    // =====================================================
    // 25. 메뉴 버튼 동작
    // =====================================================

    private void OnCombatClicked()
    {
        ShowMapSection();
    }

    private void OnArmoryClicked()
    {
        PlaySound(backSound);
        ShowArmorySection();
    }

    private void OnQuitClicked()
    {
        PlaySound(clickSound);
        Application.Quit();
    }

    // =====================================================
    // 26. 맵 로드
    // =====================================================

    private void LoadMap(int index)
    {
        string sceneName = mapSceneNames != null && index >= 0 && index < mapSceneNames.Length
            ? mapSceneNames[index]
            : null;

        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        // 씬 이름이 없으면 팀장 MVP 흐름(Game 씬 + 선택한 맵 ID)으로 연다
        if (mapIds == null || index < 0 || index >= mapIds.Length || string.IsNullOrEmpty(mapIds[index]))
        {
            Debug.LogWarning("맵 " + (index + 1) + "의 씬 이름과 맵 ID가 모두 비어 있습니다.");
            return;
        }

        GameAi.SceneFlow.LoadGame(mapIds[index]);
    }

    // =====================================================
    // 27. 배열 안전 접근
    // =====================================================

    private string GetMapName(int index)
    {
        if (mapNames == null ||
            index < 0 ||
            index >= mapNames.Length ||
            string.IsNullOrEmpty(mapNames[index]))
        {
            return "작전 " + (index + 1);
        }

        return mapNames[index];
    }

    private string GetArrayString(
        string[] array,
        int index,
        string fallback)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length ||
            string.IsNullOrEmpty(array[index]))
        {
            return fallback;
        }

        return array[index];
    }

    private Sprite GetArraySprite(
        Sprite[] array,
        int index)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length)
        {
            return null;
        }

        return array[index];
    }

    private int GetArrayInt(
        int[] array,
        int index)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length)
        {
            return 0;
        }

        return array[index];
    }

    // =====================================================
    // 28. 패널 생성
    // =====================================================

    private RectTransform CreatePanel(
        string objectName,
        Transform parent,
        Color color,
        Vector2? anchorMin = null,
        Vector2? anchorMax = null)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        if (anchorMin.HasValue && anchorMax.HasValue)
        {
            SetRect(
                rect,
                anchorMin.Value,
                anchorMax.Value
            );
        }

        Image image =
            obj.GetComponent<Image>();

        image.color = color;
        image.raycastTarget = false;

        return rect;
    }

    // =====================================================
    // 29. 이미지 생성
    // =====================================================

    private Image CreateSpriteImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        if (sprite == null)
            return null;

        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        Image image =
            obj.GetComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    // =====================================================
    // 30. 텍스트 생성
    // =====================================================

    private void CreateText(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        TextMeshProUGUI text =
            obj.GetComponent<TextMeshProUGUI>();

        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;

        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = fontSize;

        text.enableWordWrapping = true;
        text.raycastTarget = false;

        if (hudFont != null)
            text.font = hudFont;
        else if (koreanFallbackFont != null)
            text.font = koreanFallbackFont;

        if (text.font != null && koreanFallbackFont != null &&
            text.font != koreanFallbackFont &&
            !text.font.fallbackFontAssetTable.Contains(koreanFallbackFont))
        {
            text.font.fallbackFontAssetTable.Add(koreanFallbackFont);
        }
    }

    // =====================================================
    // 31. RectTransform 설정
    // =====================================================

    private void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
