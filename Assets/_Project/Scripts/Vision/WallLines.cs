using System.Collections.Generic;
using UnityEngine;

namespace GameAi
{
    // 손으로 그린 맵(MAP-1)의 벽은 1m 타일 가운데에 얇은 선(약 0.3m)으로 그려져 있어 격자 벽 칸(1m)보다 얇다.
    // 화면 시야와 그림자가 격자 겉면이 아니라 실제로 그려진 선에서 멈추도록 그 선 사각형(m)을 칸별로 찾아 준다.
    // 판정(이동·총알·적 시야)은 계속 격자를 쓴다
    public sealed class WallLines
    {
        public readonly Rect[] Rects;
        readonly GridMap grid;

        // 칸마다 걸치는 선 번호
        readonly List<int>[] buckets;

        // 맵 JSON의 wall_lines([x0, y0, x1, y1, ...]). 비었으면 null(격자 벽 그대로)
        public static WallLines From(float[] flat, GridMap grid)
        {
            if (flat == null || flat.Length < 4 || grid == null) return null;
            if (flat.Length % 4 != 0) Debug.LogWarning("[Map] wall_lines 길이가 4의 배수가 아니라 끝을 버립니다: " + flat.Length);
            var rects = new Rect[flat.Length / 4];
            for (int i = 0; i < rects.Length; i++)
                rects[i] = Rect.MinMaxRect(flat[i * 4], flat[i * 4 + 1], flat[i * 4 + 2], flat[i * 4 + 3]);
            return new WallLines(rects, grid);
        }

        public WallLines(Rect[] rects, GridMap grid)
        {
            Rects = rects;
            this.grid = grid;
            buckets = new List<int>[grid.Width * grid.Height];
            float cs = grid.CellSize;
            for (int i = 0; i < rects.Length; i++)
            {
                Rect r = rects[i];
                int x0 = Mathf.Max(0, Mathf.FloorToInt(r.xMin / cs)), x1 = Mathf.Min(grid.Width - 1, Mathf.FloorToInt(r.xMax / cs));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(r.yMin / cs)), y1 = Mathf.Min(grid.Height - 1, Mathf.FloorToInt(r.yMax / cs));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int k = grid.Index(x, y);
                        (buckets[k] ?? (buckets[k] = new List<int>())).Add(i);
                    }
            }
        }

        // 레이가 cell 칸을 [from, to] 거리 구간에서 지나는 동안 처음 들어가는 선.
        // enter = 들어간 거리, exit = 나온 거리(맞닿아 이어진 선은 그 끝까지)
        public bool Cross(Vector2 origin, Vector2 dir, Vector2Int cell, float from, float to, out float enter, out float exit)
        {
            enter = float.MaxValue;
            exit = 0f;
            List<int> list = Bucket(cell);
            if (list == null) return false;
            foreach (int i in list)
            {
                if (!Slab(Rects[i], origin, dir, out float t0, out float t1) || t1 < from || t0 > to) continue;
                float e = Mathf.Max(t0, from);
                if (e < enter) { enter = e; exit = t1; }
            }
            if (enter == float.MaxValue) return false;

            // 모서리처럼 맞닿은 선으로 이어지면 끝까지 따라간다(무한 반복 방지로 횟수 제한)
            for (int guard = 0; guard < 8; guard++)
            {
                Vector2 p = origin + dir * (exit + 1e-3f);
                List<int> next = Bucket(grid.WorldToCell(p));
                if (next == null) break;
                float best = exit;
                foreach (int i in next)
                    if (Rects[i].Contains(p) && Slab(Rects[i], origin, dir, out _, out float t1) && t1 > best) best = t1;
                if (best <= exit + 1e-4f) break;
                exit = best;
            }
            return true;
        }

        List<int> Bucket(Vector2Int cell)
        {
            return grid.InBounds(cell.x, cell.y) ? buckets[grid.Index(cell.x, cell.y)] : null;
        }

        // 레이(origin + dir·t)와 사각형이 겹치는 t 구간
        static bool Slab(Rect r, Vector2 o, Vector2 d, out float t0, out float t1)
        {
            t0 = float.NegativeInfinity;
            t1 = float.PositiveInfinity;
            return Axis(o.x, d.x, r.xMin, r.xMax, ref t0, ref t1) && Axis(o.y, d.y, r.yMin, r.yMax, ref t0, ref t1) && t1 >= t0 && t1 >= 0f;
        }

        static bool Axis(float o, float d, float min, float max, ref float t0, ref float t1)
        {
            if (Mathf.Abs(d) < 1e-8f) return o >= min && o <= max;
            float a = (min - o) / d, b = (max - o) / d;
            if (a > b) { float t = a; a = b; b = t; }
            t0 = Mathf.Max(t0, a);
            t1 = Mathf.Min(t1, b);
            return true;
        }
    }
}
