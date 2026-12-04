using System.Collections.Generic;
using GameAi;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴 배경 연출: 맵 설계도(벽 선)가 천천히 흐르며 맵마다 번갈아 보이고, 전술 격자·스캔선·비네트·모서리 꺾쇠를 깐다.
/// 맵 카드에 마우스를 올리면(Focus) 그 맵의 설계도와 분위기 색(ui_color)으로 바뀐다. 그림 파일 없이 코드로 만든다.
/// </summary>
public sealed class MenuBackdrop : MonoBehaviour
{
    const float CycleSeconds = 9f;
    const float FadeSeconds = 1.2f;
    const float BlueprintAlpha = 0.2f;

    readonly List<string> mapIds = new List<string>();
    readonly Dictionary<string, Texture2D> blueprints = new Dictionary<string, Texture2D>();
    RawImage front, back;
    Image scan;
    RawImage grid;
    readonly List<Image> brackets = new List<Image>();
    TextMeshProUGUI status;
    string statusPrefix = "";
    Color accent, targetAccent;
    int cycleIndex;
    string shownId;
    float cycleTimer, fade = 1f;
    string focusId;

    public static MenuBackdrop Create(RectTransform root, Color defaultAccent, IEnumerable<string> ids)
    {
        var go = new GameObject("Backdrop", typeof(RectTransform));
        go.transform.SetParent(root, false);
        go.transform.SetAsFirstSibling();
        Fill((RectTransform)go.transform);
        var backdrop = go.AddComponent<MenuBackdrop>();
        backdrop.Build(defaultAccent, ids);
        return backdrop;
    }

    // 맵 카드 호버: 그 맵을 바로 보여 주고 순환을 멈춘다. null이면 다시 순환
    public void Focus(string mapId)
    {
        focusId = mapId;
        if (mapId != null) Show(mapId);
    }

    // 아래쪽 상태 줄. 내용 뒤에 현지 시각을 붙여 1초마다 갱신한다
    public void SetStatus(TextMeshProUGUI text, string prefix)
    {
        status = text;
        statusPrefix = prefix;
    }

    void Build(Color defaultAccent, IEnumerable<string> ids)
    {
        accent = targetAccent = defaultAccent;
        foreach (string id in ids)
            if (!string.IsNullOrEmpty(id) && Blueprint(id) != null) mapIds.Add(id);

        grid = Layer("Grid", GridTexture());
        grid.color = new Color(1f, 1f, 1f, 0.05f);
        back = Layer("BlueprintBack", null);
        front = Layer("BlueprintFront", null);

        var scanObject = new GameObject("Scan", typeof(RectTransform), typeof(Image));
        scanObject.transform.SetParent(transform, false);
        scan = scanObject.GetComponent<Image>();
        scan.raycastTarget = false;
        var scanRect = (RectTransform)scanObject.transform;
        scanRect.anchorMin = new Vector2(0f, 0f);
        scanRect.anchorMax = new Vector2(1f, 0f);
        scanRect.sizeDelta = new Vector2(0f, 3f);

        RawImage vignette = Layer("Vignette", VignetteTexture());
        vignette.color = Color.white;

        // 모서리 꺾쇠(화면 네 귀퉁이의 ㄱ자 선)
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 anchor = new Vector2(corner % 2, corner / 2);
            Vector2 inward = new Vector2(anchor.x == 0 ? 1 : -1, anchor.y == 0 ? 1 : -1);
            brackets.Add(Bar(anchor, inward * 28f, new Vector2(70f, 2f), inward));
            brackets.Add(Bar(anchor, inward * 28f, new Vector2(2f, 70f), inward));
        }

        if (mapIds.Count > 0) Show(mapIds[0]);
        ApplyAccent();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        if (focusId == null && mapIds.Count > 1)
        {
            cycleTimer += dt;
            if (cycleTimer >= CycleSeconds)
            {
                cycleIndex = (cycleIndex + 1) % mapIds.Count;
                Show(mapIds[cycleIndex]);
            }
        }

        // 새 설계도가 서서히 떠오르고 이전 것은 사라진다
        fade = Mathf.Min(1f, fade + dt / FadeSeconds);
        front.color = WithAlpha(accent, BlueprintAlpha * fade);
        back.color = WithAlpha(accent, BlueprintAlpha * (1f - fade));

        // 설계도는 아주 천천히 흐르고 커졌다 작아진다
        float drift = Mathf.Sin(t * 0.05f) * 0.03f;
        float zoom = 0.88f + Mathf.Sin(t * 0.07f) * 0.04f;
        Rect uv = new Rect(0.5f - zoom / 2f + drift, 0.5f - zoom / 2f + drift * 0.6f, zoom, zoom);
        front.uvRect = uv;
        back.uvRect = uv;
        grid.uvRect = new Rect(t * 0.004f, t * 0.002f, Screen.width / 48f, Screen.height / 48f);

        // 스캔선: 아래에서 위로 6초마다 지나간다
        var scanRect = (RectTransform)scan.transform;
        float y = Mathf.Repeat(t / 6f, 1f);
        scanRect.anchorMin = new Vector2(0f, y);
        scanRect.anchorMax = new Vector2(1f, y);
        scan.color = WithAlpha(accent, 0.07f * Mathf.Sin(y * Mathf.PI));

        if (accent != targetAccent)
        {
            accent = Color.Lerp(accent, targetAccent, Mathf.Clamp01(dt * 4f));
            ApplyAccent();
        }

        if (status != null)
        {
            // 녹화 표시처럼 1초마다 깜빡인다(폰트에 없을 수 있는 기호 대신 글자)
            bool on = Mathf.Repeat(t, 1f) < 0.6f;
            string dot = "<color=#" + ColorUtility.ToHtmlStringRGB(on ? new Color(1f, 0.3f, 0.25f) : new Color(0.3f, 0.12f, 0.1f)) + ">REC</color>";
            string text = dot + "  " + statusPrefix + "  //  LOCAL " + System.DateTime.Now.ToString("HH:mm:ss");
            if (status.text != text) status.text = text;
        }
    }

    void Show(string mapId)
    {
        Texture2D texture = Blueprint(mapId);
        if (texture == null) return;
        cycleTimer = 0f;
        if (mapId == shownId) return;
        shownId = mapId;
        int index = mapIds.IndexOf(mapId);
        if (index >= 0) cycleIndex = index;
        back.texture = front.texture;
        front.texture = texture;
        fade = back.texture == null ? 1f : 0f;
        targetAccent = UiTheme.AccentFor(mapId);
    }

    void ApplyAccent()
    {
        foreach (Image bar in brackets) bar.color = WithAlpha(accent, 0.55f);
    }

    // 맵 격자를 설계도 그림으로: 벽은 진하게, 문·엄폐물은 중간, 실내 바닥은 아주 옅게, 야외는 비운다
    Texture2D Blueprint(string mapId)
    {
        if (blueprints.TryGetValue(mapId, out Texture2D cached)) return cached;
        MapData data = UiTheme.LoadMap(mapId);
        Texture2D texture = null;
        if (data != null && data.rows != null && data.rows.Length > 0)
        {
            int h = data.rows.Length, w = data.rows[0].Length;
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int row = 0; row < h; row++)
            {
                string line = data.rows[row];
                string floors = data.floor_rows != null && row < data.floor_rows.Length ? data.floor_rows[row] : null;
                for (int x = 0; x < w && x < line.Length; x++)
                {
                    float a;
                    switch (line[x])
                    {
                        case '#': a = Edge(data.rows, x, row) ? 1f : 0.12f; break;
                        case 'D': case 'W': a = 0.7f; break;
                        case 'c': case 'C': a = 0.38f; break;
                        default: a = floors != null && x < floors.Length && floors[x] == 'o' ? 0f : 0.07f; break;
                    }
                    pixels[(h - 1 - row) * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
        blueprints[mapId] = texture;
        return texture;
    }

    // 벽 칸 중 바닥과 닿은 겉면만 선으로 보이게 한다(두꺼운 벽 속은 비운다)
    static bool Edge(string[] rows, int x, int row)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int r = row + dy, c = x + dx;
                if (r < 0 || r >= rows.Length || c < 0 || c >= rows[r].Length) continue;
                if (rows[r][c] != '#') return true;
            }
        return false;
    }

    RawImage Layer(string name, Texture texture)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(transform, false);
        Fill((RectTransform)go.transform);
        var image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    Image Bar(Vector2 anchor, Vector2 offset, Vector2 size, Vector2 inward)
    {
        var go = new GameObject("Bracket", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(inward.x > 0 ? 0f : 1f, inward.y > 0 ? 0f : 1f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    static Texture2D GridTexture()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(x == 0 || y == 0 ? 255 : (x % 8 == 0 && y % 8 == 0 ? 160 : 0)));
        texture.SetPixels32(pixels);
        texture.Apply(false);
        return texture;
    }

    // 가장자리로 갈수록 어두워지는 원형 그림자
    static Texture2D VignetteTexture()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f) * 2f;
                float a = Mathf.SmoothStep(0f, 0.75f, Mathf.Clamp01((p.magnitude - 0.55f) / 0.9f));
                pixels[y * size + x] = new Color(0f, 0f, 0f, a);
            }
        texture.SetPixels32(pixels);
        texture.Apply(false);
        return texture;
    }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
