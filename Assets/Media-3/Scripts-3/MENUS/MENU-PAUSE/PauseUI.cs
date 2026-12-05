
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Events;
using GameAi;

public class PauseUI : MonoBehaviour
{
    [Header("폰트 설정")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("무기 정보")]
    [SerializeField] private Sprite[] weaponImages = new Sprite[3];

    [Header("기본 조작")]
    [SerializeField]
    private string[] controlActions =
    {
        "이동",
        "조준",
        "사격",
        "재장전",
        "상호작용",
        "일시 정지"
    };

    [SerializeField]
    private string[] controlKeys =
    {
        "W / A / S / D",
        "마우스 커서",
        "마우스 좌클릭",
        "R",
        "Space",
        "ESC"
    };

    [Header("추가 조작")]
    [SerializeField]
    private string[] extraControlActions =
    {
        "달리기",
        "앉기",
        "무기 변경",
        "연막탄",
        "야간 투시경",
        "근접 제압"
    };

    [SerializeField]
    private string[] extraControlKeys =
    {
        "Left Shift",
        "Left Ctrl",
        "1 / 2 / 3",
        "G",
        "N",
        "F"
    };

    [Header("효과음")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.7f;

    [Header("기능 연결")]
    [SerializeField] private UnityEvent onResumeRequested = new UnityEvent();
    [SerializeField] private UnityEvent onRedeployRequested = new UnityEvent();
    [SerializeField] private UnityEvent onStopOperationRequested = new UnityEvent();

    // 게임 연결부(MapUiBridge)가 코드로 기능을 잇는 통로
    public UnityEvent OnResumeRequested => onResumeRequested;
    public UnityEvent OnRedeployRequested => onRedeployRequested;
    public UnityEvent OnStopOperationRequested => onStopOperationRequested;
    public bool IsOpen => pauseRoot != null && pauseRoot.activeSelf;

    [SerializeField] private UnityEvent<float> onMasterVolumeChanged = new UnityEvent<float>();
    [SerializeField] private UnityEvent<float> onBgmVolumeChanged = new UnityEvent<float>();
    [SerializeField] private UnityEvent<float> onSfxVolumeChanged = new UnityEvent<float>();

    internal readonly Color panelColor =
        new Color32(23, 29, 36, 245);

    // 맵 분위기 강조색(맵 JSON ui_color)
    internal Color outlineColor => UiTheme.Accent;

    internal readonly Color inactiveColor =
        new Color32(65, 77, 88, 255);

    internal readonly Color hoverColor =
        new Color32(38, 52, 62, 255);

    internal readonly Color normalTextColor =
        new Color32(235, 239, 235, 255);

    internal TMP_FontAsset HudFont
    {
        get { return hudFont; }
    }

    private Canvas pauseCanvas;
    private GameObject pauseRoot;
    private AudioSource audioSource;

    private GameManager gameManager;
    private PauseUI_C equipmentPanel;

    // 음량 설정 변경 여부
    private bool audioSettingsDirty;

    private readonly Dictionary<Transform, Coroutine> scaleCoroutines =
        new Dictionary<Transform, Coroutine>();

    private void Start()
    {
        CreateAudioSource();
        CreateCanvas();
        CreateEventSystem();
        BuildPauseUI();

        SetOpen(false);
    }

    public void SetOpen(bool open)
    {
        // 설정 화면을 닫을 때 변경된 음량 설정 저장
        if (!open)
        {
            SaveAudioSettings();
        }

        if (open && equipmentPanel != null)
        {
            equipmentPanel.Refresh();
        }

        if (pauseRoot != null)
            pauseRoot.SetActive(open);
    }

    private void CreateAudioSource()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.volume = soundVolume;
    }

    internal void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            float sfxVolume = GameSession.Settings.sfx;

            audioSource.PlayOneShot(
                clip,
                soundVolume * Mathf.Clamp01(sfxVolume)
            );
        }
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject(
            "PauseCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        canvasObject.transform.SetParent(transform, false);

        pauseCanvas = canvasObject.GetComponent<Canvas>();
        pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        pauseCanvas.overrideSorting = true;
        pauseCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void CreateEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        new GameObject(
            "PauseEventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule)
        );
    }

    private void BuildPauseUI()
    {
        pauseRoot = new GameObject(
            "PauseRoot",
            typeof(RectTransform)
        );

        pauseRoot.transform.SetParent(pauseCanvas.transform, false);

        RectTransform root = pauseRoot.GetComponent<RectTransform>();
        Stretch(root);

        Image dimmer = CreateImage(
            "BackgroundDimmer",
            root,
            new Color(0f, 0f, 0f, 0.78f),
            Vector2.zero,
            Vector2.one
        );

        dimmer.raycastTarget = true;

        CreateText(
            "PauseTitle", "작전 일시 정지", root, 48,
            outlineColor, TextAlignmentOptions.Center,
            new Vector2(0.25f, 0.85f),
            new Vector2(0.75f, 0.96f)
        );

        CreateText(
            "PauseSubtitle", "작전 대기 중", root, 19,
            normalTextColor, TextAlignmentOptions.Center,
            new Vector2(0.25f, 0.81f),
            new Vector2(0.75f, 0.86f)
        );

        CreateImage(
            "TitleLine", root, outlineColor,
            new Vector2(0.07f, 0.795f),
            new Vector2(0.93f, 0.800f)
        );

        pauseRoot.AddComponent<PauseUI_L>().Initialize(this, root);

        equipmentPanel = pauseRoot.AddComponent<PauseUI_C>();
        equipmentPanel.Initialize(this, root);

        pauseRoot.AddComponent<PauseUI_R>().Initialize(this, root);
    }

    internal void CreateMenuButton(
        string objectName,
        string label,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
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

        Image image = buttonObject.GetComponent<Image>();
        image.color = inactiveColor;

        Outline outline = AddOutline(buttonObject, inactiveColor);

        Button button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);

        AddHoverEffect(buttonObject, image, outline);

        CreateText(
            "Label", label, buttonObject.transform, 29,
            normalTextColor, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one
        );
    }

    internal RectTransform CreateSection(
        string objectName,
        RectTransform parent,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);

        obj.GetComponent<Image>().color = panelColor;
        AddOutline(obj, outlineColor);

        return rect;
    }

    internal Image CreateImage(
        string objectName,
        Transform parent,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);

        Image image = obj.GetComponent<Image>();
        image.color = color;

        return image;
    }

    internal TextMeshProUGUI CreateText(
        string objectName,
        string content,
        Transform parent,
        int fontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();

        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12;
        text.fontSizeMax = fontSize;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;

        if (hudFont != null)
            text.font = hudFont;

        return text;
    }

    internal Outline AddOutline(GameObject target, Color initialColor)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = initialColor;
        outline.effectDistance = new Vector2(3f, 3f);
        outline.useGraphicAlpha = false;
        return outline;
    }

    private void AddHoverEffect(
        GameObject target,
        Image targetImage,
        Outline targetOutline)
    {
        EventTrigger trigger = target.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry();
        enter.eventID = EventTriggerType.PointerEnter;

        enter.callback.AddListener(data =>
        {
            targetImage.color = hoverColor;
            targetOutline.effectColor = outlineColor;
            PlayScaleEffect(target.transform, 1.045f);
            PlaySound(hoverSound);
        });

        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;

        exit.callback.AddListener(data =>
        {
            targetImage.color = inactiveColor;
            targetOutline.effectColor = inactiveColor;
            PlayScaleEffect(target.transform, 1f);
        });

        trigger.triggers.Add(exit);
    }

    private void PlayScaleEffect(Transform target, float targetScale)
    {
        if (target == null)
            return;

        if (scaleCoroutines.TryGetValue(target, out Coroutine running))
        {
            if (running != null)
                StopCoroutine(running);

            scaleCoroutines.Remove(target);
        }

        scaleCoroutines[target] =
            StartCoroutine(ScaleEffect(target, targetScale));
    }

    private IEnumerator ScaleEffect(Transform target, float targetScale)
    {
        Vector3 startScale = target.localScale;
        Vector3 endScale = Vector3.one * targetScale;

        float elapsed = 0f;
        const float duration = 0.12f;

        while (elapsed < duration)
        {
            if (target == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;

            target.localScale = Vector3.Lerp(
                startScale,
                endScale,
                elapsed / duration
            );

            yield return null;
        }

        if (target != null)
            target.localScale = endScale;

        scaleCoroutines.Remove(target);
    }

    internal string GetArrayText(
        string[] source,
        int index,
        string fallback)
    {
        if (source != null &&
            index >= 0 &&
            index < source.Length &&
            !string.IsNullOrWhiteSpace(source[index]))
        {
            return source[index];
        }

        return fallback;
    }

    internal Sprite GetWeaponImage(int index)
    {
        if (weaponImages != null &&
            index >= 0 &&
            index < weaponImages.Length &&
            weaponImages[index] != null)
        {
            return weaponImages[index];
        }

        // 인스펙터에 비어 있으면 무기 HUD 아이콘을 실제 무기 순서대로 쓴다
        WeaponSlot slot = GetWeaponSlot(index);
        if (slot == null || slot.Def == null)
            return null;

        if (weaponHud == null)
            weaponHud = FindFirstObjectByType<WeaponHUDPreview>();

        if (weaponHud != null)
            return weaponHud.IconFor(slot.Def.id);

        return gameManager != null ? gameManager.GetSprite("weapon_" + slot.Def.id) : null;
    }

    private WeaponHUDPreview weaponHud;

    private WeaponSlot GetWeaponSlot(int index)
    {
        if (index < 0)
            return null;

        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        if (gameManager == null || gameManager.Weapons == null)
            return null;

        WeaponInventory inventory = gameManager.Weapons.Inventory;

        if (inventory == null || index >= inventory.Count)
            return null;

        return inventory.Get(index);
    }

    internal string GetWeaponName(int index)
    {
        WeaponSlot slot = GetWeaponSlot(index);

        if (slot == null || slot.Def == null)
            return "무기 정보 없음";

        if (!string.IsNullOrWhiteSpace(slot.Def.display_name))
            return slot.Def.display_name;

        return slot.Def.id;
    }

    internal string GetWeaponAmmo(int index)
    {
        WeaponSlot slot = GetWeaponSlot(index);

        if (slot == null || slot.Def == null)
            return "탄창: --\n예비 탄약: --";

        return
            $"탄창: {slot.Mag}/{slot.Def.mag_size}\n" +
            $"예비 탄약: {slot.Reserve}";
    }

    // 기본 조작 목록
    internal int ControlCount
    {
        get
        {
            return Mathf.Min(
                controlActions != null ? controlActions.Length : 0,
                controlKeys != null ? controlKeys.Length : 0
            );
        }
    }

    internal string GetControlAction(int index)
    {
        return GetArrayText(controlActions, index, "");
    }

    internal string GetControlKey(int index)
    {
        return GetArrayText(controlKeys, index, "");
    }

    // 추가 조작 목록
    internal int ExtraControlCount
    {
        get
        {
            return Mathf.Min(
                extraControlActions != null ? extraControlActions.Length : 0,
                extraControlKeys != null ? extraControlKeys.Length : 0
            );
        }
    }

    internal string GetExtraControlAction(int index)
    {
        return GetArrayText(extraControlActions, index, "");
    }

    internal string GetExtraControlKey(int index)
    {
        return GetArrayText(extraControlKeys, index, "");
    }

    internal void ResumeRequested()
    {
        PlaySound(clickSound);
        onResumeRequested?.Invoke();
    }

    internal void RedeployRequested()
    {
        PlaySound(clickSound);
        onRedeployRequested?.Invoke();
    }

    internal void StopOperationRequested()
    {
        PlaySound(clickSound);
        onStopOperationRequested?.Invoke();
    }

    internal void QuitRequested()
    {
        PlaySound(clickSound);

#if UNITY_EDITOR
        Debug.Log("게임 종료 요청 - Unity 에디터에서는 종료되지 않음");
#else
        Application.Quit();
#endif
    }

    // 전체 음량 변경
    internal void MasterVolumeChanged(float value)
    {
        GameSession.Settings.master = Mathf.Clamp01(value);

        ApplyAudioVolumes();
        audioSettingsDirty = true;

        onMasterVolumeChanged?.Invoke(value);
    }

    // 배경 음악 변경
    internal void BgmVolumeChanged(float value)
    {
        GameSession.Settings.bgm = Mathf.Clamp01(value);

        ApplyAudioVolumes();
        audioSettingsDirty = true;

        onBgmVolumeChanged?.Invoke(value);
    }

    // 효과음 변경
    internal void SfxVolumeChanged(float value)
    {
        GameSession.Settings.sfx = Mathf.Clamp01(value);

        ApplyAudioVolumes();
        audioSettingsDirty = true;

        onSfxVolumeChanged?.Invoke(value);
    }

    // 기존 GameManager의 AudioManager에 설정 적용
    private void ApplyAudioVolumes()
    {
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        if (gameManager != null && gameManager.Audio != null)
        {
            gameManager.Audio.ApplyVolumes();
        }
    }

    // 변경된 음량 설정 저장
    private void SaveAudioSettings()
    {
        if (!audioSettingsDirty)
            return;

        if (GameSession.Save())
        {
            audioSettingsDirty = false;
        }
        else
        {
            Debug.LogWarning("음량 설정 저장에 실패했습니다.");
        }
    }

    // 화면 전환 등으로 PauseUI가 제거될 때도 저장
    private void OnDestroy()
    {
        SaveAudioSettings();
    }

    internal RectTransform CreateRect(
        string objectName,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);

        return rect;
    }

    internal void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void Stretch(RectTransform rect)
    {
        SetRect(rect, Vector2.zero, Vector2.one);
    }
}
