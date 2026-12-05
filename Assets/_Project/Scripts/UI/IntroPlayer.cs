using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameAi
{
    // 게임을 켜고 처음 메인 메뉴에 들어올 때 한 번 보이는 인트로. 그림이 서서히 바뀌며 아래 자막으로 이야기를 보인다.
    // 아무 키·클릭으로 건너뛴다. 그림이 하나도 없으면 아무것도 하지 않는다(메뉴로 바로)
    public sealed class IntroPlayer : MonoBehaviour
    {
        static bool played;

        IntroConfig config;
        Texture2D[] textures;
        CanvasGroup group;
        RawImage previous, current;
        TextMeshProUGUI caption;
        float time;
        int shown = -1;

        public static void PlayOnce(Transform parent, TMP_FontAsset font)
        {
            if (played) return;
            played = true;
            var config = ConfigLoader.Load<IntroConfig>("intro.json");
            // 그림이 없는 장면은 뺀다
            var slides = new List<IntroSlide>();
            var textures = new List<Texture2D>();
            foreach (IntroSlide slide in config.slides)
            {
                var texture = Resources.Load<Texture2D>("Intro/" + slide.image);
                if (texture == null)
                {
                    Debug.LogWarning("[Intro] 그림이 없어 장면을 건너뜁니다: " + slide.image);
                    continue;
                }
                slides.Add(slide);
                textures.Add(texture);
            }
            if (slides.Count == 0) return;
            config.slides = slides.ToArray();
            var go = new GameObject("Intro");
            go.transform.SetParent(parent, false);
            go.AddComponent<IntroPlayer>().Build(config, textures.ToArray(), font);
        }

        void Build(IntroConfig introConfig, Texture2D[] introTextures, TMP_FontAsset font)
        {
            config = introConfig;
            textures = introTextures;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // feature/map 메인 메뉴보다 위에 덮는다
            canvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // 인트로 중에는 아래 메뉴 버튼이 눌리지 않게 검은 바탕이 클릭을 받는다
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            Transform root = transform;

            Image black = UiRoot.CreateImage("Black", root, null);
            black.color = Color.black;
            black.raycastTarget = true;
            Widgets.Stretch(black.rectTransform);

            previous = CreatePicture("Previous", root);
            current = CreatePicture("Current", root);

            Image band = UiRoot.CreateImage("CaptionBand", root, null);
            band.color = new Color(0f, 0f, 0f, 0.6f);
            band.rectTransform.anchorMin = Vector2.zero;
            band.rectTransform.anchorMax = new Vector2(1f, 0f);
            band.rectTransform.pivot = new Vector2(0.5f, 0f);
            band.rectTransform.sizeDelta = new Vector2(0f, 150f);
            band.rectTransform.anchoredPosition = Vector2.zero;

            caption = CreateText("Caption", band.transform, font, 40f, TextAlignmentOptions.Center);
            Widgets.Stretch(caption.rectTransform);

            TextMeshProUGUI hint = CreateText("SkipHint", root, font, 22f, TextAlignmentOptions.TopRight);
            hint.text = "아무 키나 눌러 건너뛰기";
            hint.color = new Color(1f, 1f, 1f, 0.5f);
            Widgets.Place(hint.rectTransform, Vector2.one, Vector2.one, new Vector2(-40f, -30f), new Vector2(600f, 40f));
        }

        static RawImage CreatePicture(string name, Transform parent)
        {
            RectTransform rect = UiRoot.CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            // 화면 비율이 달라도 빈 곳 없이 채운다(넘치는 쪽은 잘림)
            var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            return image;
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
        {
            RectTransform rect = UiRoot.CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        void Update()
        {
            float total = config.slides.Length * config.slide_s;
            // 건너뛰기: 바로 마지막 사라짐으로
            if (Input.anyKeyDown && time < total) time = total;
            time += Time.unscaledDeltaTime;

            int index = config.SlideAt(time);
            if (index < config.slides.Length)
            {
                if (index != shown) Show(index);
                float local = time - index * config.slide_s;
                float fade = config.fade_s > 0f ? Mathf.Clamp01(local / config.fade_s) : 1f;
                current.color = new Color(1f, 1f, 1f, fade);
                caption.alpha = fade;
                // 장면마다 천천히 다가가는 느낌
                current.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, config.zoom, local / config.slide_s);
                return;
            }

            // 끝: 전체를 서서히 지우고 메뉴를 드러낸다
            float outT = config.fade_s > 0f ? (time - total) / config.fade_s : 1f;
            group.alpha = 1f - Mathf.Clamp01(outT);
            group.blocksRaycasts = false;
            if (outT >= 1f) Destroy(gameObject);
        }

        void Show(int index)
        {
            // 지난 그림을 뒤에 남겨 두고 새 그림을 그 위에 서서히 띄운다
            if (shown >= 0)
            {
                previous.texture = current.texture;
                previous.rectTransform.localScale = current.rectTransform.localScale;
                previous.GetComponent<AspectRatioFitter>().aspectRatio = current.GetComponent<AspectRatioFitter>().aspectRatio;
                previous.color = Color.white;
                previous.enabled = true;
            }
            Texture2D texture = textures[index];
            current.texture = texture;
            current.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
            current.enabled = true;
            caption.text = config.slides[index].text;
            shown = index;
        }
    }
}
