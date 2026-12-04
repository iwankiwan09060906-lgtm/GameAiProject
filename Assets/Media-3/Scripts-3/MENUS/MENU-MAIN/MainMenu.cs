
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>메인 메뉴 배경, 왼쪽 메뉴 버튼, 맵/무기고 화면 전환만 담당한다.</summary>
public class MainMenu : MenuUIBase
{
    [Header("폰트 설정")]
    [SerializeField] private TMP_FontAsset inspectorHudFont;

    [Header("게임 타이틀")]
    [SerializeField] private string gameTitle = "GAME TITLE";

    [Header("효과음")]
    [SerializeField] private AudioClip hoverSoundClip;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip backSound;
    [Range(0f, 1f)][SerializeField] private float inspectorSoundVolume = 0.7f;

    private Canvas mainCanvas;
    private MainMenu_Map mapSelectionUI;
    private MainMenu_Gun armoryUI;

    private void Awake()
    {
        hudFont = inspectorHudFont;
        koreanFallbackFont = inspectorHudFont;
        soundVolume = inspectorSoundVolume;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.volume = soundVolume;

        CreateCanvas();
        CreateEventSystem();

        // 두 화면 스크립트는 Inspector에서 이 오브젝트에 함께 추가해야 한다.
        mapSelectionUI = GetComponent<MainMenu_Map>();
        armoryUI = GetComponent<MainMenu_Gun>();

        if (mapSelectionUI == null || armoryUI == null)
        {
            Debug.LogError("MainMenu 오브젝트에 MainMenu_Map과 MainMenu_Gun 컴포넌트를 추가해야 합니다.");
            enabled = false;
            return;
        }

        hoverSound = hoverSoundClip;
        BuildMainMenu();
    }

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

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        new GameObject(
            "MainMenuEventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule)
        );
    }

    private void BuildMainMenu()
    {
        RectTransform root = CreatePanel("MainBackground", mainCanvas.transform, panelColor);
        Stretch(root);

        CreateText("GameTitle", gameTitle, root, 48, outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.2f, 0.83f), new Vector2(0.8f, 0.96f));

        CreatePanel("TitleLine", root, outlineColor,
            new Vector2(0.2f, 0.815f), new Vector2(0.8f, 0.819f));

        // 전투: 클릭 사운드
        CreateMenuButton("CombatButton", "전투", root,
            new Vector2(0.07f, 0.57f), new Vector2(0.28f, 0.69f),
            clickSound, OnCombatClicked);

        // 무기고: 백 사운드
        CreateMenuButton("ArmoryButton", "무기고", root,
            new Vector2(0.07f, 0.40f), new Vector2(0.28f, 0.52f),
            backSound, OnArmoryClicked);

        // 퇴근: 클릭 사운드
        CreateMenuButton("QuitButton", "퇴근", root,
            new Vector2(0.07f, 0.23f), new Vector2(0.28f, 0.35f),
            clickSound, OnQuitClicked);

        // 하나의 폰트를 메인 메뉴, 맵 선택, 무기고에서 공통으로 사용한다.
        mapSelectionUI.Initialize(root, hudFont, koreanFallbackFont,
            audioSource, hoverSoundClip, soundVolume);

        armoryUI.Initialize(root, hudFont, koreanFallbackFont,
            audioSource, hoverSoundClip, soundVolume);
    }

    private void CreateMenuButton(
        string objectName,
        string label,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        AudioClip buttonSound,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);

        Image background = buttonObject.GetComponent<Image>();
        background.color = inactiveColor;

        Button button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        button.onClick.AddListener(() =>
        {
            PlaySound(buttonSound);
            action?.Invoke();
        });

        AddHoverEffect(buttonObject, background);

        CreateText("ButtonText", label, buttonObject.transform, 30,
            normalTextColor, TextAlignmentOptions.Center,
            new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f));
    }

    private void OnCombatClicked()
    {
        mapSelectionUI.Show();
        armoryUI.Hide();
    }

    private void OnArmoryClicked()
    {
        mapSelectionUI.Hide();
        armoryUI.Show();
    }

    private void OnQuitClicked()
    {
        Application.Quit();
    }
}
