
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameAi
{
    [DisallowMultipleComponent]
    public class MissionHUD : MonoBehaviour
    {
        // =========================================================
        // 1. Inspector 설정
        // =========================================================

        [Header("Mission HUD Font")]
        [SerializeField]
        [Tooltip("미션 HUD 전체에 적용할 TextMeshPro 한글 폰트")]
        private TMP_FontAsset hudFont;


        // =========================================================
        // 2. HUD 색상
        // =========================================================

        private readonly Color panelColor =
            new Color32(23, 29, 36, 225);

        private readonly Color outlineColor =
            new Color32(164, 214, 164, 255);

        private readonly Color accentColor =
            new Color32(164, 214, 164, 255);

        private readonly Color inactiveColor =
            new Color32(65, 77, 88, 255);

        private readonly Color progressColor =
            new Color32(164, 214, 164, 255);

        private readonly Color textColor =
            new Color32(235, 239, 235, 255);


        // =========================================================
        // 3. 설정값
        // =========================================================

        private const float NormalPanelHeight = 190f;
        private const float CompactPanelHeight = 145f;
        private const float ProgressWidth = 390f;

        private const float GameManagerSearchInterval = 1f;


        // =========================================================
        // 4. 게임 데이터 및 UI 참조
        // =========================================================

        private GameManager gameManager;

        private GameObject missionPanel;
        private GameObject progressBack;

        private RectTransform panelRect;
        private RectTransform progressFillRect;

        private TextMeshProUGUI missionNameText;
        private TextMeshProUGUI objectiveText;
        private TextMeshProUGUI progressTitleText;
        private TextMeshProUGUI timeText;


        // =========================================================
        // 5. 갱신 캐시
        // =========================================================

        private float nextGameManagerSearch;

        private float previousGaugeProgress = -1f;

        private int previousTimeSeconds = -1;
        private bool previousTimeCountdown;

        private bool previousCompactLayout;
        private bool hasPreviousLayout;

        private bool isPanelVisible;


        // =========================================================
        // 6. 초기화
        // =========================================================

        private void Start()
        {
            CreateHUD();

            FindGameManager();

            nextGameManagerSearch =
                Time.unscaledTime + GameManagerSearchInterval;

            if (hudFont == null)
            {
                Debug.LogWarning(
                    "[MissionHUD] TMP 폰트 에셋이 연결되지 않았습니다."
                );
            }
        }


        // =========================================================
        // 7. 매 프레임 갱신
        // =========================================================

        private void Update()
        {
            // GameManager가 없으면 일정 간격으로 재탐색
            if (gameManager == null)
            {
                if (Time.unscaledTime >= nextGameManagerSearch)
                {
                    FindGameManager();

                    nextGameManagerSearch =
                        Time.unscaledTime + GameManagerSearchInterval;
                }

                SetPanelVisible(false);
                return;
            }

            UpdateActualMission();
        }


        // =========================================================
        // 8. GameManager 탐색
        // =========================================================

        private void FindGameManager()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
        }


        // =========================================================
        // 9. 실제 미션 데이터 갱신
        // =========================================================

        private void UpdateActualMission()
        {
            MissionManager mission = gameManager.Mission;

            if (mission == null)
            {
                SetPanelVisible(false);
                return;
            }

            // 준비 단계에서는 HUD 숨김
            bool shouldShow = mission.State != MissionManager.Prep;

            SetPanelVisible(shouldShow);

            if (!shouldShow)
                return;

            // 미션 이름
            SetText(
                missionNameText,
                GetMissionName(
                    SceneFlow.SelectedMapId,
                    mission.MissionType
                )
            );

            // 현재 목표
            SetText(
                objectiveText,
                GetObjectiveText(mission)
            );

            // 진행도
            UpdateMissionGauge(
                mission.MissionType,
                mission.Progress
            );

            // 제한 시간 또는 경과 시간
            bool isCountdown = mission.TimeLimit > 0f;

            float currentTime = isCountdown
                ? mission.TimeLeft
                : mission.Elapsed;

            UpdateTime(currentTime, isCountdown);
        }


        // =========================================================
        // 10. 미션별 게이지
        // =========================================================

        private void UpdateMissionGauge(
            string missionType,
            float progress)
        {
            bool isCompact = missionType == "steal_exit";

            SetCompactLayout(isCompact);

            // 자료 확보 후 탈출은 게이지를 표시하지 않음
            SetProgressVisible(!isCompact);

            if (isCompact)
                return;

            switch (missionType)
            {
                case "eliminate":
                    SetText(progressTitleText, "AREA CLEAR");
                    break;

                case "steal":
                    SetText(progressTitleText, "DATA ACQUISITION");
                    break;

                case "bomb":
                    SetText(progressTitleText, "BOMB DEFUSAL");
                    break;

                default:
                    SetText(progressTitleText, "MISSION PROGRESS");
                    break;
            }

            SetGaugeProgress(progress);
        }


        // =========================================================
        // 11. 패널 표시
        // =========================================================

        private void SetPanelVisible(bool visible)
        {
            if (isPanelVisible == visible)
                return;

            isPanelVisible = visible;
            missionPanel.SetActive(visible);
        }


        // =========================================================
        // 12. 게이지 표시
        // =========================================================

        private void SetProgressVisible(bool visible)
        {
            if (progressBack.activeSelf != visible)
                progressBack.SetActive(visible);

            if (progressTitleText.gameObject.activeSelf != visible)
                progressTitleText.gameObject.SetActive(visible);
        }


        // =========================================================
        // 13. 패널 레이아웃
        // =========================================================

        private void SetCompactLayout(bool compact)
        {
            if (hasPreviousLayout &&
                previousCompactLayout == compact)
            {
                return;
            }

            previousCompactLayout = compact;
            hasPreviousLayout = true;

            timeText.rectTransform.anchoredPosition =
                compact
                    ? new Vector2(20, -105)
                    : new Vector2(20, -150);

            panelRect.sizeDelta = new Vector2(
                430,
                compact ? CompactPanelHeight : NormalPanelHeight
            );
        }


        // =========================================================
        // 14. 게이지 진행도
        // =========================================================

        private void SetGaugeProgress(float progress)
        {
            float normalizedProgress = Mathf.Clamp01(progress);

            if (Mathf.Approximately(
                previousGaugeProgress,
                normalizedProgress))
            {
                return;
            }

            previousGaugeProgress = normalizedProgress;

            progressFillRect.sizeDelta = new Vector2(
                ProgressWidth * normalizedProgress,
                0
            );
        }


        // =========================================================
        // 15. 시간 표시
        // =========================================================

        private void UpdateTime(float currentTime, bool isCountdown)
        {
            int totalSeconds = Mathf.Max(
                0,
                Mathf.FloorToInt(currentTime)
            );

            if (previousTimeSeconds == totalSeconds &&
                previousTimeCountdown == isCountdown)
            {
                return;
            }

            previousTimeSeconds = totalSeconds;
            previousTimeCountdown = isCountdown;

            string formattedTime =
                (totalSeconds / 60).ToString("00") + ":" +
                (totalSeconds % 60).ToString("00");

            SetText(
                timeText,
                (isCountdown ? "남은 시간 " : "경과 시간 ") +
                formattedTime
            );
        }


        // =========================================================
        // 16. 텍스트 갱신
        // =========================================================

        private void SetText(
            TextMeshProUGUI target,
            string value)
        {
            if (target.text != value)
                target.text = value;
        }


        // =========================================================
        // 17. 미션 이름
        // =========================================================

        private string GetMissionName(
            string mapId,
            string missionType)
        {
            switch (mapId)
            {
                case "map_01":
                    return "지역 소탕";

                case "map_02":
                    return "기밀 자료 확보";

                case "map_03":
                    return "기밀 자료 탈취 및 탈출";

                case "map_04":
                    return "최종 지역 소탕";
            }

            switch (missionType)
            {
                case "steal":
                    return "기밀 자료 확보";

                case "steal_exit":
                    return "기밀 자료 탈취 및 탈출";

                case "bomb":
                    return "폭탄 해체";

                default:
                    return "지역 소탕";
            }
        }


        // =========================================================
        // 18. 미션 목표
        // =========================================================

        private string GetObjectiveText(MissionManager mission)
        {
            switch (mission.MissionType)
            {
                case "eliminate":

                    if (SceneFlow.SelectedMapId == "map_04")
                        return "남아 있는 적을 모두 제거하라";

                    return "지역 내 적을 모두 제거하라";


                case "steal":

                    return mission.Stolen
                        ? "기밀 자료 확보 완료"
                        : "기밀 자료를 확보하라";


                case "steal_exit":

                    return mission.Stolen
                        ? "탈출 지점으로 이동하라"
                        : "자료를 확보하고 탈출 지점으로 이동하라";


                case "bomb":

                    return mission.Objective != null &&
                           mission.Objective.Done
                        ? "폭탄 해체 완료"
                        : "폭탄을 해체하라";


                default:
                    return mission.ObjectiveText ?? "";
            }
        }


        // =========================================================
        // 19. HUD 생성
        // =========================================================

        private void CreateHUD()
        {
            // Canvas
            GameObject canvasObject = new GameObject(
                "MissionHUD_Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler)
            );

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler =
                canvasObject.GetComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // 메인 패널
            missionPanel = CreateUIObject(
                "MissionPanel",
                canvasObject.transform
            );

            panelRect = missionPanel.GetComponent<RectTransform>();

            panelRect.anchorMin = new Vector2(1, 1);
            panelRect.anchorMax = new Vector2(1, 1);
            panelRect.pivot = new Vector2(1, 1);
            panelRect.anchoredPosition = new Vector2(-30, -30);
            panelRect.sizeDelta = new Vector2(430, NormalPanelHeight);

            Image panelImage = missionPanel.AddComponent<Image>();
            panelImage.color = panelColor;

            Outline outline = missionPanel.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1, -1);

            // 미션 이름
            missionNameText = CreateText(
                "MissionName",
                missionPanel.transform,
                new Vector2(20, -18),
                new Vector2(390, 35),
                25,
                accentColor
            );

            // 현재 목표
            objectiveText = CreateText(
                "Objective",
                missionPanel.transform,
                new Vector2(20, -62),
                new Vector2(390, 35),
                19,
                textColor
            );

            // 게이지 제목
            progressTitleText = CreateText(
                "ProgressTitle",
                missionPanel.transform,
                new Vector2(20, -99),
                new Vector2(390, 18),
                14,
                accentColor
            );

            // 게이지 배경
            progressBack = CreateUIObject(
                "ProgressBack",
                missionPanel.transform
            );

            RectTransform backRect =
                progressBack.GetComponent<RectTransform>();

            backRect.anchorMin = new Vector2(0, 1);
            backRect.anchorMax = new Vector2(0, 1);
            backRect.pivot = new Vector2(0, 1);
            backRect.anchoredPosition = new Vector2(20, -122);
            backRect.sizeDelta = new Vector2(ProgressWidth, 14);

            Image backImage = progressBack.AddComponent<Image>();
            backImage.color = inactiveColor;

            // 게이지 채움
            GameObject fillObject = CreateUIObject(
                "ProgressFill",
                progressBack.transform
            );

            progressFillRect =
                fillObject.GetComponent<RectTransform>();

            progressFillRect.anchorMin = Vector2.zero;
            progressFillRect.anchorMax = new Vector2(0, 1);
            progressFillRect.pivot = new Vector2(0, 0.5f);
            progressFillRect.anchoredPosition = Vector2.zero;
            progressFillRect.sizeDelta = Vector2.zero;

            Image progressFill = fillObject.AddComponent<Image>();
            progressFill.color = progressColor;

            // 시간
            timeText = CreateText(
                "MissionTime",
                missionPanel.transform,
                new Vector2(20, -150),
                new Vector2(390, 30),
                18,
                textColor
            );

            // 실제 미션 데이터가 들어오기 전까지 숨김
            missionPanel.SetActive(false);
            isPanelVisible = false;
        }


        // =========================================================
        // 20. UI 오브젝트 생성
        // =========================================================

        private GameObject CreateUIObject(
            string objectName,
            Transform parent)
        {
            GameObject obj = new GameObject(
                objectName,
                typeof(RectTransform)
            );

            obj.transform.SetParent(parent, false);

            return obj;
        }


        // =========================================================
        // 21. TMP 텍스트 생성
        // =========================================================

        private TextMeshProUGUI CreateText(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            float fontSize,
            Color color)
        {
            GameObject obj = CreateUIObject(
                objectName,
                parent
            );

            RectTransform rect = obj.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text =
                obj.AddComponent<TextMeshProUGUI>();

            text.font = hudFont != null
                ? hudFont
                : TMP_Settings.defaultFontAsset;

            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.enableAutoSizing = false;

            return text;
        }
    }
}
