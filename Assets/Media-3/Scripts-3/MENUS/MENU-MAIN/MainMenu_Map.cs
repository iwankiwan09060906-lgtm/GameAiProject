
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>4개 작전의 카드 패널과 난이도 버튼을 담당한다.</summary>
public class MainMenu_Map : MenuUIBase
{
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

    [Header("효과음")]
    [SerializeField] private AudioClip mapSelectSound;

    private GameObject sectionObject;
    private bool initialized;

    public void Initialize(
        Transform canvasRoot,
        TMP_FontAsset font,
        TMP_FontAsset fallback,
        AudioSource source,
        AudioClip hover,
        float volume)
    {
        hudFont = font;
        koreanFallbackFont = fallback;
        audioSource = source;
        hoverSound = hover;
        soundVolume = volume;

        if (initialized) return;

        initialized = true;
        CreateMapSection(canvasRoot);
    }

    public void Show()
    {
        if (sectionObject != null)
            sectionObject.SetActive(true);
    }

    public void Hide()
    {
        if (sectionObject != null)
            sectionObject.SetActive(false);
    }

    private void CreateMapSection(Transform root)
    {
        sectionObject = new GameObject(
            "MapSelectionSection",
            typeof(RectTransform)
        );

        sectionObject.transform.SetParent(root, false);

        Stretch(sectionObject.GetComponent<RectTransform>());
        sectionObject.SetActive(false);

        RectTransform section = sectionObject.GetComponent<RectTransform>();

        CreateText(
            "MapTitle",
            "작전 선택",
            section,
            29,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.33f, 0.71f),
            new Vector2(0.92f, 0.77f)
        );

        // 맵 4개를 2열 2행의 카드 형태로 배치한다.
        float[] columnLefts = { 0.30f, 0.60f };
        float[] rowBottoms = { 0.10f, 0.43f };

        for (int i = 0; i < 4; i++)
        {
            int column = i % 2;
            int row = i / 2;

            CreateMapCard(
                section,
                i,
                columnLefts[column],
                rowBottoms[1 - row]
            );
        }
    }

    private void CreateMapCard(
        RectTransform parent,
        int index,
        float left,
        float bottom)
    {
        const float cardWidth = 0.28f;
        const float cardHeight = 0.195f;
        const float difficultyHeight = 0.055f;

        RectTransform card = CreatePanel(
            "MapCard_" + index,
            parent,
            innerPanelColor,
            new Vector2(left, bottom + difficultyHeight + 0.01f),
            new Vector2(
                left + cardWidth,
                bottom + difficultyHeight + 0.01f + cardHeight
            )
        );

        Image cardBackground = card.GetComponent<Image>();
        cardBackground.raycastTarget = false;

        Sprite sprite = GetArraySprite(mapImages, index);

        if (sprite != null)
        {
            CreateSpriteImage(
                "MapImage",
                card,
                sprite,
                new Vector2(0.025f, 0.30f),
                new Vector2(0.975f, 0.95f)
            );
        }

        CreateText(
            "MapNumber",
            "MAP 0" + (index + 1),
            card,
            13,
            outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.04f, 0.13f),
            new Vector2(0.96f, 0.30f)
        );

        CreateText(
            "MapName",
            GetMapName(index),
            card,
            16,
            normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.04f, 0.01f),
            new Vector2(0.96f, 0.16f)
        );

        // 난이도 버튼 3개를 동일한 너비와 간격으로 배치한다.
        string[] difficultyNames = { "쉬움", "보통", "어려움" };

        const float buttonGap = 0.006f;
        float buttonWidth = (cardWidth - buttonGap * 2f) / 3f;

        for (int i = 0; i < 3; i++)
        {
            float buttonLeft = left + i * (buttonWidth + buttonGap);
            float buttonRight = buttonLeft + buttonWidth;

            CreateDifficultyButton(
                parent,
                index,
                difficultyNames[i],
                i,
                new Vector2(buttonLeft, bottom),
                new Vector2(buttonRight, bottom + difficultyHeight)
            );
        }
    }

    private void CreateDifficultyButton(
        RectTransform parent,
        int mapIndex,
        string label,
        int difficulty,
        Vector2 min,
        Vector2 max)
    {
        GameObject obj = new GameObject(
            "Difficulty_" + label,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        obj.transform.SetParent(parent, false);

        SetRect(obj.GetComponent<RectTransform>(), min, max);

        Image image = obj.GetComponent<Image>();
        image.color = inactiveColor;

        Button button = obj.GetComponent<Button>();
        button.transition = Selectable.Transition.None;

        // 클릭하면 해당 맵과 난이도로 즉시 진행한다.
        button.onClick.AddListener(() =>
        {
            PlaySound(mapSelectSound);
            LoadMap(mapIndex, difficulty);
        });

        // 기존 마우스 호버 효과 유지
        AddHoverEffect(obj, image);

        CreateText(
            "DifficultyText",
            label,
            obj.transform,
            18,
            normalTextColor,
            TextAlignmentOptions.Center,
            Vector2.zero,
            Vector2.one
        );
    }

    private void LoadMap(int index, int difficulty)
    {
        if (mapSceneNames == null ||
            index < 0 ||
            index >= mapSceneNames.Length ||
            string.IsNullOrWhiteSpace(mapSceneNames[index]))
        {
            Debug.LogWarning(
                "맵 씬 이름이 설정되지 않았습니다. MainMenu_Map의 Map Scene Names를 확인하세요."
            );
            return;
        }

        Debug.Log(
            "맵 선택: " + GetMapName(index) +
            " / 난이도: " + GetDifficultyName(difficulty) +
            " (게임 난이도 적용 연동은 별도 확인 필요)"
        );

        SceneManager.LoadScene(mapSceneNames[index]);
    }

    private string GetDifficultyName(int value)
    {
        return value == 0 ? "쉬움" :
               value == 1 ? "보통" : "어려움";
    }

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
}
