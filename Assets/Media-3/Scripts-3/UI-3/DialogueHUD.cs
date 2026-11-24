
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GameAi;

// 팀장님 MVP DialogueBox의 실제 대사를 읽어 표시하는 커스텀 대화 HUD
public class DialogueHUD : MonoBehaviour
{
    [Header("폰트")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("캐릭터 이미지")]
    [SerializeField] private Sprite playerPortrait;
    [SerializeField] private Sprite commanderPortrait;

    [Header("미리보기 설정")]
    [SerializeField] private bool previewMode = false;
    [SerializeField] private float previewInterval = 2.5f;

    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static readonly Color AccentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color TextColor =
        new Color32(235, 239, 235, 255);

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

    private Coroutine previewCoroutine;

    // MVP 원본 대화 시스템
    private DialogueBox sourceDialogue;
    private CanvasGroup sourceCanvasGroup;

    // DialogueBox 내부 데이터를 읽기 위한 Reflection
    private FieldInfo portraitField;
    private FieldInfo nameTextField;
    private FieldInfo lineTextField;
    private FieldInfo currentField;
    private FieldInfo lineIndexField;
    private FieldInfo choiceTextsField;

    private bool connectionErrorLogged;

    private readonly string[] previewMessages =
    {
        "작전 구역 진입을 확인했다.",
        "주변 적의 움직임을 주의해.",
        "목표를 확인하고 임무를 진행해."
    };

    private void Start()
    {
        CreateHUD();

        if (previewMode)
        {
            previewCoroutine = StartCoroutine(PreviewDialogue());
        }
        else
        {
            HideDialogue();
            TryConnectToMVP();
        }
    }

    private void Update()
    {
        if (previewMode)
            return;

        // GameManager와 DialogueBox가 생성되는 시점이 다를 수 있으므로
        // 연결되지 않았다면 계속 탐색한다.
        if (sourceDialogue == null)
        {
            TryConnectToMVP();
            return;
        }

        MirrorMVPDialogue();
    }

    // GameManager가 관리하는 기존 DialogueBox 연결
    private void TryConnectToMVP()
    {
        GameManager manager = FindFirstObjectByType<GameManager>();

        if (manager == null || manager.Dialogue == null)
            return;

        sourceDialogue = manager.Dialogue;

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

        // 실제 MVP 소스의 필드가 변경되었을 경우 오류 표시
        if (portraitField == null ||
            nameTextField == null ||
            lineTextField == null ||
            currentField == null ||
            lineIndexField == null ||
            choiceTextsField == null)
        {
            if (!connectionErrorLogged)
            {
                Debug.LogError(
                    "[DialogueHUD] MVP DialogueBox 연결 실패. " +
                    "원본 필드 이름을 확인해야 합니다."
                );

                connectionErrorLogged = true;
            }

            sourceDialogue = null;
            return;
        }

        // 기존 MVP 대화창은 숨기되 DialogueBox 자체는 유지한다.
        // 따라서 GameManager의 Tick과 대사 진행은 그대로 작동한다.
        sourceCanvasGroup =
            sourceDialogue.GetComponent<CanvasGroup>();

        if (sourceCanvasGroup == null)
        {
            sourceCanvasGroup =
                sourceDialogue.gameObject.AddComponent<CanvasGroup>();
        }

        sourceCanvasGroup.alpha = 0f;
        sourceCanvasGroup.interactable = false;
        sourceCanvasGroup.blocksRaycasts = false;

        Debug.Log("[DialogueHUD] MVP DialogueBox 연결 완료.");
    }

    // MVP에서 현재 출력 중인 대사를 읽어 HUD에 반영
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

        // 현재 대사의 화자 ID
        string speakerId = current.lines[lineIndex].speaker;

        // 플레이어 대사만 왼쪽, 나머지는 오른쪽에 표시
        bool playerSpeaking = speakerId == "player";

        // 기존 MVP에서 사용 중인 이름과 초상화를 그대로 가져온다.
        ShowDialogue(
            playerSpeaking,
            sourceName.text,
            sourceLine.text,
            sourcePortrait.sprite
        );

        // 기존 DialogueBox의 타이핑 진행도를 그대로 반영
        dialogueText.maxVisibleCharacters =
            sourceLine.maxVisibleCharacters;

        // 기존 MVP 선택지를 그대로 읽어 표시
        RefreshChoices();
    }

    // 기존 DialogueBox의 선택지 표시 상태를 복사
    private void RefreshChoices()
    {
        if (sourceDialogue == null || choicesText == null)
            return;

        List<TextMeshProUGUI> sourceChoices =
            choiceTextsField.GetValue(sourceDialogue)
            as List<TextMeshProUGUI>;

        if (sourceChoices == null)
            return;

        StringBuilder builder = new StringBuilder();

        foreach (TextMeshProUGUI choice in sourceChoices)
        {
            if (choice == null ||
                !choice.gameObject.activeSelf ||
                string.IsNullOrEmpty(choice.text))
            {
                continue;
            }

            builder.AppendLine(choice.text);
        }

        choicesText.text = builder.ToString();

        bool hasChoices = builder.Length > 0;

        choicesText.gameObject.SetActive(hasChoices);

        continueText.text = hasChoices
            ? "숫자 키로 선택 · SPACE 또는 클릭하여 계속"
            : "SPACE 또는 클릭하여 계속";
    }

    // HUD 전체 UI 생성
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

        // 선택지 영역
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

        choicesText.alignment = TextAlignmentOptions.Left;

        // 진행 안내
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
    }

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

    // 미리보기 모드
    private IEnumerator PreviewDialogue()
    {
        int index = 0;

        while (true)
        {
            bool playerSpeaking = index % 2 == 0;

            ShowDialogue(
                playerSpeaking,
                playerSpeaking ? "나" : "지휘관",
                previewMessages[index],
                playerSpeaking ? playerPortrait : commanderPortrait
            );

            index++;

            if (index >= previewMessages.Length)
                index = 0;

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.1f, previewInterval)
            );
        }
    }

    public void ShowDialogue(
        bool playerSpeaking,
        string speakerName,
        string message,
        Sprite portrait)
    {
        if (canvas == null ||
            playerArea == null ||
            commanderArea == null ||
            dialogueText == null)
        {
            return;
        }

        playerArea.SetActive(playerSpeaking);
        commanderArea.SetActive(!playerSpeaking);

        if (playerSpeaking)
        {
            playerImage.sprite = portrait;
            playerImage.enabled = portrait != null;
            playerNameText.text = speakerName;
        }
        else
        {
            commanderImage.sprite = portrait;
            commanderImage.enabled = portrait != null;
            commanderNameText.text = speakerName;
        }

        dialogueText.text = message;
        dialogueText.maxVisibleCharacters = int.MaxValue;

        continueText.gameObject.SetActive(true);
        canvas.gameObject.SetActive(true);
    }

    public void HideDialogue()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (previewCoroutine != null)
        {
            StopCoroutine(previewCoroutine);
            previewCoroutine = null;
        }
    }
}
