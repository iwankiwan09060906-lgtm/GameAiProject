using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 메인 메뉴의 세 화면 스크립트가 함께 사용하는 UI 공통 기능.
/// 게임 진행이나 팀장 MVP의 GameManager에는 관여하지 않는다.
/// </summary>
public abstract class MenuUIBase : MonoBehaviour
{
    protected TMP_FontAsset hudFont;
    protected TMP_FontAsset koreanFallbackFont;
    protected AudioSource audioSource;
    protected AudioClip hoverSound;
    protected float soundVolume = 0.7f;

    protected readonly Color panelColor = new Color32(23, 29, 36, 245);
    protected readonly Color outlineColor = new Color32(164, 214, 164, 255);
    protected readonly Color inactiveColor = new Color32(65, 77, 88, 255);
    protected readonly Color hoverColor = new Color32(38, 52, 62, 255);
    protected readonly Color normalTextColor = new Color32(235, 239, 235, 255);
    protected readonly Color subTextColor = new Color32(165, 178, 185, 255);
    protected readonly Color innerPanelColor = new Color32(30, 39, 47, 255);

    private readonly Dictionary<Transform, Coroutine> scaleCoroutines = new Dictionary<Transform, Coroutine>();

    protected void PlaySound(AudioClip clip)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip, soundVolume);
    }


    protected void AddHoverEffect(
        GameObject target,
        Image background)
    {
        if (target == null || background == null)
            return;

        EventTrigger trigger =
            target.GetComponent<EventTrigger>();

        if (trigger == null)
            trigger = target.AddComponent<EventTrigger>();

        trigger.triggers = new List<EventTrigger.Entry>();

        // 연두색 테두리 추가
        Outline outline = target.GetComponent<Outline>();

        if (outline == null)
            outline = target.AddComponent<Outline>();

        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(2f, 2f);
        outline.enabled = false;

        // 호버 전 배경색 저장
        Color originalColor = background.color;

        // 마우스를 올렸을 때
        EventTrigger.Entry enter =
            new EventTrigger.Entry();

        enter.eventID = EventTriggerType.PointerEnter;

        enter.callback.AddListener((data) =>
        {
            background.color = hoverColor;

            // 연두색 테두리 표시
            outline.enabled = true;

            PlaySound(hoverSound);
            StartScaleAnimation(target.transform, 1.025f);
        });

        trigger.triggers.Add(enter);

        // 마우스를 뗐을 때
        EventTrigger.Entry exit =
            new EventTrigger.Entry();

        exit.eventID = EventTriggerType.PointerExit;

        exit.callback.AddListener((data) =>
        {
            // 원래 배경색으로 복구
            background.color = originalColor;

            // 테두리 숨김
            outline.enabled = false;

            StartScaleAnimation(target.transform, 1f);
        });

        trigger.triggers.Add(exit);
    }


    protected void StartScaleAnimation(
            Transform target,
            float targetScale)
    {
        if (target == null)
            return;

        if (scaleCoroutines.TryGetValue(
            target,
            out Coroutine runningCoroutine))
        {
            if (runningCoroutine != null)
                StopCoroutine(runningCoroutine);
        }

        scaleCoroutines[target] =
            StartCoroutine(
                ScaleAnimation(target, targetScale)
            );
    }

    protected IEnumerator ScaleAnimation(
            Transform target,
            float targetScale)
    {
        if (target == null)
            yield break;

        Vector3 startScale = target.localScale;
        Vector3 endScale = Vector3.one * targetScale;

        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (target == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            target.localScale =
                Vector3.Lerp(startScale, endScale, t);

            yield return null;
        }

        if (target != null)
            target.localScale = endScale;

        scaleCoroutines.Remove(target);
    }

    protected string GetArrayString(
            string[] array,
            int index,
            string fallback)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length ||
            string.IsNullOrEmpty(array[index]))
        {
            return fallback;
        }

        return array[index];
    }

    protected Sprite GetArraySprite(
            Sprite[] array,
            int index)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length)
        {
            return null;
        }

        return array[index];
    }

    protected int GetArrayInt(
            int[] array,
            int index)
    {
        if (array == null ||
            index < 0 ||
            index >= array.Length)
        {
            return 0;
        }

        return array[index];
    }

    protected RectTransform CreatePanel(
            string objectName,
            Transform parent,
            Color color,
            Vector2? anchorMin = null,
            Vector2? anchorMax = null)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        if (anchorMin.HasValue && anchorMax.HasValue)
        {
            SetRect(
                rect,
                anchorMin.Value,
                anchorMax.Value
            );
        }

        Image image =
            obj.GetComponent<Image>();

        image.color = color;
        image.raycastTarget = false;

        return rect;
    }

    protected Image CreateSpriteImage(
            string objectName,
            Transform parent,
            Sprite sprite,
            Vector2 anchorMin,
            Vector2 anchorMax)
    {
        if (sprite == null)
            return null;

        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        Image image =
            obj.GetComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    protected void CreateText(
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

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        SetRect(rect, anchorMin, anchorMax);

        TextMeshProUGUI text =
            obj.GetComponent<TextMeshProUGUI>();

        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;

        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = fontSize;

        text.enableWordWrapping = true;
        text.raycastTarget = false;

        if (hudFont != null)
            text.font = hudFont;
        else if (koreanFallbackFont != null)
            text.font = koreanFallbackFont;

        if (text.font != null && koreanFallbackFont != null &&
            text.font != koreanFallbackFont &&
            !text.font.fallbackFontAssetTable.Contains(koreanFallbackFont))
        {
            text.font.fallbackFontAssetTable.Add(koreanFallbackFont);
        }
    }

    protected void SetRect(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    protected void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

}
