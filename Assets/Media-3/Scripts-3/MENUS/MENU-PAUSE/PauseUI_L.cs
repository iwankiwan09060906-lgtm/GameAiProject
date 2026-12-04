
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GameAi;

public class PauseUI_L : MonoBehaviour
{
    private PauseUI owner;

    private TextMeshProUGUI communicationText;
    private ScrollRect communicationScroll;

    // 팀장님 MVP의 기존 대사 기록
    private BarkPicker barkPicker;

    internal void Initialize(PauseUI pauseUI, RectTransform root)
    {
        owner = pauseUI;

        // 기존 게임의 BarkPicker 찾기
        barkPicker = FindFirstObjectByType<BarkPicker>();

        Build(root);

        // 초기 기록 표시
        RefreshCommunicationLog();
    }

    // 일시정지 UI가 다시 활성화될 때 최신 기록 갱신
    private void OnEnable()
    {
        RefreshCommunicationLog();
    }

    private void Build(RectTransform root)
    {
        // 왼쪽 패널
        RectTransform section = owner.CreateSection(
            "LeftMenuSection",
            root,
            new Vector2(0.07f, 0.08f),
            new Vector2(0.315f, 0.76f)
        );

        // 작전 재개
        owner.CreateMenuButton(
            "ResumeButton",
            "작전 재개",
            section,
            new Vector2(0.07f, 0.84f),
            new Vector2(0.93f, 0.95f),
            owner.ResumeRequested
        );

        // 작전 재출격
        owner.CreateMenuButton(
            "RedeployButton",
            "작전 재출격",
            section,
            new Vector2(0.07f, 0.70f),
            new Vector2(0.93f, 0.81f),
            owner.RedeployRequested
        );

        // 작전 중지
        owner.CreateMenuButton(
            "StopOperationButton",
            "작전 중지",
            section,
            new Vector2(0.07f, 0.56f),
            new Vector2(0.93f, 0.67f),
            owner.StopOperationRequested
        );

        // 통신 기록 제목
        owner.CreateText(
            "CommunicationTitle",
            "작전 통신 기록",
            section,
            21,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.07f, 0.46f),
            new Vector2(0.93f, 0.53f)
        );

        CreateCommunicationScroll(section);

        // 퇴근 버튼
        owner.CreateMenuButton(
            "QuitButton",
            "퇴근",
            root,
            new Vector2(0.82f, 0.87f),
            new Vector2(0.94f, 0.95f),
            owner.QuitRequested
        );
    }

    // 스크롤 가능한 통신 기록 영역 생성
    private void CreateCommunicationScroll(RectTransform parent)
    {
        GameObject scrollObject = new GameObject(
            "CommunicationScroll",
            typeof(RectTransform),
            typeof(Image),
            typeof(ScrollRect)
        );

        scrollObject.transform.SetParent(parent, false);

        RectTransform scrollRect =
            scrollObject.GetComponent<RectTransform>();

        owner.SetRect(
            scrollRect,
            new Vector2(0.07f, 0.06f),
            new Vector2(0.93f, 0.43f)
        );

        Image background = scrollObject.GetComponent<Image>();
        background.color = new Color32(15, 20, 26, 230);

        owner.AddOutline(scrollObject, owner.inactiveColor);

        // 화면에 보이는 영역
        GameObject viewportObject = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(Image),
            typeof(RectMask2D)
        );

        viewportObject.transform.SetParent(scrollObject.transform, false);

        RectTransform viewport =
            viewportObject.GetComponent<RectTransform>();

        owner.SetRect(viewport, Vector2.zero, Vector2.one);

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;

        // 실제 대화 내용 영역
        GameObject contentObject = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(ContentSizeFitter)
        );

        contentObject.transform.SetParent(viewportObject.transform, false);

        RectTransform content =
            contentObject.GetComponent<RectTransform>();

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        communicationText =
            contentObject.GetComponent<TextMeshProUGUI>();

        communicationText.margin =
            new Vector4(12f, 12f, 12f, 12f);

        communicationText.text = "아직 통신 기록이 없습니다.";
        communicationText.fontSize = 18;
        communicationText.color = owner.normalTextColor;
        communicationText.alignment = TextAlignmentOptions.TopLeft;
        communicationText.enableAutoSizing = false;
        communicationText.enableWordWrapping = true;
        communicationText.overflowMode = TextOverflowModes.Overflow;
        communicationText.raycastTarget = false;

        // PauseUI Inspector의 HUD 폰트 적용
        if (owner.HudFont != null)
        {
            communicationText.font = owner.HudFont;
        }

        // 내용 길이에 따라 높이 자동 조절
        ContentSizeFitter fitter =
            contentObject.GetComponent<ContentSizeFitter>();

        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        // 스크롤 설정
        communicationScroll =
            scrollObject.GetComponent<ScrollRect>();

        communicationScroll.viewport = viewport;
        communicationScroll.content = content;
        communicationScroll.horizontal = false;
        communicationScroll.vertical = true;
        communicationScroll.movementType =
            ScrollRect.MovementType.Clamped;

        communicationScroll.scrollSensitivity = 30f;
        communicationScroll.verticalScrollbar = null;
        communicationScroll.verticalNormalizedPosition = 1f;
    }

    // 팀장님 BarkPicker.History의 기존 기록을 가져옴
    private void RefreshCommunicationLog()
    {
        if (communicationText == null)
            return;

        // 아직 찾지 못했다면 다시 검색
        if (barkPicker == null)
        {
            barkPicker = FindFirstObjectByType<BarkPicker>();
        }

        if (barkPicker == null)
        {
            communicationText.text =
                "아직 통신 기록이 없습니다.";
            return;
        }

        // 기존 화면 내용을 비우고 최신 기록으로 다시 구성
        communicationText.text = "";

        foreach (var line in barkPicker.History)
        {
            AddCommunicationLine(
                "적 " + line.enemyId,
                line.text
            );
        }

        if (barkPicker.History.Count == 0)
        {
            communicationText.text =
                "아직 통신 기록이 없습니다.";
        }

        UpdateCommunicationScroll();
    }

    // 통신 기록 한 줄 추가
    internal void AddCommunicationLine(string speaker, string message)
    {
        if (communicationText == null)
            return;

        if (communicationText.text == "아직 통신 기록이 없습니다.")
        {
            communicationText.text = "";
        }

        communicationText.text +=
            $"[{speaker}]\n{message}\n\n";

        UpdateCommunicationScroll();
    }

    // 텍스트 높이 및 스크롤 갱신
    private void UpdateCommunicationScroll()
    {
        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            communicationText.rectTransform
        );

        Canvas.ForceUpdateCanvases();

        if (communicationScroll != null)
        {
            communicationScroll.verticalNormalizedPosition = 0f;
        }
    }

    // 통신 기록 초기화
    internal void ClearCommunicationLog()
    {
        if (communicationText == null)
            return;

        communicationText.text =
            "아직 통신 기록이 없습니다.";

        Canvas.ForceUpdateCanvases();

        communicationScroll.verticalNormalizedPosition = 1f;
    }
}
