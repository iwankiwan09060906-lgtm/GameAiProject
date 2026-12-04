using System.Collections.Generic;
using UnityEngine;

namespace GameAi
{
    public static class EnemyPlacement
    {
        public static List<(MapEnemy Enemy, Vector2 Position)> Create(ParsedMap map, EnemySpawnZone[] zones,
            float radius, float playerView, RandomSource rng, List<string> errors)
        {
            var result = new List<(MapEnemy Enemy, Vector2 Position)>();
            var occupied = new List<Vector2>();
            GridMap grid = map.Grid;
            var nav = new AStarPathfinder(grid, radius);
            bool[] reachable = MapValidator.Flood(grid, nav, grid.WorldToCell(map.PlayerStart));

            foreach (EnemySpawnZone zone in zones)
            {
                if (zone == null || zone.bounds == null || zone.bounds.Length != 4 ||
                    zone.count < 1 || zone.riflemen < 0 || zone.riflemen > zone.count ||
                    zone.bounds[0] >= zone.bounds[2] || zone.bounds[1] >= zone.bounds[3])
                {
                    errors.Add("적 배치 구역의 범위 또는 인원수가 잘못되었습니다.");
                    continue;
                }

                var bounds = Rect.MinMaxRect(zone.bounds[0], zone.bounds[1], zone.bounds[2], zone.bounds[3]);
                var candidates = new List<Vector2>();
                Vector2Int first = grid.WorldToCell(bounds.min);
                Vector2Int last = grid.WorldToCell(bounds.max);
                for (int y = Mathf.Max(first.y, 0); y <= Mathf.Min(last.y, grid.Height - 1); y++)
                for (int x = Mathf.Max(first.x, 0); x <= Mathf.Min(last.x, grid.Width - 1); x++)
                {
                    if (grid.GetTile(x, y) != TileType.Floor || !reachable[grid.Index(x, y)] || !nav.IsWalkable(x, y))
                        continue;
                    Vector2 position = grid.CellCenter(x, y);
                    if (!bounds.Contains(position) || map.Targets.Contains(position) || map.Exits.Contains(position)) continue;
                    float distance = Vector2.Distance(position, map.PlayerStart);
                    if (distance < 5f || (distance <= playerView &&
                        LineOfSight.IsClear(grid, map.PlayerStart, position, RayMask.Sight))) continue;
                    candidates.Add(position);
                }

                for (int i = 0; i < zone.count; i++)
                {
                    var free = candidates.FindAll(p => IsSeparated(p, occupied, 1.5f));
                    if (free.Count == 0) free = candidates.FindAll(p => IsSeparated(p, occupied, radius * 2f));
                    if (free.Count == 0)
                    {
                        errors.Add("적을 배치할 공간이 부족합니다: " + bounds);
                        break;
                    }

                    Vector2 start = free[rng.Int(0, free.Count)];
                    var stops = candidates.FindAll(p => (p - start).sqrMagnitude >= 4f &&
                        (p - start).sqrMagnitude <= 49f && LineOfSight.IsClear(grid, start, p, RayMask.Sight));
                    Vector2 end = stops.Count > 0 ? stops[rng.Int(0, stops.Count)] : start;
                    var enemy = new MapEnemy
                    {
                        type = i < zone.riflemen ? "rifleman" : "guard",
                        patrol = new[] { Point(end), Point(start) },
                    };
                    occupied.Add(start);
                    result.Add((enemy, start));
                }
            }
            return result;
        }

        static bool IsSeparated(Vector2 candidate, List<Vector2> occupied, float minimum)
        {
            foreach (Vector2 position in occupied)
                if ((candidate - position).sqrMagnitude < minimum * minimum) return false;
            return true;
        }

        static MapPoint Point(Vector2 position)
        {
            return new MapPoint { v = new[] { position.x, position.y } };
        }
    }
}
