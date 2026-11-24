
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 중앙 영역: 주요 임무 및 작전 통계.
/// 성공이면 연두색, 실패이면 빨간색으로 강조한다.
/// </summary>
public sealed class Result_C : MonoBehaviour
{
    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static readonly Color AccentColor =
        new Color32(164, 214, 164, 255);

    private static readonly Color FailureColor =
        new Color32(198, 76, 82, 255);

    private static readonly Color SecondaryColor =
        new Color32(155, 169, 177, 255);

    private static readonly Color NormalTextColor =
        new Color32(235, 239, 235, 255);

    private RectTransform section;
    private TMP_FontAsset hudFont;

    private Outline sectionOutline;
    private Image topAccent;
    private Image objectiveAccent;
    private Image statisticsLine;

    private TextMeshProUGUI headerText;
    private TextMeshProUGUI objectiveTitle;
    private TextMeshProUGUI statisticsTitle;

    private TextMeshProUGUI objectiveName;
    private TextMeshProUGUI objectiveResult;

    private TextMeshProUGUI killsValue;
    private TextMeshProUGUI detectionValue;
    private TextMeshProUGUI stolenValue;
    private TextMeshProUGUI healthValue;

    public void Build(RectTransform root, TMP_FontAsset font)
    {
        hudFont = font;

        section = CreatePanel(
            root,
            new Vector2(0.32f, 0.09f),
            new Vector2(0.68f, 0.77f)
        );

        headerText = CreateText(
            "Header",
            "임무 보고",
            32,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.98f)
        );

        objectiveTitle = CreateText(
            "MainObjectiveTitle",
            "주요 임무",
            28,
            AccentColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, 0.73f),
            new Vector2(0.92f, 0.81f)
        );

        CreateImage(
            "ObjectiveBackground",
            new Color32(30, 38, 46, 255),
            new Vector2(0.06f, 0.52f),
            new Vector2(0.94f, 0.70f)
        );

        objectiveAccent = CreateImage(
            "ObjectiveAccent",
            AccentColor,
            new Vector2(0.06f, 0.52f),
            new Vector2(0.075f, 0.70f)
        );

        objectiveName = CreateText(
            "MainObjectiveName",
            "적 소탕",
            30,
            NormalTextColor,
            TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.61f),
            new Vector2(0.90f, 0.69f)
        );

        objectiveResult = CreateText(
            "MainObjectiveResult",
            "임무 달성",
            24,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.53f),
            new Vector2(0.90f, 0.61f)
        );

        statisticsTitle = CreateText(
            "StatisticsTitle",
            "작전 통계",
            28,
            AccentColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, 0.41f),
            new Vector2(0.92f, 0.49f)
        );

        statisticsLine = CreateImage(
            "StatisticsLine",
            AccentColor,
            new Vector2(0.08f, 0.395f),
            new Vector2(0.92f, 0.398f)
        );

        killsValue = CreateStatRow("처치한 적", 0.30f);
        detectionValue = CreateStatRow("발각 횟수", 0.22f);
        stolenValue = CreateStatRow("자료 확보", 0.14f);
        healthValue = CreateStatRow("체력 / 방어구", 0.06f);
    }

    public void SetData(
        string missionType,
        bool success,
        int kills,
        int totalEnemies,
        int detections,
        bool stolen,
        int hp,
        int armor)
    {
        if (objectiveName == null)
            return;

        Color resultColor = success ? AccentColor : FailureColor;

        string name;
        string result;
        bool objectiveCompleted;

        switch (missionType)
        {
            case "steal":
                name = "자료 확보";
                objectiveCompleted = stolen;
                result = stolen ? "자료 확보 완료" : "자료 확보 실패";
                break;

            case "steal_exit":
                name = "자료 확보 후 탈출";
                objectiveCompleted = stolen && success;

                if (stolen && success)
                    result = "자료 확보 및 탈출 완료";
                else if (stolen)
                    result = "자료 확보 완료 · 탈출 실패";
                else
                    result = "자료 미확보 · 작전 실패";
                break;

            case "bomb":
                name = "폭탄 해체";
                objectiveCompleted = success;
                result = success ? "폭탄 해체 완료" : "폭탄 해체 실패";
                break;

            case "clear":
            case "eliminate":
            default:
                name = "적 소탕";
                objectiveCompleted = success;
                result = success ? "적 소탕 완료" : "적 소탕 실패";
                break;
        }

        objectiveName.text = name;
        objectiveResult.text = result;

        // 주요 임무 결과는 해당 임무의 달성 여부를 반영한다.
        objectiveResult.color = objectiveCompleted
            ? AccentColor
            : FailureColor;

        // 통계 수치
        killsValue.text = kills + " / " + totalEnemies;
        detectionValue.text = detections + "회";
        stolenValue.text = stolen ? "확보 완료" : "미확보";
        healthValue.text = hp + " / " + armor;

        // 실패 화면에서는 통계 수치도 빨간색으로 통일한다.
        killsValue.color = resultColor;
        detectionValue.color = resultColor;
        healthValue.color = resultColor;

        // 자료 확보 여부 자체가 실패한 경우에는 빨간색을 유지한다.
        stolenValue.color = stolen ? resultColor : FailureColor;

        // 중앙 패널의 강조 요소
        sectionOutline.effectColor = resultColor;
        topAccent.color = resultColor;
        objectiveAccent.color = resultColor;
        statisticsLine.color = resultColor;

        headerText.color = resultColor;
        objectiveTitle.color = resultColor;
        statisticsTitle.color = resultColor;
    }

    private TextMeshProUGUI CreateStatRow(string label, float y)
    {
        CreateText(
            label + "_Label",
            label,
            23,
            SecondaryColor,
            TextAlignmentOptions.Left,
            new Vector2(0.09f, y),
            new Vector2(0.55f, y + 0.07f)
        );

        return CreateText(
            label + "_Value",
            "",
            24,
            AccentColor,
            TextAlignmentOptions.Right,
            new Vector2(0.55f, y),
            new Vector2(0.91f, y + 0.07f)
        );
    }

    private RectTransform CreatePanel(
        RectTransform root,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            "ResultCenter",
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline)
        );

        obj.transform.SetParent(root, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        obj.GetComponent<Image>().color = PanelColor;

        sectionOutline = obj.GetComponent<Outline>();
        sectionOutline.effectColor = AccentColor;
        sectionOutline.effectDistance = new Vector2(2, 2);

        GameObject top = new GameObject(
            "TopAccent",
            typeof(RectTransform),
            typeof(Image)
        );

        top.transform.SetParent(rect, false);

        RectTransform topRect = top.GetComponent<RectTransform>();

        Result.SetRect(
            topRect,
            new Vector2(0f, 0.985f),
            Vector2.one
        );

        topAccent = top.GetComponent<Image>();
        topAccent.color = AccentColor;

        return rect;
    }

    private TextMeshProUGUI CreateText(
        string name,
        string value,
        int size,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(section, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Truncate;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }

    private Image CreateImage(
        string name,
        Color color,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(section, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        Image image = obj.GetComponent<Image>();
        image.color = color;

        return image;
    }
}
