
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 왼쪽 영역: 작전 결과, 지역, 임무, 난이도.
/// 성공이면 연두색, 실패이면 빨간색으로 강조한다.
/// </summary>
public sealed class Result_L : MonoBehaviour
{
    private static readonly Color PanelColor =
        new Color32(23, 29, 36, 245);

    private static Color AccentColor => UiTheme.Accent;

    private static readonly Color FailureColor =
        new Color32(198, 76, 82, 255);

    private static readonly Color SecondaryColor =
        new Color32(155, 169, 177, 255);

    private RectTransform section;
    private TMP_FontAsset hudFont;

    private Outline sectionOutline;
    private Image topAccent;
    private Image resultDivider;

    private TextMeshProUGUI headerText;
    private TextMeshProUGUI resultTitle;
    private TextMeshProUGUI infoTitle;

    private TextMeshProUGUI mapValue;
    private TextMeshProUGUI missionValue;
    private TextMeshProUGUI difficultyValue;
    private TextMeshProUGUI scoreText;

    public void Build(RectTransform root, TMP_FontAsset font)
    {
        hudFont = font;

        section = CreatePanel(
            "ResultLeft",
            root,
            new Vector2(0.045f, 0.09f),
            new Vector2(0.30f, 0.77f)
        );

        headerText = CreateText(
            "Header",
            "작전 결과",
            32,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.98f)
        );

        resultTitle = CreateText(
            "OperationResultTitle",
            "작전 완수",
            46,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.75f),
            new Vector2(0.95f, 0.86f)
        );

        // 등급과 점수(성공했을 때만)
        scoreText = CreateText(
            "ScoreText",
            "",
            34,
            AccentColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.655f),
            new Vector2(0.95f, 0.75f)
        );

        resultDivider = CreateLine(
            new Vector2(0.12f, 0.64f),
            new Vector2(0.88f, 0.645f)
        );

        infoTitle = CreateText(
            "OperationInfoTitle",
            "작전 정보",
            28,
            AccentColor,
            TextAlignmentOptions.Left,
            new Vector2(0.09f, 0.51f),
            new Vector2(0.91f, 0.60f)
        );

        mapValue = CreateInfoRow("지역", 0.39f);
        missionValue = CreateInfoRow("임무", 0.27f);
        difficultyValue = CreateInfoRow("난이도", 0.15f);
    }

    public void SetData(
        string mapName,
        string missionType,
        string difficulty,
        bool success,
        int score = 0,
        string grade = "")
    {
        if (resultTitle == null)
            return;

        scoreText.gameObject.SetActive(success && !string.IsNullOrEmpty(grade));
        scoreText.text = "<size=150%>" + grade + "</size>   " + score.ToString("N0") + "점";
        scoreText.color = success ? AccentColor : FailureColor;

        Color resultColor = success ? AccentColor : FailureColor;

        resultTitle.text = success ? "작전 완수" : "작전 실패";
        resultTitle.color = resultColor;

        // 지역·임무·난이도 값도 결과 색상에 맞춘다.
        mapValue.text = mapName;
        missionValue.text = GetMissionName(missionType);
        difficultyValue.text = difficulty;

        mapValue.color = resultColor;
        missionValue.color = resultColor;
        difficultyValue.color = resultColor;

        // 패널 테두리와 모든 강조 요소
        sectionOutline.effectColor = resultColor;
        topAccent.color = resultColor;
        resultDivider.color = resultColor;

        headerText.color = resultColor;
        infoTitle.color = resultColor;
    }

    private string GetMissionName(string type)
    {
        switch (type)
        {
            case "steal":
                return "자료 확보";

            case "steal_exit":
                return "자료 확보 후 탈출";

            case "bomb":
                return "폭탄 해체";

            case "clear":
            case "eliminate":
            default:
                return "적 소탕";
        }
    }

    private TextMeshProUGUI CreateInfoRow(string label, float y)
    {
        CreateText(
            label + "_Label",
            label,
            25,
            SecondaryColor,
            TextAlignmentOptions.Left,
            new Vector2(0.09f, y),
            new Vector2(0.39f, y + 0.075f)
        );

        return CreateText(
            label + "_Value",
            "",
            25,
            AccentColor,
            TextAlignmentOptions.Right,
            new Vector2(0.40f, y),
            new Vector2(0.91f, y + 0.075f)
        );
    }

    private RectTransform CreatePanel(
        string name,
        RectTransform parent,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Outline)
        );

        obj.transform.SetParent(parent, false);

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

    private Image CreateLine(Vector2 min, Vector2 max)
    {
        GameObject obj = new GameObject(
            "AccentLine",
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(section, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Result.SetRect(rect, min, max);

        Image image = obj.GetComponent<Image>();
        image.color = AccentColor;

        return image;
    }
}
