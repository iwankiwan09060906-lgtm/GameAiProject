
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameAi
{
    public class MissionHUD : MonoBehaviour
    {
        // =========================================================
        // 1. Inspector 설정
        // =========================================================

        public enum MissionDisplayMode
        {
            Auto,
            Eliminate,
            Steal,
            StealExit,
            Bomb
        }

        [Header("Mission Display")]
        [SerializeField]
        [Tooltip("Auto는 실제 게임 데이터를 읽고, 나머지는 미션별 미리보기")]
        private MissionDisplayMode displayMode = MissionDisplayMode.Auto;

        [Header("Preview Settings")]
        [SerializeField]
        [Tooltip("자료 확보 또는 탈출 미리보기의 완료 상태")]
        private bool previewObjectiveCompleted = false;

        [Header("Mission HUD Font")]
        [SerializeField]
        [Tooltip("미션 HUD 전체에 적용할 TextMeshPro 한글 폰트 에셋")]
        private TMP_FontAsset hudFont;


        // =========================================================
        // 2. HUD 디자인 색상
        // =========================================================

        private readonly Color panelColor =
            new Color32(23, 29, 36, 225);

        private Color outlineColor => UiTheme.Accent;

        private Color accentColor => UiTheme.Accent;

        private readonly Color inactiveColor =
            new Color32(65, 77, 88, 255);

        private Color progressColor => UiTheme.Accent;

        private readonly Color textColor =
            new Color32(235, 239, 235, 255);


        // =========================================================
        // 3. 게임 데이터 및 UI 참조
        // =========================================================

        private GameManager gameManager;

        private GameObject missionPanel;
        private GameObject progressBack;

        private RectTransform panelRect;

        private TextMeshProUGUI missionNameText;
        private TextMeshProUGUI objectiveText;
        private TextMeshProUGUI progressPreviewText;
        private TextMeshProUGUI timeText;

        private RectTransform progressFillRect;

        private const float NormalPanelHeight = 190f;
        private const float CompactPanelHeight = 145f;
        private const float ProgressWidth = 390f;


        // =========================================================
        // 4. UI 갱신 캐시
        // =========================================================

        // 현재 표시 모드가 변경되었는지 확인한다.
        private MissionDisplayMode previousDisplayMode;
        private bool hasPreviousDisplayMode;

        // 미리보기 완료 설정이 변경되었는지 확인한다.
        private bool previousPreviewCompleted;
        private bool hasPreviousPreviewSettings;

        // 레이아웃 변경 여부
        private bool previousCompactLayout;
        private bool hasPreviousLayout;

        // 게이지 진행도 변경 여부
        private float previousGaugeProgress = -1f;

        // 시간 표시 변경 여부
        private int previousTimeSeconds = -1;
        private bool previousTimeCountdown;

        // 패널 표시 상태
        private bool isPanelVisible;


        // =========================================================
        // 5. 초기화
        // =========================================================

        private void Start()
        {
            gameManager = FindFirstObjectByType<GameManager>();

            // 미리보기 모드는 HUD 씬을 단독으로 볼 때만 쓴다. 게임 안에서는 항상 실제 미션을 보인다
            if (gameManager != null) displayMode = MissionDisplayMode.Auto;

            CreateHUD();

            if (hudFont == null)
            {
                Debug.LogWarning(
                    "[MissionHUD] TMP 폰트 에셋이 연결되지 않았습니다."
                );
            }

            if (displayMode == MissionDisplayMode.Auto)
            {
                Debug.Log(
                    gameManager == null
                        ? "[MissionHUD] 게임 데이터 대기 중"
                        : "[MissionHUD] 실제 게임 연동 모드"
                );
            }
            else
            {
                Debug.Log(
                    $"[MissionHUD] {displayMode} 미리보기 모드"
                );
            }
        }


        // =========================================================
        // 6. HUD 생성
        // =========================================================

        private void CreateHUD()
        {
            // Canvas 생성
            GameObject canvasObject = new GameObject(
                "MissionHUD_Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler =
                canvasObject.GetComponent<CanvasScaler>();

            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution =
                new Vector2(1920, 1080);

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

            panelRect.anchoredPosition =
                new Vector2(-30, -30);

            panelRect.sizeDelta =
                new Vector2(430, NormalPanelHeight);

            Image panelImage =
                missionPanel.AddComponent<Image>();

            panelImage.color = panelColor;

            Outline outline =
                missionPanel.AddComponent<Outline>();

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
            progressPreviewText = CreateText(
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

            backRect.anchoredPosition =
                new Vector2(20, -122);

            backRect.sizeDelta =
                new Vector2(ProgressWidth, 14);

            Image backImage =
                progressBack.AddComponent<Image>();

            backImage.color = inactiveColor;


            // 게이지 채움 영역
            GameObject fillObject = CreateUIObject(
                "ProgressFill",
                progressBack.transform
            );

            progressFillRect =
                fillObject.GetComponent<RectTransform>();

            progressFillRect.anchorMin = new Vector2(0, 0);
            progressFillRect.anchorMax = new Vector2(0, 1);
            progressFillRect.pivot = new Vector2(0, 0.5f);

            progressFillRect.anchoredPosition = Vector2.zero;
            progressFillRect.sizeDelta = Vector2.zero;

            Image progressFill =
                fillObject.AddComponent<Image>();

            progressFill.color = progressColor;


            // 시간 표시
            timeText = CreateText(
                "MissionTime",
                missionPanel.transform,
                new Vector2(20, -150),
                new Vector2(390, 30),
                18,
                textColor
            );
        }


        // =========================================================
        // 7. 공통 UI 오브젝트 생성
        // =========================================================

        private GameObject CreateUIObject(
            string objectName,
            Transform parent
        )
        {
            GameObject obj = new GameObject(
                objectName,
                typeof(RectTransform)
            );

            obj.transform.SetParent(parent, false);

            return obj;
        }


        // =========================================================
        // 8. 공통 텍스트 생성
        // =========================================================

        private TextMeshProUGUI CreateText(
            string objectName,
            Transform parent,
            Vector2 position,
            Vector2 size,
            float fontSize,
            Color color
        )
        {
            GameObject obj = CreateUIObject(
                objectName,
                parent
            );

            RectTransform rect =
                obj.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);

            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI tmpText =
                obj.AddComponent<TextMeshProUGUI>();

            // Inspector에 지정한 TMP 폰트를 적용한다.
            if (hudFont != null)
            {
                tmpText.font = hudFont;
            }

            tmpText.fontSize = fontSize;
            tmpText.color = color;

            tmpText.alignment =
                TextAlignmentOptions.Left;

            // 텍스트가 자동으로 줄바꿈되지 않도록 설정한다.
            tmpText.textWrappingMode =
                TextWrappingModes.NoWrap;

            return tmpText;
        }


        // =========================================================
        // 9. 매 프레임 갱신
        // =========================================================

        private void Update()
        {
            // Inspector에서 표시 모드가 변경되었는지 확인한다.
            CheckDisplayModeChange();

            // 미리보기 모드
            if (displayMode != MissionDisplayMode.Auto)
            {
                UpdatePreviewIfChanged();
                return;
            }

            // 실제 게임 모드
            UpdateActualMission();
        }


        // =========================================================
        // 10. 표시 모드 변경 확인
        // =========================================================

        private void CheckDisplayModeChange()
        {
            if (hasPreviousDisplayMode &&
                previousDisplayMode == displayMode)
            {
                return;
            }

            previousDisplayMode = displayMode;
            hasPreviousDisplayMode = true;

            // 이전 모드의 캐시가 새 모드에 영향을 주지 않도록 초기화한다.
            ResetUpdateCache();

            hasPreviousPreviewSettings = false;
        }


        // =========================================================
        // 11. 실제 게임 미션 갱신
        // =========================================================

        private void UpdateActualMission()
        {
            // GameManager가 아직 생성되지 않았다면 다시 탐색한다.
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameManager == null)
            {
                SetPanelVisible(false);
                return;
            }

            MissionManager mission = gameManager.Mission;

            if (mission == null)
            {
                SetPanelVisible(false);
                return;
            }

            // 준비 단계에서는 HUD를 표시하지 않는다.
            bool shouldShow =
                mission.State != MissionManager.Prep;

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


            // 게이지
            UpdateMissionGauge(mission);


            // 시간은 초 단위가 바뀔 때만 갱신한다.
            bool isCountdown = mission.TimeLimit > 0f;

            float currentTime = isCountdown
                ? mission.TimeLeft
                : mission.Elapsed;

            UpdateTime(currentTime, isCountdown);
        }


        // =========================================================
        // 12. 미션별 게이지 처리
        // =========================================================

        // 모든 미션에서 게이지가 찬다: 소탕 = 처치 수, 탈취 = 다운로드, 탈취 후 탈출 = 다운로드(앞 절반) + 출구 접근(뒤 절반)
        private int shownGaugeKey = int.MinValue;

        private void UpdateMissionGauge(MissionManager mission)
        {
            SetCompactLayout(false);
            SetProgressVisible(true);

            float progress = mission.Progress;
            int percent = Mathf.FloorToInt(Mathf.Clamp01(progress) * 100f);
            SetGaugeProgress(progress);

            // 글자는 처치 수·퍼센트·단계가 바뀔 때만 다시 만든다(매 프레임 문자열 할당 방지)
            int key = (mission.Kills * 1000 + percent) * 2 + (mission.Stolen ? 1 : 0);
            if (key == shownGaugeKey) return;
            shownGaugeKey = key;
            switch (mission.MissionType)
            {
                case "eliminate":
                    SetText(progressPreviewText, "AREA CLEAR  " + mission.Kills + " / " + mission.TotalEnemies);
                    break;

                case "steal":
                    SetText(progressPreviewText, (mission.Stolen ? "DATA SECURED  " : "DATA DOWNLOAD  ") + percent + "%");
                    break;

                case "steal_exit":
                    SetText(progressPreviewText, (mission.Stolen ? "EXFILTRATION  " : "DATA DOWNLOAD  ") + percent + "%");
                    break;

                case "bomb":
                    SetText(progressPreviewText, "BOMB DEFUSAL  " + percent + "%");
                    break;

                default:
                    SetText(progressPreviewText, "MISSION PROGRESS  " + percent + "%");
                    break;
            }

        }


        // =========================================================
        // 13. 미리보기 갱신
        // =========================================================

        private void UpdatePreviewIfChanged()
        {
            // 완료 설정이 변경되지 않았다면 반복 갱신하지 않는다.
            if (hasPreviousPreviewSettings &&
                previousPreviewCompleted == previewObjectiveCompleted)
            {
                return;
            }

            previousPreviewCompleted = previewObjectiveCompleted;
            hasPreviousPreviewSettings = true;

            UpdatePreview();
        }


        private void UpdatePreview()
        {
            SetPanelVisible(true);

            string missionType = GetPreviewMissionType();

            SetText(
                missionNameText,
                GetPreviewMissionName(missionType)
            );

            SetText(
                objectiveText,
                GetPreviewObjectiveText(missionType)
            );

            SetCompactLayout(false);
            SetProgressVisible(true);
            UpdatePreviewGauge(missionType);

            bool isCountdown = missionType == "bomb";

            SetText(
                timeText,
                isCountdown
                    ? "남은 시간 00:00"
                    : "경과 시간 00:00"
            );
        }


        // =========================================================
        // 14. 미리보기 미션 종류 결정
        // =========================================================

        private string GetPreviewMissionType()
        {
            switch (displayMode)
            {
                case MissionDisplayMode.Eliminate:
                    return "eliminate";

                case MissionDisplayMode.Steal:
                    return "steal";

                case MissionDisplayMode.StealExit:
                    return "steal_exit";

                case MissionDisplayMode.Bomb:
                    return "bomb";

                default:
                    return "eliminate";
            }
        }


        // =========================================================
        // 15. 미리보기 미션 이름
        // =========================================================

        private string GetPreviewMissionName(string missionType)
        {
            switch (missionType)
            {
                case "eliminate":
                    return "적 소탕 작전 미리보기";

                case "steal":
                    return "기밀 자료 확보";

                case "steal_exit":
                    return "기밀 자료 탈취 및 탈출";

                case "bomb":
                    return "폭탄 해체";

                default:
                    return "작전 수행";
            }
        }


        // =========================================================
        // 16. 미리보기 목표 문구
        // =========================================================

        private string GetPreviewObjectiveText(string missionType)
        {
            switch (missionType)
            {
                case "eliminate":
                    return "작전 구역 내 모든 적 병력을 섬멸하라";

                case "steal":
                    return previewObjectiveCompleted
                        ? "기밀 자료 확보 완료"
                        : "기밀 자료를 확보하라";

                case "steal_exit":
                    return previewObjectiveCompleted
                        ? "탈출 지점으로 이동하라"
                        : "자료를 확보하고 탈출 지점으로 이동하라";

                case "bomb":
                    return "폭탄을 해체하라";

                default:
                    return "작전 목표를 확인하라";
            }
        }


        // =========================================================
        // 17. 미리보기 게이지
        // =========================================================

        private void UpdatePreviewGauge(string missionType)
        {
            // 기본값은 0%, 완료 체크 시 100%
            float previewProgress = 0f;

            switch (missionType)
            {
                case "eliminate":
                    SetText(progressPreviewText, "AREA CLEAR");

                    previewProgress =
                        previewObjectiveCompleted ? 1f : 0f;
                    break;

                case "steal":
                    SetText(progressPreviewText, "DATA ACQUISITION");

                    previewProgress =
                        previewObjectiveCompleted ? 1f : 0f;
                    break;

                case "steal_exit":
                    SetText(progressPreviewText, "EXFILTRATION");

                    previewProgress =
                        previewObjectiveCompleted ? 1f : 0.5f;
                    break;

                case "bomb":
                    SetText(progressPreviewText, "BOMB DEFUSAL");
                    break;
            }

            SetGaugeProgress(previewProgress);
        }


        // =========================================================
        // 18. 패널 표시 상태
        // =========================================================

        private void SetPanelVisible(bool visible)
        {
            if (isPanelVisible == visible)
                return;

            isPanelVisible = visible;
            missionPanel.SetActive(visible);
        }


        // =========================================================
        // 19. 게이지 표시 상태
        // =========================================================

        private void SetProgressVisible(bool visible)
        {
            if (progressBack.activeSelf != visible)
            {
                progressBack.SetActive(visible);
            }

            if (progressPreviewText.gameObject.activeSelf != visible)
            {
                progressPreviewText.gameObject.SetActive(visible);
            }
        }


        // =========================================================
        // 20. 패널 레이아웃 변경
        // =========================================================

        private void SetCompactLayout(bool compact)
        {
            // 기존 레이아웃과 같으면 다시 설정하지 않는다.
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
                compact
                    ? CompactPanelHeight
                    : NormalPanelHeight
            );
        }


        // =========================================================
        // 21. 게이지 진행도 변경
        // =========================================================

        private void SetGaugeProgress(float progress)
        {
            float normalizedProgress =
                Mathf.Clamp01(progress);

            // 진행도가 동일하면 크기를 다시 계산하지 않는다.
            if (Mathf.Approximately(
                previousGaugeProgress,
                normalizedProgress))
            {
                return;
            }

            previousGaugeProgress = normalizedProgress;

            progressFillRect.sizeDelta =
                new Vector2(
                    ProgressWidth * normalizedProgress,
                    0
                );
        }


        // =========================================================
        // 22. 시간 표시 갱신
        // =========================================================

        private void UpdateTime(float currentTime, bool isCountdown)
        {
            int totalSeconds =
                Mathf.Max(0, Mathf.FloorToInt(currentTime));

            // 같은 초와 같은 시간 표시 방식이면 갱신하지 않는다.
            if (previousTimeSeconds == totalSeconds &&
                previousTimeCountdown == isCountdown)
            {
                return;
            }

            previousTimeSeconds = totalSeconds;
            previousTimeCountdown = isCountdown;

            SetText(
                timeText,
                FormatTime(totalSeconds, isCountdown)
            );
        }


        // =========================================================
        // 23. 텍스트 변경
        // =========================================================

        private void SetText(
            TextMeshProUGUI target,
            string newText
        )
        {
            // 기존 내용과 같으면 텍스트를 다시 설정하지 않는다.
            if (target.text == newText)
                return;

            target.text = newText;
        }


        // =========================================================
        // 24. UI 갱신 캐시 초기화
        // =========================================================

        private void ResetUpdateCache()
        {
            hasPreviousLayout = false;

            previousGaugeProgress = -1f;
            shownGaugeKey = int.MinValue;

            previousTimeSeconds = -1;
            previousTimeCountdown = false;
        }


        // =========================================================
        // 25. 실제 게임 미션 이름
        // =========================================================

        private string GetMissionName(
            string mapId,
            string missionType
        )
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
        // 26. 실제 게임 목표 문구
        // =========================================================

        private string GetObjectiveText(MissionManager mission)
        {
            switch (mission.MissionType)
            {
                case "eliminate":

                    if (SceneFlow.SelectedMapId == "map_04")
                    {
                        return "남아 있는 적을 모두 제거하라";
                    }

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
                    return mission.ObjectiveText;
            }
        }


        // =========================================================
        // 27. 시간 표시 형식
        // =========================================================

        private string FormatTime(
            int totalSeconds,
            bool isCountdown
        )
        {
            string formattedTime =
                (totalSeconds / 60).ToString("00") + ":" +
                (totalSeconds % 60).ToString("00");

            return (isCountdown ? "남은 시간 " : "경과 시간 ") +
                   formattedTime;
        }
    }
}
