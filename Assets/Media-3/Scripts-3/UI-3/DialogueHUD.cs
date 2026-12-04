
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GameAi;

[DisallowMultipleComponent]
public class DialogueHUD : MonoBehaviour
{
    // =========================================================
    // 1. Inspector 설정
    // =========================================================

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static readonly Color AccentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color TextColor =
        new Color32(235, 239, 235, 255);

    // =========================================================
    // 2. HUD UI 참조
    // =========================================================

    private Canvas canvas;

    private GameObject playerArea;
    private GameObject commanderArea;

    private Image playerImage;
    private Image commanderImage;

    private TMP_Text playerNameText;
    private TMP_Text commanderNameText;

    private TMP_Text dialogueText;
    private TMP_Text continueText;
    private TMP_Text choicesText;

    // =========================================================
    // 3. MVP 대화 시스템 연결
    // =========================================================

    private DialogueBox sourceDialogue;
    private CanvasGroup sourceCanvasGroup;

    private bool addedCanvasGroup;

    private float originalAlpha;
    private bool originalInteractable;
    private bool originalBlocksRaycasts;

    // DialogueBox 내부 필드
    private FieldInfo portraitField;
    private FieldInfo nameTextField;
    private FieldInfo lineTextField;
    private FieldInfo currentField;
    private FieldInfo lineIndexField;
    private FieldInfo choiceTextsField;

    private bool reflectionInitialized;
    private bool reflectionValid;
    private bool connectionErrorLogged;

    private float nextConnectionSearchTime;

    // =========================================================
    // 4. 화면 갱신 캐시
    // =========================================================

    private DialogueDef lastCurrent;
    private int lastLineIndex = -1;

    private bool lastPlayerSpeaking;
    private bool hasSpeakerState;

    private readonly StringBuilder choiceBuilder =
        new StringBuilder();

    // =========================================================
    // 5. 초기화 및 업데이트
    // =========================================================

    private void Start()
    {
        CreateHUD();

        HideDialogue();

        TryConnectToMVP();
    }

    private void Update()
    {
        // DialogueBox 연결 전에는 일정 간격으로만 탐색한다.
        if (sourceDialogue == null)
        {
            if (Time.unscaledTime >= nextConnectionSearchTime)
                TryConnectToMVP();

            return;
        }

        MirrorMVPDialogue();
    }

    // =========================================================
    // 6. MVP DialogueBox 연결
    // =========================================================

    private void TryConnectToMVP()
    {
        nextConnectionSearchTime = Time.unscaledTime + 1f;

        GameManager manager =
            FindFirstObjectByType<GameManager>();

        if (manager == null || manager.Dialogue == null)
            return;

        // Reflection 필드는 한 번만 확인한다.
        if (!reflectionInitialized)
            InitializeReflection();

        if (!reflectionValid)
            return;

        sourceDialogue = manager.Dialogue;

        HideSourceDialogue();

        Debug.Log("[DialogueHUD] MVP DialogueBox 연결 완료.");
    }

    private void InitializeReflection()
    {
        reflectionInitialized = true;

        System.Type type = typeof(DialogueBox);

        portraitField = type.GetField(
            "portrait",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        nameTextField = type.GetField(
            "nameText",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        lineTextField = type.GetField(
            "lineText",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        currentField = type.GetField(
            "current",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        lineIndexField = type.GetField(
            "lineIndex",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        choiceTextsField = type.GetField(
            "choiceTexts",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        reflectionValid =
            portraitField != null &&
            nameTextField != null &&
            lineTextField != null &&
            currentField != null &&
            lineIndexField != null &&
            choiceTextsField != null;

        if (!reflectionValid && !connectionErrorLogged)
        {
            Debug.LogError(
                "[DialogueHUD] MVP DialogueBox 연결 실패. " +
                "원본 필드 이름을 확인해야 합니다."
            );

            connectionErrorLogged = true;
        }
    }

    // 기존 MVP 대화창은 숨기고 내부 대화 시스템은 유지한다.
    private void HideSourceDialogue()
    {
        sourceCanvasGroup =
            sourceDialogue.GetComponent<CanvasGroup>();

        if (sourceCanvasGroup == null)
        {
            sourceCanvasGroup =
                sourceDialogue.gameObject.AddComponent<CanvasGroup>();

            addedCanvasGroup = true;
        }

        originalAlpha = sourceCanvasGroup.alpha;
        originalInteractable = sourceCanvasGroup.interactable;
        originalBlocksRaycasts = sourceCanvasGroup.blocksRaycasts;

        sourceCanvasGroup.alpha = 0f;
        sourceCanvasGroup.interactable = false;
        sourceCanvasGroup.blocksRaycasts = false;
    }

    // =========================================================
    // 7. MVP 대화 내용 반영
    // =========================================================

    private void MirrorMVPDialogue()
    {
        if (sourceDialogue == null || !sourceDialogue.IsActive)
        {
            HideDialogue();
            return;
        }

        Image sourcePortrait =
            portraitField.GetValue(sourceDialogue) as Image;

        TMP_Text sourceName =
            nameTextField.GetValue(sourceDialogue) as TMP_Text;

        TMP_Text sourceLine =
            lineTextField.GetValue(sourceDialogue) as TMP_Text;

        DialogueDef current =
            currentField.GetValue(sourceDialogue) as DialogueDef;

        int lineIndex =
            (int)lineIndexField.GetValue(sourceDialogue);

        if (sourcePortrait == null ||
            sourceName == null ||
            sourceLine == null ||
            current == null ||
            current.lines == null ||
            lineIndex < 0 ||
            lineIndex >= current.lines.Length)
        {
            HideDialogue();
            return;
        }

        bool newLine =
            lastCurrent != current ||
            lastLineIndex != lineIndex;

        // 현재 대사의 화자 확인
        string speakerId = current.lines[lineIndex].speaker;

        bool playerSpeaking = speakerId == "player";

        UpdateSpeaker(
            playerSpeaking,
            sourceName.text,
            sourcePortrait.sprite
        );

        // 대사 내용은 변경되었을 때만 갱신한다.
        if (newLine || dialogueText.text != sourceLine.text)
        {
            dialogueText.text = sourceLine.text;
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        // MVP의 타이핑 진행 상태 반영
        if (dialogueText.maxVisibleCharacters !=
            sourceLine.maxVisibleCharacters)
        {
            dialogueText.maxVisibleCharacters =
                sourceLine.maxVisibleCharacters;
        }

        lastCurrent = current;
        lastLineIndex = lineIndex;

        RefreshChoices();

        if (!canvas.gameObject.activeSelf)
            canvas.gameObject.SetActive(true);
    }

    // =========================================================
    // 8. 화자 정보 갱신
    // =========================================================

    private void UpdateSpeaker(
        bool playerSpeaking,
        string speakerName,
        Sprite portrait)
    {
        GameObject targetArea =
            playerSpeaking ? playerArea : commanderArea;

        GameObject otherArea =
            playerSpeaking ? commanderArea : playerArea;

        if (!hasSpeakerState ||
            lastPlayerSpeaking != playerSpeaking)
        {
            targetArea.SetActive(true);
            otherArea.SetActive(false);

            lastPlayerSpeaking = playerSpeaking;
            hasSpeakerState = true;
        }

        Image targetImage =
            playerSpeaking ? playerImage : commanderImage;

        TMP_Text targetName =
            playerSpeaking ? playerNameText : commanderNameText;

        if (targetImage.sprite != portrait)
            targetImage.sprite = portrait;

        bool hasPortrait = portrait != null;

        if (targetImage.enabled != hasPortrait)
            targetImage.enabled = hasPortrait;

        if (targetName.text != speakerName)
            targetName.text = speakerName;
    }

    // =========================================================
    // 9. 선택지 갱신
    // =========================================================

    private void RefreshChoices()
    {
        List<TextMeshProUGUI> sourceChoices =
            choiceTextsField.GetValue(sourceDialogue)
            as List<TextMeshProUGUI>;

        if (sourceChoices == null)
            return;

        choiceBuilder.Clear();

        foreach (TextMeshProUGUI choice in sourceChoices)
        {
            if (choice == null ||
                !choice.gameObject.activeSelf ||
                string.IsNullOrEmpty(choice.text))
            {
                continue;
            }

            choiceBuilder.AppendLine(choice.text);
        }

        string newChoices = choiceBuilder.ToString();

        if (choicesText.text != newChoices)
            choicesText.text = newChoices;

        bool hasChoices = choiceBuilder.Length > 0;

        if (choicesText.gameObject.activeSelf != hasChoices)
            choicesText.gameObject.SetActive(hasChoices);

        string instruction = hasChoices
            ? "숫자 키로 선택 · SPACE 또는 클릭하여 계속"
            : "SPACE 또는 클릭하여 계속";

        if (continueText.text != instruction)
            continueText.text = instruction;
    }

    // =========================================================
    // 10. HUD 생성
    // =========================================================

    private void CreateHUD()
    {
        GameObject canvasObject = new GameObject(
            "DialogueHUD_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = CreateUIObject(
            "DialoguePanel",
            canvas.transform
        );

        RectTransform panelRect =
            panel.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.04f, 0.035f);
        panelRect.anchorMax = new Vector2(0.96f, 0.315f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = AccentColor;
        panelImage.raycastTarget = false;

        GameObject inner = CreateUIObject(
            "DialogueInner",
            panel.transform
        );

        RectTransform innerRect =
            inner.GetComponent<RectTransform>();

        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(2, 2);
        innerRect.offsetMax = new Vector2(-2, -2);

        Image innerImage = inner.AddComponent<Image>();
        innerImage.color = PanelColor;
        innerImage.raycastTarget = false;

        playerArea = CreateSpeakerArea(
            "PlayerArea",
            inner.transform,
            true,
            out playerImage,
            out playerNameText
        );

        commanderArea = CreateSpeakerArea(
            "CommanderArea",
            inner.transform,
            false,
            out commanderImage,
            out commanderNameText
        );

        dialogueText = CreateText(
            "DialogueText",
            inner.transform,
            30,
            TextColor,
            TextAlignmentOptions.Center
        );

        RectTransform dialogueRect =
            dialogueText.GetComponent<RectTransform>();

        dialogueRect.anchorMin = new Vector2(0.19f, 0.30f);
        dialogueRect.anchorMax = new Vector2(0.81f, 0.82f);
        dialogueRect.offsetMin = Vector2.zero;
        dialogueRect.offsetMax = Vector2.zero;

        dialogueText.textWrappingMode =
            TextWrappingModes.Normal;

        choicesText = CreateText(
            "ChoicesText",
            inner.transform,
            19,
            AccentColor,
            TextAlignmentOptions.Left
        );

        RectTransform choicesRect =
            choicesText.GetComponent<RectTransform>();

        choicesRect.anchorMin = new Vector2(0.20f, 0.07f);
        choicesRect.anchorMax = new Vector2(0.80f, 0.27f);
        choicesRect.offsetMin = Vector2.zero;
        choicesRect.offsetMax = Vector2.zero;

        continueText = CreateText(
            "ContinueText",
            inner.transform,
            16,
            AccentColor,
            TextAlignmentOptions.Center
        );

        RectTransform continueRect =
            continueText.GetComponent<RectTransform>();

        continueRect.anchorMin = new Vector2(0.25f, 0.01f);
        continueRect.anchorMax = new Vector2(0.75f, 0.07f);
        continueRect.offsetMin = Vector2.zero;
        continueRect.offsetMax = Vector2.zero;

        continueText.text = "SPACE 또는 클릭하여 계속";

        playerArea.SetActive(false);
        commanderArea.SetActive(false);
        choicesText.gameObject.SetActive(false);

        canvas.gameObject.SetActive(false);
    }

    // =========================================================
    // 11. 화자 영역 생성
    // =========================================================

    private GameObject CreateSpeakerArea(
        string objectName,
        Transform parent,
        bool isLeft,
        out Image portraitImage,
        out TMP_Text nameText)
    {
        GameObject area = CreateUIObject(
            objectName,
            parent
        );

        RectTransform areaRect =
            area.GetComponent<RectTransform>();

        if (isLeft)
        {
            areaRect.anchorMin = new Vector2(0.015f, 0.08f);
            areaRect.anchorMax = new Vector2(0.17f, 0.95f);
        }
        else
        {
            areaRect.anchorMin = new Vector2(0.83f, 0.08f);
            areaRect.anchorMax = new Vector2(0.985f, 0.95f);
        }

        areaRect.offsetMin = Vector2.zero;
        areaRect.offsetMax = Vector2.zero;

        Image frame = area.AddComponent<Image>();
        frame.color = PanelColor;
        frame.raycastTarget = false;

        Outline outline = area.AddComponent<Outline>();
        outline.effectColor = AccentColor;
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject imageObject = CreateUIObject(
            "PortraitImage",
            area.transform
        );

        RectTransform imageRect =
            imageObject.GetComponent<RectTransform>();

        imageRect.anchorMin = new Vector2(0.02f, 0.19f);
        imageRect.anchorMax = new Vector2(0.98f, 0.98f);
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        portraitImage = imageObject.AddComponent<Image>();
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;

        GameObject nameObject = CreateUIObject(
            "SpeakerName",
            area.transform
        );

        RectTransform nameRect =
            nameObject.GetComponent<RectTransform>();

        nameRect.anchorMin = new Vector2(0f, 0f);
        nameRect.anchorMax = new Vector2(1f, 0.18f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        Image nameBackground =
            nameObject.AddComponent<Image>();

        nameBackground.color = AccentColor;
        nameBackground.raycastTarget = false;

        nameText = CreateText(
            "SpeakerNameText",
            nameObject.transform,
            22,
            Color.black,
            TextAlignmentOptions.Center
        );

        nameText.fontStyle = FontStyles.Bold;

        RectTransform nameTextRect =
            nameText.GetComponent<RectTransform>();

        nameTextRect.anchorMin = Vector2.zero;
        nameTextRect.anchorMax = Vector2.one;
        nameTextRect.offsetMin = Vector2.zero;
        nameTextRect.offsetMax = Vector2.zero;

        return area;
    }

    // =========================================================
    // 12. 공통 UI 생성
    // =========================================================

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateUIObject(
            objectName,
            parent
        );

        TextMeshProUGUI text =
            textObject.AddComponent<TextMeshProUGUI>();

        if (hudFont != null)
            text.font = hudFont;

        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;

        return text;
    }

    private GameObject CreateUIObject(
        string objectName,
        Transform parent)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer)
        );

        obj.transform.SetParent(parent, false);

        return obj;
    }

    // =========================================================
    // 13. 외부 호출용 표시 및 숨김
    // =========================================================

    public void ShowDialogue(
        bool playerSpeaking,
        string speakerName,
        string message,
        Sprite portrait)
    {
        if (canvas == null)
            return;

        UpdateSpeaker(
            playerSpeaking,
            speakerName,
            portrait
        );

        if (dialogueText.text != message)
            dialogueText.text = message;

        dialogueText.maxVisibleCharacters = int.MaxValue;

        continueText.gameObject.SetActive(true);
        canvas.gameObject.SetActive(true);
    }

    public void HideDialogue()
    {
        if (canvas != null && canvas.gameObject.activeSelf)
        {
            canvas.gameObject.SetActive(false);

            hasSpeakerState = false;
            lastCurrent = null;
            lastLineIndex = -1;
        }
    }

    // =========================================================
    // 14. 종료 처리
    // =========================================================

    private void OnDestroy()
    {
        // 기존 CanvasGroup 설정을 원래대로 복구한다.
        if (sourceCanvasGroup != null)
        {
            if (addedCanvasGroup)
            {
                Destroy(sourceCanvasGroup);
            }
            else
            {
                sourceCanvasGroup.alpha = originalAlpha;
                sourceCanvasGroup.interactable = originalInteractable;
                sourceCanvasGroup.blocksRaycasts = originalBlocksRaycasts;
            }
        }
    }
}