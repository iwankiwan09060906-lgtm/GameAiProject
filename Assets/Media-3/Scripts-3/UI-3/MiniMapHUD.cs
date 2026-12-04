using System.Collections.Generic;
using GameAi;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 오른쪽 위(미션 패널 아래) 미니맵. 맵 격자 그림(UiTheme.MiniMap)에 탐색 안개를 덮고,
/// 플레이어(위치·조준 방향), 목표, 지금 눈에 보이는 적만 점으로 찍는다. 보이지 않는 적 위치는 알려 주지 않는다.
/// MapUiBridge가 게임 씬에 하나 만든다.
/// </summary>
public sealed class MiniMapHUD : MonoBehaviour
{
    const float Width = 300f;
    const float Margin = 30f;
    // 미션 패널(위 30 + 높이 190) 아래
    const float Top = 236f;
    const float RefreshSeconds = 0.2f;

    static readonly Color Background = new Color(0.03f, 0.04f, 0.05f, 0.82f);
    static readonly Color EnemyColor = new Color(1f, 0.32f, 0.27f);
    static readonly Color ObjectiveColor = new Color(1f, 0.85f, 0.3f);

    GameManager game;
    GameObject panel;
    RectTransform mapRect;
    Texture2D texture;
    Color32[] basePixels, pixels;
    Color32 unexploredPixel, memoryTint;
    RectTransform player, aim, objective;
    readonly List<RectTransform> enemyDots = new List<RectTransform>();
    float nextRefresh;
    Vector2 worldSize;

    private void Update()
    {
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (game == null || !game.IsReady || game.Mission == null) { SetVisible(false); return; }
        if (panel == null && !Build()) { enabled = false; return; }

        bool show = game.Mission.State != MissionManager.Prep;
        SetVisible(show);
        if (!show) return;

        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            RefreshFog();
        }
        RefreshMarkers();
    }

    void SetVisible(bool visible)
    {
        if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
    }

    bool Build()
    {
        GridMap grid = game.Grid;
        MapData data = UiTheme.LoadMap(SceneFlow.SelectedMapId);
        Color accent = UiTheme.Accent;
        Sprite baseSprite = UiTheme.MiniMap(data, accent, Background);
        if (grid == null || baseSprite == null || baseSprite.texture.width != grid.Width || baseSprite.texture.height != grid.Height)
        {
            Debug.LogWarning("[MiniMap] 맵 그림을 만들지 못해 미니맵을 끕니다: " + SceneFlow.SelectedMapId);
            return false;
        }
        basePixels = baseSprite.texture.GetPixels32();
        pixels = new Color32[basePixels.Length];
        unexploredPixel = new Color(0.01f, 0.012f, 0.016f, 0.9f);
        memoryTint = new Color(0.55f, 0.55f, 0.6f, 1f);
        texture = new Texture2D(grid.Width, grid.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        worldSize = new Vector2(grid.Width, grid.Height) * grid.CellSize;
        float height = Width * grid.Height / Mathf.Max(1f, grid.Width);

        var canvasObject = new GameObject("MiniMapHUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 19;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("MiniMapPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(canvasObject.transform, false);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-Margin, -Top);
        panelRect.sizeDelta = new Vector2(Width + 12f, height + 12f);
        panel.GetComponent<Image>().color = Background;
        var outline = panel.GetComponent<Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(1f, -1f);

        var mapObject = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        mapObject.transform.SetParent(panel.transform, false);
        mapRect = (RectTransform)mapObject.transform;
        mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.sizeDelta = new Vector2(Width, height);
        mapObject.GetComponent<RawImage>().texture = texture;

        objective = Dot("Objective", ObjectiveColor, 9f);
        aim = Dot("Aim", accent, 0f);
        aim.sizeDelta = new Vector2(14f, 2f);
        aim.pivot = new Vector2(0f, 0.5f);
        player = Dot("Player", Color.white, 7f);
        RefreshFog();
        return true;
    }

    RectTransform Dot(string name, Color color, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(mapRect, false);
        go.GetComponent<Image>().color = color;
        go.GetComponent<Image>().raycastTarget = false;
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.sizeDelta = new Vector2(size, size);
        return rect;
    }

    // 안 가 본 곳은 가리고, 기억만 있는 곳은 어둡게, 지금 보이는 곳은 그대로
    void RefreshFog()
    {
        GridMap grid = game.Grid;
        FogOfWar fog = game.Fog;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int i = y * grid.Width + x;
                FogState state = fog != null ? fog.GetState(x, y) : FogState.Visible;
                pixels[i] = state == FogState.Unexplored ? unexploredPixel
                    : state == FogState.Memory ? (Color32)((Color)basePixels[i] * (Color)memoryTint) : basePixels[i];
            }
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    void RefreshMarkers()
    {
        Place(player, game.Player.Position);
        Place(aim, game.Player.Position);
        Vector2 dir = game.Player.AimDir;
        aim.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        ObjectiveItem target = game.Mission.Objective;
        bool showTarget = target != null && !target.Done;
        objective.gameObject.SetActive(showTarget);
        if (showTarget) Place(objective, target.Position);

        int used = 0;
        GridMap grid = game.Grid;
        foreach (EnemyController enemy in game.Enemies)
        {
            if (enemy == null || enemy.IsDead) continue;
            Vector2Int cell = grid.WorldToCell(enemy.Position);
            if (!grid.InBounds(cell.x, cell.y) || game.Fog == null || game.Fog.GetState(cell.x, cell.y) != FogState.Visible) continue;
            if (used == enemyDots.Count) enemyDots.Add(Dot("Enemy", EnemyColor, 6f));
            enemyDots[used].gameObject.SetActive(true);
            Place(enemyDots[used], enemy.Position);
            used++;
        }
        for (int i = used; i < enemyDots.Count; i++) enemyDots[i].gameObject.SetActive(false);
    }

    void Place(RectTransform rect, Vector2 world)
    {
        rect.anchoredPosition = new Vector2(world.x / worldSize.x * mapRect.sizeDelta.x, world.y / worldSize.y * mapRect.sizeDelta.y);
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }
}
