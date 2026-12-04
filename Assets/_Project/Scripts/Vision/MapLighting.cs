using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameAi
{
    // 화면 조명만 맡는다(Light2D). 적 감지에 쓰는 판정용 밝기(LightGrid)는 Phase 8에서 따로 만든다.
    // 전역광 하나 + 천장등마다 점광원 하나 + 벽·높은 엄폐물·닫힌 문에 그림자 상자를 둔다
    public sealed class MapLighting
    {
        readonly AssetCatalog catalog;
        readonly LightingConfig config;
        readonly Transform root;

        // 그림자 상자의 크기 기준이 되는 1x1 흰 그림
        readonly Sprite box;

        // 칸 한 변(m). 칸 좌표의 그림자 상자를 월드 크기로 바꿀 때 쓴다
        float cellSize = 1f;

        public Light2D GlobalLight { get; private set; }
        // 맵 조명 순서대로(스위치로 끄고 켤 때 쓴다)
        public readonly List<Light2D> Lamps = new List<Light2D>();

        public MapLighting(AssetCatalog catalog, LightingConfig config, Transform parent)
        {
            this.catalog = catalog;
            this.config = config;
            root = new GameObject("Lighting").transform;
            root.SetParent(parent, false);
            box = ProceduralSprites.Get("white");
        }

        public void Build(ParsedMap map, MapData data)
        {
            cellSize = map.Grid.CellSize;
            CreateGlobal(data.ambient.indoor);
            foreach (MapLight light in data.lights)
                CreateLamp(light);
            CreateWallShadows(map.Grid, WallLines.From(data.wall_lines, map.Grid));
        }

        // 맵 전체에 깔리는 어두운 남색 전역광
        void CreateGlobal(float ambient)
        {
            var go = new GameObject("GlobalLight");
            go.transform.SetParent(root, false);
            GlobalLight = go.AddComponent<Light2D>();
            GlobalLight.lightType = Light2D.LightType.Global;
            GlobalLight.color = MathUtil.ParseColor(config.ambient_color, new Color(0.1f, 0.09f, 0.19f));
            GlobalLight.intensity = ambient * config.global_intensity_scale;
        }

        // 천장등 하나: 점광원 + 위치 표시 점. 색을 적지 않으면 game.json의 천장등 색
        void CreateLamp(MapLight data)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(root, false);
            go.transform.position = data.Position;

            Color lampColor = MathUtil.ParseColor(config.lamp_color, new Color(1f, 0.78f, 0.45f));
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            Lamps.Add(light);
            light.color = string.IsNullOrEmpty(data.color) ? lampColor : MathUtil.ParseColor(data.color, lampColor);
            light.intensity = data.intensity;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = data.radius_m;
            light.falloffIntensity = config.lamp_falloff;
            light.shadowsEnabled = !data.no_shadows;
            light.shadowIntensity = config.shadow_strength;

            // 모니터·경고등 같은 작은 빛은 표시 점 없이 빛만 둔다
            if (data.no_shadows) return;

            // 조명 위치를 알려 주는 작은 점. 조명을 받지 않게 해서 항상 밝게 보인다
            var marker = go.AddComponent<SpriteRenderer>();
            marker.sprite = catalog.GetSprite("lamp");
            marker.sharedMaterial = catalog.SpriteUnlit;
            marker.sortingOrder = SortOrder.Prop;
        }

        // 벽 겉면(바닥에서 1m 안)은 윗면이 조명을 받고 그림자만 드리운다.
        // 그보다 안쪽(두꺼운 벽 덩어리·맵 바깥)은 자기 자신도 그림자로 덮어, 빛이 벽 속으로 번져 삼각형으로 밝게 보이지 않게 한다
        // 그림 맵(lines 있음)은 벽 겉면 칸 대신 실제로 그려진 벽 선으로 그림자를 드리워, 빛이 그림 벽 앞에서 끊기거나 너머로 새지 않게 한다
        void CreateWallShadows(GridMap grid, WallLines lines)
        {
            foreach (RectInt rect in MergeShadowCells(grid, lines != null))
            {
                ShadowCaster2D caster = CreateShadowBox(rect, root);
                if (IsDeepSolid(grid, rect.x, rect.y))
                    caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastAndSelfShadow;
            }
            if (lines == null) return;
            foreach (Rect line in lines.Rects)
                CreateShadowBox(line, root);
        }

        // 벽 겉면 두께(m). 맵 벽 두께(1m)와 같다
        const float RimDepthM = 1f;

        // 막힌 칸이고, 둘레 RimDepthM 안에 막히지 않은 칸이 하나도 없는지(맵 밖은 막힌 칸으로 친다)
        public static bool IsDeepSolid(GridMap grid, int x, int y)
        {
            if (!IsSolid(grid, x, y)) return false;
            int r = Mathf.CeilToInt(RimDepthM / grid.CellSize - 1e-4f);
            for (int oy = -r; oy <= r; oy++)
                for (int ox = -r; ox <= r; ox++)
                {
                    int nx = x + ox, ny = y + oy;
                    if (grid.InBounds(nx, ny) && !IsSolid(grid, nx, ny)) return false;
                }
            return true;
        }

        // 그림자 물체 수를 줄이려고 빛을 막는 고정 칸(벽·높은 엄폐물)을 큰 사각형으로 합친다.
        // 칸마다 하나씩 만들면 맵 1에서만 수백 개가 되어 조명 계산이 느려진다.
        // 방법: 왼쪽 아래부터 훑다가 아직 안 쓴 막힌 칸을 만나면 오른쪽으로 최대한, 위로 최대한 넓힌다.
        // 벽 겉면 칸과 안쪽 칸(IsDeepSolid)은 그림자 방식이 달라 서로 합치지 않는다
        // skipRimWalls: 벽 겉면 칸은 빼고(그려진 벽 선이 대신 맡는다) 높은 엄폐물과 안쪽 칸만 합친다
        public static List<RectInt> MergeShadowCells(GridMap grid, bool skipRimWalls = false)
        {
            var result = new List<RectInt>();
            var used = new bool[grid.Width * grid.Height];
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (used[grid.Index(x, y)] || !IsCaster(grid, x, y, skipRimWalls)) continue;
                    bool deep = IsDeepSolid(grid, x, y);

                    // 오른쪽으로 연속된 같은 종류의 막힌 칸만큼 폭을 넓힌다
                    int width = 1;
                    while (x + width < grid.Width && IsCaster(grid, x + width, y, skipRimWalls) && !used[grid.Index(x + width, y)] && IsDeepSolid(grid, x + width, y) == deep)
                        width++;

                    // 위쪽 줄이 같은 폭 전체가 같은 종류로 막혀 있는 동안 높이를 넓힌다
                    int height = 1;
                    while (y + height < grid.Height && RowFree(grid, used, x, y + height, width, deep, skipRimWalls))
                        height++;

                    for (int j = 0; j < height; j++)
                        for (int i = 0; i < width; i++)
                            used[grid.Index(x + i, y + j)] = true;

                    result.Add(new RectInt(x, y, width, height));
                }
            }
            return result;
        }

        // 항상 빛을 막는 칸(벽, 높은 엄폐물). 문은 열고 닫히므로 별도 상자를 쓴다
        static bool IsSolid(GridMap grid, int x, int y)
        {
            TileType type = grid.GetTile(x, y);
            return type == TileType.Wall || type == TileType.CoverHigh;
        }

        // y줄의 x부터 width칸이 모두 같은 종류(deep)의 막힌 칸이고 아직 안 쓴 칸인지
        static bool IsCaster(GridMap grid, int x, int y, bool skipRimWalls)
        {
            return IsSolid(grid, x, y) && (!skipRimWalls || grid.GetTile(x, y) == TileType.CoverHigh || IsDeepSolid(grid, x, y));
        }

        static bool RowFree(GridMap grid, bool[] used, int x, int y, int width, bool deep, bool skipRimWalls)
        {
            for (int i = 0; i < width; i++)
                if (used[grid.Index(x + i, y)] || !IsCaster(grid, x + i, y, skipRimWalls) || IsDeepSolid(grid, x + i, y) != deep) return false;
            return true;
        }

        // 사각형 모양의 그림자 상자를 만든다. 문도 이 함수로 하나씩 만든다.
        // ShadowCaster2D는 런타임에 모양을 넘기는 공개 API가 없어서, 꺼 둔 SpriteRenderer의 범위(= 크기를 늘린 1x1 상자)를 모양으로 쓴다
        public ShadowCaster2D CreateShadowBox(RectInt rect, Transform parent)
        {
            return CreateShadowBox(new Rect(rect.x * cellSize, rect.y * cellSize, rect.width * cellSize, rect.height * cellSize), parent);
        }

        // m 단위 사각형 그대로
        ShadowCaster2D CreateShadowBox(Rect rect, Transform parent)
        {
            var go = new GameObject("ShadowBox");
            go.transform.SetParent(parent, false);
            go.transform.position = rect.center;
            go.transform.localScale = new Vector3(rect.width, rect.height, 1f);

            var bounds = go.AddComponent<SpriteRenderer>();
            bounds.sprite = box;
            bounds.enabled = false;

            var caster = go.AddComponent<ShadowCaster2D>();
            caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            return caster;
        }
    }
}
