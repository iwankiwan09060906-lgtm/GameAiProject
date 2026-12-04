using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace GameAi.EditorTools
{
    // feature/map의 손으로 만든 맵 씬(missions.json의 "scene")을 게임 맵으로 바꾼다.
    // 1) 판정 격자 JSON(Config/maps/<id>.json, 0.5m 칸): 벽 타일 → #, 문 → D, Collider 있는 소품 → c(낮은 엄폐물), 바닥 타일 없는 곳 → #
    // 2) 그림 프리팹(Resources/Maps/<id>.prefab): 타일맵·소품 그림만 남기고 Collider·스크립트·문을 뺀다. 게임은 MapLoader 대신 이것을 놓는다
    // 적·순찰·조명·시작점은 처음 한 번만 자동으로 놓고(검증 통과용 임시 배치), 다시 뽑을 때는 JSON에서 고친 값을 그대로 둔다
    public static class MapSceneExporter
    {
        const float CellM = 0.5f;
        const string ArtFolder = "Assets/_Project/Resources/Maps";
        // 씬의 정렬 순서(바닥 -5 ~ 소품 11)를 그대로 두고 게임 정렬(캐릭터 20, 안개 100) 아래로 옮긴다
        const int SortOffset = 5;
        const string Markers = "PTXk123456789";

        [MenuItem("Tools/Export Scene Maps")]
        public static void ExportAllFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ExportAll();
        }

        public static void ExportAll()
        {
            var missions = ConfigLoader.Load<MissionConfig>("missions.json");
            foreach (MissionMapEntry entry in missions.maps)
                if (!string.IsNullOrEmpty(entry.scene)) Export(entry);
        }

        public static void Export(MissionMapEntry entry)
        {
            if (!File.Exists(entry.scene))
            {
                Debug.LogWarning("[MapExport] 맵 씬이 없어 건너뜁니다: " + entry.scene);
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(entry.scene, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();

            Tilemap walls = null, floors = null;
            foreach (Tilemap tm in roots.SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)))
            {
                tm.CompressBounds();
                if (tm.GetComponent<TilemapCollider2D>() != null) walls = tm;
                else floors = tm;
            }
            if (walls == null)
            {
                Debug.LogError("[MapExport] TilemapCollider2D가 붙은 벽 타일맵이 없습니다: " + entry.scene);
                return;
            }

            // 씬 좌표 → 게임 좌표(왼쪽 아래가 0,0)
            Rect bounds = TileBounds(walls);
            if (floors != null) bounds = Union(bounds, TileBounds(floors));
            Vector2 offset = new Vector2(-Mathf.Floor(bounds.xMin), -Mathf.Floor(bounds.yMin));
            int width = Mathf.CeilToInt((bounds.xMax + offset.x) / CellM);
            int height = Mathf.CeilToInt((bounds.yMax + offset.y) / CellM);

            var doorRects = new List<Rect>();
            var propRects = new List<Rect>();
            var doorColliders = new HashSet<Collider2D>();
            foreach (MonoBehaviour door in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(IsDoor))
                foreach (BoxCollider2D box in door.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    doorColliders.Add(box);
                    doorRects.Add(DoorRect(BoxRect(box)));
                }
            foreach (BoxCollider2D box in roots.SelectMany(r => r.GetComponentsInChildren<BoxCollider2D>(true)))
                if (!doorColliders.Contains(box)) propRects.Add(BoxRect(box));

            var tiles = new char[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Vector2 c = new Vector2((x + 0.5f) * CellM, (y + 0.5f) * CellM) - offset;
                    if (doorRects.Any(r => r.Contains(c))) tiles[x, y] = 'D';
                    else if (walls.HasTile(walls.WorldToCell(c))) tiles[x, y] = '#';
                    else if (propRects.Any(r => r.Contains(c))) tiles[x, y] = 'c';
                    else if (floors == null || floors.HasTile(floors.WorldToCell(c))) tiles[x, y] = '.';
                    else tiles[x, y] = '#';
                }

            string jsonPath = Path.Combine(Application.streamingAssetsPath, "Config", entry.file);
            MapData old = File.Exists(jsonPath) ? MapJson.Parse(File.ReadAllText(jsonPath), entry.id) : null;
            bool keep = old != null && old.scene == entry.scene && old.rows.Length == height && old.rows[0].Length == width;

            var data = keep ? old : new MapData { id = entry.id, name = entry.id, mission = entry.mission };
            data.cell_m = CellM;
            data.scene = entry.scene;
            data.art = "Maps/" + entry.id;
            data.props = new MapProp[0];
            if (keep) CarryMarkers(tiles, old.rows);
            else Placeholder.Fill(data, tiles);
            data.rows = ToRows(tiles);
            data.wall_lines = WallLineRects(walls, offset).SelectMany(r => new[] { r.xMin, r.yMin, r.xMax, r.yMax }).ToArray();
            data.floor_rows = Enumerable.Repeat(new string('w', width), height).ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(jsonPath));
            File.WriteAllText(jsonPath, ToJson(data), new UTF8Encoding(false));

            SaveArt(roots, offset, entry.id);

            MapValidator.Report report = MapValidator.Validate(MapJson.Parse(File.ReadAllText(jsonPath), entry.id), entry.mission);
            foreach (string error in report.Errors) Debug.LogWarning("[MapExport] " + entry.id + " 검증: " + error);
            Debug.Log("[MapExport] " + entry.scene + " → " + entry.file + " (" + width + "x" + height + "칸, 문 " + doorRects.Count + ", 소품 " + propRects.Count + (keep ? ", 배치 유지" : ", 임시 배치") + ")");
        }

        static bool IsDoor(MonoBehaviour m) { return m != null && m.GetType().Name == "DoorInteraction"; }

        static Rect TileBounds(Tilemap tm)
        {
            BoundsInt cb = tm.cellBounds;
            Vector3 a = tm.CellToWorld(cb.min), b = tm.CellToWorld(cb.max);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        // 벽 타일마다 실제로 그려진 그림 범위(스프라이트 × 타일 행렬)를 게임 좌표 사각형으로 모으고,
        // 같은 줄에서 맞닿은 조각은 하나로 합친다. 화면 시야·그림자가 이 선에서 멈춘다(WallLines)
        static List<Rect> WallLineRects(Tilemap walls, Vector2 offset)
        {
            var rects = new List<Rect>();
            foreach (Vector3Int pos in walls.cellBounds.allPositionsWithin)
            {
                Sprite sprite = walls.GetSprite(pos);
                if (sprite == null) continue;
                Matrix4x4 m = walls.transform.localToWorldMatrix *
                    Matrix4x4.Translate(walls.CellToLocalInterpolated(pos + walls.tileAnchor)) * walls.GetTransformMatrix(pos);
                Bounds b = sprite.bounds;
                Vector2 a = (Vector2)m.MultiplyPoint3x4(b.min) + offset, c = (Vector2)m.MultiplyPoint3x4(b.max) + offset;
                rects.Add(Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y)));
            }
            const float Touch = 0.03f, Same = 0.001f;
            for (bool merged = true; merged;)
            {
                merged = false;
                for (int i = 0; i < rects.Count && !merged; i++)
                    for (int j = i + 1; j < rects.Count && !merged; j++)
                    {
                        Rect p = rects[i], q = rects[j];
                        bool row = Mathf.Abs(p.yMin - q.yMin) < Same && Mathf.Abs(p.yMax - q.yMax) < Same && p.xMin <= q.xMax + Touch && q.xMin <= p.xMax + Touch;
                        bool col = Mathf.Abs(p.xMin - q.xMin) < Same && Mathf.Abs(p.xMax - q.xMax) < Same && p.yMin <= q.yMax + Touch && q.yMin <= p.yMax + Touch;
                        if (!row && !col) continue;
                        rects[i] = Union(p, q);
                        rects.RemoveAt(j);
                        merged = true;
                    }
            }
            return rects;
        }

        static Rect Union(Rect a, Rect b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }

        // 회전·크기를 반영한 BoxCollider2D의 월드 AABB(물리 갱신 없이 계산)
        static Rect BoxRect(BoxCollider2D box)
        {
            Vector2 h = box.size * 0.5f;
            var corners = new[] { new Vector2(-h.x, -h.y), new Vector2(h.x, -h.y), new Vector2(-h.x, h.y), new Vector2(h.x, h.y) }
                .Select(p => (Vector2)box.transform.TransformPoint(box.offset + p)).ToArray();
            return Rect.MinMaxRect(corners.Min(p => p.x), corners.Min(p => p.y), corners.Max(p => p.x), corners.Max(p => p.y));
        }

        // 문은 얇다(약 0.4m). 두께 방향만 반 칸씩 넓혀 벽 틈의 칸 중심이 들어오게 한다
        static Rect DoorRect(Rect r)
        {
            float pad = CellM * 0.5f;
            return r.width < r.height
                ? Rect.MinMaxRect(r.xMin - pad, r.yMin, r.xMax + pad, r.yMax)
                : Rect.MinMaxRect(r.xMin, r.yMin - pad, r.xMax, r.yMax + pad);
        }

        // 다시 뽑을 때 사람이 고친 표시(시작점·목표·탈출·깡통·적 번호)를 바닥 칸에 그대로 옮긴다
        static void CarryMarkers(char[,] tiles, string[] oldRows)
        {
            int height = tiles.GetLength(1);
            for (int y = 0; y < height; y++)
            {
                string row = oldRows[height - 1 - y];
                for (int x = 0; x < row.Length; x++)
                    if (Markers.IndexOf(row[x]) >= 0 && tiles[x, y] == '.') tiles[x, y] = row[x];
            }
        }

        static string[] ToRows(char[,] tiles)
        {
            int width = tiles.GetLength(0), height = tiles.GetLength(1);
            var rows = new string[height];
            for (int y = 0; y < height; y++)
            {
                var sb = new StringBuilder(width);
                for (int x = 0; x < width; x++) sb.Append(tiles[x, y]);
                rows[height - 1 - y] = sb.ToString();
            }
            return rows;
        }

        // 그림만 남긴 사본을 프리팹으로 저장한다. 원본 씬은 저장하지 않는다
        static void SaveArt(GameObject[] roots, Vector2 offset, string id)
        {
            var art = new GameObject("MapArt_" + id);
            art.transform.position = offset;
            foreach (GameObject root in roots)
            {
                if (root.GetComponentInChildren<Camera>(true) != null) continue;
                if (root.GetComponentsInChildren<MonoBehaviour>(true).Any(IsDoor)) continue;
                Object.Instantiate(root, art.transform, false).name = root.name;
            }
            foreach (Collider2D c in art.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(c);
            foreach (Rigidbody2D r in art.GetComponentsInChildren<Rigidbody2D>(true)) Object.DestroyImmediate(r);
            foreach (MonoBehaviour m in art.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (Renderer r in art.GetComponentsInChildren<Renderer>(true)) r.sortingOrder += SortOffset;

            Directory.CreateDirectory(ArtFolder);
            PrefabUtility.SaveAsPrefabAsset(art, ArtFolder + "/" + id + ".prefab");
            Object.DestroyImmediate(art);
        }

        // ---- JSON 쓰기(다른 맵 파일과 같은 모양: 순찰은 [[x,y]]) ----

        static string ToJson(MapData d)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"version\": ").Append(d.version).Append(",\n");
            sb.Append("  \"id\": ").Append(Q(d.id)).Append(",\n");
            sb.Append("  \"name\": ").Append(Q(d.name)).Append(",\n");
            sb.Append("  \"mission\": ").Append(Q(d.mission)).Append(",\n");
            sb.Append("  \"target_time_s\": ").Append(F(d.target_time_s)).Append(",\n");
            sb.Append("  \"ambient\": { \"indoor\": ").Append(F(d.ambient.indoor)).Append(", \"outdoor\": ").Append(F(d.ambient.outdoor)).Append(" },\n");
            sb.Append("  \"cell_m\": ").Append(F(d.cell_m)).Append(",\n");
            sb.Append("  \"scene\": ").Append(Q(d.scene)).Append(",\n");
            sb.Append("  \"art\": ").Append(Q(d.art)).Append(",\n");
            sb.Append("  \"rows\": [\n").Append(string.Join(",\n", d.rows.Select(r => "    " + Q(r)))).Append("\n  ],\n");
            sb.Append("  \"floor_rows\": [\n").Append(string.Join(",\n", d.floor_rows.Select(r => "    " + Q(r)))).Append("\n  ],\n");
            sb.Append("  \"open_doors\": [").Append(string.Join(", ", d.open_doors.Select(p => P(p.Position)))).Append("],\n");
            sb.Append("  \"lights\": [\n").Append(string.Join(",\n", d.lights.Select(l =>
                "    { \"pos\": " + P(l.Position) + ", \"radius_m\": " + F(l.radius_m) + ", \"intensity\": " + F(l.intensity) +
                ", \"color\": " + Q(l.color) + ", \"no_shadows\": " + (l.no_shadows ? "true" : "false") +
                (l.HasSwitch ? ", \"switch\": " + P(l.SwitchPosition) : "") + " }"))).Append("\n  ],\n");
            sb.Append("  \"enemies\": [\n").Append(string.Join(",\n", d.enemies.Select(e =>
                "    { \"spawn\": " + e.spawn + ", \"type\": " + Q(e.type) + ", \"patrol\": [" + string.Join(", ", e.patrol.Select(p => P(p.Position))) +
                "], \"persona\": " + Q(e.persona) + ", \"callsign\": " + Q(e.callsign) + " }"))).Append("\n  ],\n");
            sb.Append("  \"enemy_zones\": [").Append(string.Join(", ", d.enemy_zones.Select(z => JsonUtility.ToJson(z)))).Append("],\n");
            sb.Append("  \"door_sprite\": ").Append(Q(d.door_sprite)).Append(",\n");
            sb.Append("  \"ui_color\": ").Append(Q(d.ui_color)).Append(",\n");
            sb.Append("  \"wall_lines\": [").Append(string.Join(", ", d.wall_lines.Select(F))).Append("],\n");
            sb.Append("  \"props\": []\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        static string F(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
        static string P(Vector2 p) { return "[" + F(p.x) + ", " + F(p.y) + "]"; }
        static string Q(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

        // ---- 처음 뽑을 때의 임시 배치: 시작점·적 4명(소총병 1)·순찰·조명. 검증(MapValidator)을 통과하도록 고른다 ----
        static class Placeholder
        {
            static readonly string[] Types = { "guard", "guard", "rifleman", "guard" };
            static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

            public static void Fill(MapData data, char[,] tiles)
            {
                int w = tiles.GetLength(0), h = tiles.GetLength(1);
                data.ambient = new MapAmbient();
                bool Walk(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < w && c.y < h && tiles[c.x, c.y] != '#' && tiles[c.x, c.y] != 'c';
                bool Free(Vector2Int c)
                {
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int x = c.x + ox, y = c.y + oy;
                            if (x < 0 || y < 0 || x >= w || y >= h || tiles[x, y] != '.') return false;
                        }
                    return true;
                }

                // 가장 큰 연결 영역 안에서만 고른다
                int[] comp = new int[w * h];
                int best = 0, bestSize = 0, id = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var c = new Vector2Int(x, y);
                        if (!Walk(c) || comp[y * w + x] != 0) continue;
                        int size = Bfs(c, Walk, w, h, comp, ++id).Count(v => v >= 0);
                        if (size > bestSize) { bestSize = size; best = id; }
                    }
                List<Vector2Int> free = new List<Vector2Int>();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (comp[y * w + x] == best && Free(new Vector2Int(x, y))) free.Add(new Vector2Int(x, y));
                if (free.Count == 0) { Debug.LogError("[MapExport] 사람이 설 수 있는 바닥이 없습니다."); return; }

                Vector2Int start = free[0];
                tiles[start.x, start.y] = 'P';
                GridMap grid = Grid(tiles);
                Vector2 Center(Vector2Int c) => grid.CellCenter(c);
                int[] fromStart = Bfs(start, Walk, w, h, null, 0);
                bool SeenFromStart(Vector2Int c) => Vector2.Distance(Center(c), Center(start)) <= 12f && LineOfSight.IsClear(grid, Center(start), Center(c), RayMask.Sight);

                var spawns = new List<Vector2Int>();
                var spawnDist = new List<int[]>();
                for (int i = 0; i < Types.Length; i++)
                {
                    Vector2Int pick = start;
                    int pickScore = -1;
                    foreach (Vector2Int c in free)
                    {
                        if (fromStart[c.y * w + c.x] <= 0 || SeenFromStart(c) || tiles[c.x, c.y] != '.') continue;
                        int score = fromStart[c.y * w + c.x];
                        foreach (int[] d in spawnDist) score = Mathf.Min(score, d[c.y * w + c.x]);
                        if (score > pickScore) { pickScore = score; pick = c; }
                    }
                    if (pickScore < 0) break;
                    spawns.Add(pick);
                    spawnDist.Add(Bfs(pick, Walk, w, h, null, 0));
                    tiles[pick.x, pick.y] = (char)('1' + i);
                }

                var enemies = new List<MapEnemy>();
                for (int i = 0; i < spawns.Count; i++)
                {
                    int[] d = spawnDist[i];
                    var near = free.Where(c => d[c.y * w + c.x] >= 12 && d[c.y * w + c.x] <= 24).ToList();
                    if (near.Count < 2) near = free.Where(c => d[c.y * w + c.x] >= 4).ToList();
                    Vector2 s = Center(spawns[i]);
                    Vector2Int p1 = near.OrderByDescending(c => Vector2.Distance(Center(c), s)).ThenBy(c => c.y).ThenBy(c => c.x).First();
                    Vector2Int p2 = near.OrderByDescending(c => Mathf.Min(Vector2.Distance(Center(c), s), Vector2.Distance(Center(c), Center(p1))))
                        .ThenBy(c => c.y).ThenBy(c => c.x).First();
                    enemies.Add(new MapEnemy
                    {
                        spawn = i + 1,
                        type = Types[i],
                        patrol = new[] { s, Center(p1), Center(p2) }.Select(p => new MapPoint { v = new[] { p.x, p.y } }).ToArray(),
                    });
                }
                data.enemies = enemies.ToArray();
                data.lights = Lights(grid, free, data.ambient);
            }

            // 6m 간격 후보에 조명을 하나씩 더해 밝은 칸(0.5 이상)이 40%가 되면 멈춘다(검증 범위 30~60%)
            static MapLight[] Lights(GridMap grid, List<Vector2Int> free, MapAmbient ambient)
            {
                int step = Mathf.RoundToInt(6f / CellM);
                var candidates = free.Where(c => c.x % step == step / 2 && c.y % step == step / 2)
                    .OrderBy(c => (c.x * 73856093) ^ (c.y * 19349663)).ToList();
                var lights = new List<MapLight>();
                foreach (Vector2Int c in candidates)
                {
                    Vector2 p = grid.CellCenter(c);
                    lights.Add(new MapLight { pos = new[] { p.x, p.y }, radius_m = 6f, intensity = 0.85f, color = "#FFE8C8" });
                    float ratio = Ratio(grid, lights, ambient);
                    if (ratio > 0.6f) { lights.RemoveAt(lights.Count - 1); continue; }
                    if (ratio >= 0.4f) break;
                }
                return lights.ToArray();
            }

            static float Ratio(GridMap grid, List<MapLight> lights, MapAmbient ambient)
            {
                var light = new LightGrid(grid, ambient.indoor, ambient.outdoor);
                foreach (MapLight l in lights) light.AddLight(l.Position, l.radius_m, l.intensity);
                light.RecomputeAll();
                return light.BrightRatio(0.5f);
            }

            static GridMap Grid(char[,] tiles)
            {
                var errors = new List<string>();
                ParsedMap map = MapParser.Parse(new MapData { id = "export", cell_m = CellM, rows = ToRows(tiles) }, errors);
                return map.Grid;
            }

            // 4방향 걸음 수. 닿지 않는 칸은 -1. comp가 있으면 닿은 칸에 번호를 적는다
            static int[] Bfs(Vector2Int from, System.Func<Vector2Int, bool> walk, int w, int h, int[] comp, int id)
            {
                var dist = Enumerable.Repeat(-1, w * h).ToArray();
                var queue = new Queue<Vector2Int>();
                dist[from.y * w + from.x] = 0;
                queue.Enqueue(from);
                while (queue.Count > 0)
                {
                    Vector2Int c = queue.Dequeue();
                    if (comp != null) comp[c.y * w + c.x] = id;
                    foreach (Vector2Int s in Steps)
                    {
                        Vector2Int n = c + s;
                        if (!walk(n) || dist[n.y * w + n.x] >= 0) continue;
                        dist[n.y * w + n.x] = dist[c.y * w + c.x] + 1;
                        queue.Enqueue(n);
                    }
                }
                return dist;
            }
        }
    }
}
