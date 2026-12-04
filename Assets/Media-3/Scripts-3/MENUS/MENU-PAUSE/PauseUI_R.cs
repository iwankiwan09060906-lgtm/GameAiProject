
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Events;
using GameAi;

public class PauseUI_R : MonoBehaviour
{
    private PauseUI owner;

    internal void Initialize(PauseUI pauseUI, RectTransform root)
    {
        owner = pauseUI;
        Build(root);
    }

    private void Build(RectTransform root)
    {
        RectTransform section = owner.CreateSection(
            "SettingsSection",
            root,
            new Vector2(0.635f, 0.08f),
            new Vector2(0.925f, 0.76f)
        );

        owner.CreateText(
            "SettingsTitle",
            "설정",
            section,
            32,
            owner.outlineColor,
            TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.87f),
            new Vector2(0.95f, 0.98f)
        );

        owner.CreateText(
            "VolumeTitle",
            "음량 설정",
            section,
            21,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, 0.82f),
            new Vector2(0.92f, 0.91f)
        );

        // 전체 음량: 효과음 미리 듣기
        CreateVolumeRow(
            section,
            "전체 음량",
            0.73f, 0.81f,
            0.69f, 0.73f,
            GameSession.Settings.master,
            owner.MasterVolumeChanged,
            false
        );

        // 배경 음악: BGM 미리 듣기
        CreateVolumeRow(
            section,
            "배경 음악",
            0.61f, 0.69f,
            0.57f, 0.61f,
            GameSession.Settings.bgm,
            owner.BgmVolumeChanged,
            true
        );

        // 효과음: 효과음 미리 듣기
        CreateVolumeRow(
            section,
            "효과음",
            0.49f, 0.57f,
            0.45f, 0.49f,
            GameSession.Settings.sfx,
            owner.SfxVolumeChanged,
            false
        );

        // 기본 조작 제목
        owner.CreateText(
            "BasicControlTitle",
            "기본 조작",
            section,
            20,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, 0.36f),
            new Vector2(0.92f, 0.42f)
        );

        // 기본 조작 목록
        CreateControlList(
            section,
            false,
            0.365f,
            0.255f
        );

        // 중앙 구분선
        owner.CreateImage(
            "ControlDivider",
            section,
            owner.inactiveColor,
            new Vector2(0.08f, 0.205f),
            new Vector2(0.92f, 0.209f)
        );

        // 추가 조작 제목
        owner.CreateText(
            "ExtraControlTitle",
            "추가 조작",
            section,
            20,
            owner.outlineColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, 0.15f),
            new Vector2(0.92f, 0.20f)
        );

        // 추가 조작 목록
        CreateControlList(
            section,
            true,
            0.145f,
            0.025f
        );
    }

    private void CreateVolumeRow(
        RectTransform parent,
        string label,
        float labelBottom,
        float labelTop,
        float sliderBottom,
        float sliderTop,
        float initialValue,
        UnityAction<float> volumeAction,
        bool isBgmPreview)
    {
        owner.CreateText(
            label + "_Label",
            label,
            parent,
            17,
            owner.normalTextColor,
            TextAlignmentOptions.Left,
            new Vector2(0.08f, labelBottom),
            new Vector2(0.65f, labelTop)
        );

        int initialPercent = Mathf.RoundToInt(
            Mathf.Clamp01(initialValue) * 100f
        );

        TextMeshProUGUI valueText = owner.CreateText(
            label + "_Value",
            initialPercent + "%",
            parent,
            16,
            owner.outlineColor,
            TextAlignmentOptions.Right,
            new Vector2(0.70f, labelBottom),
            new Vector2(0.92f, labelTop)
        );

        GameObject sliderObject = new GameObject(
            label + "_Slider",
            typeof(RectTransform),
            typeof(Slider)
        );

        sliderObject.transform.SetParent(parent, false);

        RectTransform sliderRect =
            sliderObject.GetComponent<RectTransform>();

        owner.SetRect(
            sliderRect,
            new Vector2(0.08f, sliderBottom),
            new Vector2(0.92f, sliderTop)
        );

        owner.CreateImage(
            "Background",
            sliderObject.transform,
            owner.inactiveColor,
            Vector2.zero,
            Vector2.one
        );

        RectTransform fillArea = owner.CreateRect(
            "FillArea",
            sliderObject.transform,
            Vector2.zero,
            Vector2.one
        );

        fillArea.offsetMin = new Vector2(5f, 2f);
        fillArea.offsetMax = new Vector2(-5f, -2f);

        Image fillImage = owner.CreateImage(
            "Fill",
            fillArea,
            owner.outlineColor,
            Vector2.zero,
            Vector2.one
        );

        RectTransform handleArea = owner.CreateRect(
            "HandleSlideArea",
            sliderObject.transform,
            Vector2.zero,
            Vector2.one
        );

        handleArea.offsetMin = new Vector2(5f, 0f);
        handleArea.offsetMax = new Vector2(-5f, 0f);

        Image handleImage = owner.CreateImage(
            "Handle",
            handleArea,
            owner.normalTextColor,
            Vector2.zero,
            Vector2.one
        );

        RectTransform handleRect =
            handleImage.GetComponent<RectTransform>();

        handleRect.sizeDelta = new Vector2(14f, 0f);

        Slider slider = sliderObject.GetComponent<Slider>();

        slider.fillRect = fillImage.rectTransform;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.direction = Slider.Direction.LeftToRight;

        // 저장된 값으로 초기화
        slider.value = initialPercent;

        // 슬라이더를 누를 때 미리 듣기를 한 번만 시작
        EventTrigger trigger = sliderObject.AddComponent<EventTrigger>();

        EventTrigger.Entry pointerDown = new EventTrigger.Entry();
        pointerDown.eventID = EventTriggerType.PointerDown;

        pointerDown.callback.AddListener(data =>
        {
            owner.StartVolumePreview(isBgmPreview);
        });

        trigger.triggers.Add(pointerDown);

        // 드래그 중에는 음량만 실시간 변경
        slider.onValueChanged.AddListener(value =>
        {
            valueText.text = Mathf.RoundToInt(value) + "%";

            float volume = value / 100f;

            volumeAction?.Invoke(volume);
            owner.UpdateVolumePreviewVolume();
        });
    }

    private void CreateControlList(
        RectTransform parent,
        bool extra,
        float startTop,
        float endBottom)
    {
        int count = extra
            ? owner.ExtraControlCount
            : owner.ControlCount;

        const int rowsPerColumn = 3;

        float totalHeight = startTop - endBottom;
        float rowHeight = totalHeight / rowsPerColumn;

        for (int i = 0; i < count; i++)
        {
            int column = i / rowsPerColumn;
            int row = i % rowsPerColumn;

            float columnMin = column == 0 ? 0.08f : 0.53f;
            float columnMax = column == 0 ? 0.48f : 0.92f;

            float top = startTop - (row * rowHeight);
            float bottom = top - rowHeight;

            string action = extra
                ? owner.GetExtraControlAction(i)
                : owner.GetControlAction(i);

            string key = extra
                ? owner.GetExtraControlKey(i)
                : owner.GetControlKey(i);

            string prefix = extra
                ? "ExtraControl_"
                : "BasicControl_";

            // 조작 이름: 왼쪽
            owner.CreateText(
                prefix + "Action_" + i,
                action,
                parent,
                14,
                owner.normalTextColor,
                TextAlignmentOptions.Left,
                new Vector2(columnMin, bottom),
                new Vector2(
                    columnMin + (columnMax - columnMin) * 0.55f,
                    top
                )
            );

            // 조작 키: 오른쪽
            owner.CreateText(
                prefix + "Key_" + i,
                key,
                parent,
                13,
                owner.outlineColor,
                TextAlignmentOptions.Right,
                new Vector2(
                    columnMin + (columnMax - columnMin) * 0.55f,
                    bottom
                ),
                new Vector2(columnMax, top)
            );
        }
    }
}
