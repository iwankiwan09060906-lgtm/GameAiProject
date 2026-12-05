using System.Collections.Generic;
using GameAi;
using UnityEngine;

/// <summary>
/// UI 강조색과 맵 정보. 맵 JSON의 ui_color(맵 분위기)를 읽고, 없으면 기본 연두색을 쓴다.
/// HUD·일시정지·결과는 지금 플레이 중인 맵(SceneFlow.SelectedMapId)의 색을, 메인 메뉴 맵 카드는 맵마다의 색을 쓴다.
/// </summary>
public static class UiTheme
{
    public static readonly Color DefaultAccent = new Color32(164, 214, 164, 255);

    // 게임 HUD(스텔스·체력·무기·대화) 확대 배율. 기준 해상도를 줄여 같은 화면에서 크게 보이게 한다(미니맵·미션 패널은 1배)
    public const float HudScale = 1.35f;
    public static Vector2 HudReference { get { return new Vector2(1920f, 1080f) / HudScale; } }

    static readonly Dictionary<Sprite, Sprite> trimmed = new Dictionary<Sprite, Sprite>();

    // 512칸 아이콘의 투명 여백을 잘라 낸 스프라이트. Tight 메시 꼭짓점으로 범위를 구하므로 텍스처 읽기 권한이 필요 없다
    public static Sprite Trim(Sprite source)
    {
        if (source == null) return null;
        if (trimmed.TryGetValue(source, out Sprite cached)) return cached;
        Vector2[] vertices = source.vertices;
        if (vertices.Length == 0) return source;
        Vector2 min = vertices[0], max = vertices[0];
        foreach (Vector2 v in vertices) { min = Vector2.Min(min, v); max = Vector2.Max(max, v); }
        float ppu = source.pixelsPerUnit;
        Vector2 origin = source.rect.position + source.pivot;
        Rect full = source.rect;
        Rect rect = Rect.MinMaxRect(
            Mathf.Max(full.xMin, Mathf.Floor(origin.x + min.x * ppu)), Mathf.Max(full.yMin, Mathf.Floor(origin.y + min.y * ppu)),
            Mathf.Min(full.xMax, Mathf.Ceil(origin.x + max.x * ppu)), Mathf.Min(full.yMax, Mathf.Ceil(origin.y + max.y * ppu)));
        Sprite result = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        trimmed[source] = result;
        return result;
    }

    static readonly Dictionary<string, MapData> maps = new Dictionary<string, MapData>();
    static readonly Dictionary<string, Color> accents = new Dictionary<string, Color>();

    // 지금 맵의 강조색. 매 프레임 불려도 되도록 맵마다 한 번만 읽는다
    public static Color Accent { get { return AccentFor(SceneFlow.SelectedMapId); } }

    public static Color AccentFor(string mapId)
    {
        if (string.IsNullOrEmpty(mapId)) return DefaultAccent;
        if (accents.TryGetValue(mapId, out Color cached)) return cached;
        MapData data = LoadMap(mapId);
        Color color = data != null && !string.IsNullOrEmpty(data.ui_color) &&
            ColorUtility.TryParseHtmlString(data.ui_color, out Color parsed) ? parsed : DefaultAccent;
        accents[mapId] = color;
        return color;
    }

    // missions.json → 맵 JSON. 없거나 깨졌으면 null
    public static MapData LoadMap(string mapId)
    {
        if (string.IsNullOrEmpty(mapId)) return null;
        if (maps.TryGetValue(mapId, out MapData cached)) return cached;
        var missions = ConfigLoader.Load<MissionConfig>("missions.json");
        string file = missions != null ? MapRegistry.FindFile(missions, mapId) : null;
        string json = file != null ? ConfigLoader.ReadText(file) : null;
        MapData data = json != null ? MapJson.Parse(json, file) : null;
        maps[mapId] = data;
        return data;
    }

    // 맵 격자를 칸 하나 = 1px 미니맵 그림으로 만든다(벽은 어둡게, 문·엄폐물은 강조색 계열)
    public static Sprite MiniMap(MapData data, Color accent, Color background)
    {
        if (data == null || data.rows == null || data.rows.Length == 0) return null;
        int h = data.rows.Length, w = data.rows[0].Length;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w * h];
        Color wall = Color.Lerp(background, Color.black, 0.55f);
        Color floor = Color.Lerp(background, accent, 0.16f);
        Color outdoor = Color.Lerp(background, accent, 0.07f);
        Color cover = Color.Lerp(background, accent, 0.42f);
        for (int row = 0; row < h; row++)
        {
            string line = data.rows[row];
            string floors = data.floor_rows != null && row < data.floor_rows.Length ? data.floor_rows[row] : null;
            int y = h - 1 - row;
            for (int x = 0; x < w && x < line.Length; x++)
            {
                char c = line[x];
                Color p;
                switch (c)
                {
                    case '#': p = wall; break;
                    case 'W': p = Color.Lerp(wall, accent, 0.3f); break;
                    case 'D': p = accent; break;
                    case 'c': case 'C': case 'f': p = cover; break;
                    case 'T': case 'X': case 'P': p = Color.white; break;
                    default: p = floors != null && x < floors.Length && floors[x] == 'o' ? outdoor : floor; break;
                }
                pixels[y * w + x] = p;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
    }

    // 맵 배치 구역 또는 적 목록에서 적·소총병 수
    public static void CountEnemies(MapData data, out int enemies, out int riflemen)
    {
        enemies = 0; riflemen = 0;
        if (data == null) return;
        if (data.enemy_zones != null && data.enemy_zones.Length > 0)
        {
            foreach (EnemySpawnZone zone in data.enemy_zones) { enemies += zone.count; riflemen += zone.riflemen; }
            return;
        }
        foreach (MapEnemy enemy in data.enemies) { enemies++; if (enemy.type == "rifleman") riflemen++; }
    }
}
