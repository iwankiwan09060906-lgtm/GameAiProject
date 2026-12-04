// 역할: GridMap의 칸 정보를 받아, 시작에서 목표까지 이동 비용이 가장 작은 경로를 계산한다.
// 연결: GridWorld2D가 지도를 준비하고 EnemyAgent가 이 함수를 호출한 뒤 반환된 경로를 따라 움직인다.
// 이 파일은 좌표 목록만 계산한다. 실제 이동 속도, 월드 좌표 변환, Collider2D 검사는 어댑터의 역할이다.
// 읽는 순서: GridMap.cs → TryFindPath의 탐색 흐름 → Entry.Before의 선택 기준 → Heuristic의 계산식.
// NavigationTests.cs에는 벽 우회·모서리 차단 등의 예와 별도 Dijkstra 알고리즘을 이용한 비교가 있다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NullTrace.AI
{
    // 객체를 따로 만들지 않고 사용하는 길찾기 함수 모음이다. NavMesh 없이 A*를 직접 구현한다.
    // 지도·시작·목표를 입력받아 성공 여부와 경로를 돌려준다. 작업 배열은 재사용하지만 탐색 기록은 호출 사이에 섞이지 않는다.
    public static class AStarPathfinder
    {
        // 현재 칸에 더할 상대 좌표다. (0, 1)은 위로 한 칸, (1, 1)은 오른쪽 위로 한 칸이다.
        // 앞 4개가 직교 방향이므로 대각 이동을 끄면 앞부분만 사용한다. 배열의 순서도 항상 일정하다.
        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 0),
            new Vector2Int(0, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 1), new Vector2Int(1, -1),
            new Vector2Int(-1, -1), new Vector2Int(-1, 1)
        };

        // grid와 칸 번호 start/goal, 결과를 받을 path를 입력한다. allowDiagonal의 기본값은 true다.
        // 성공하면 true와 [시작, ..., 목표]를 반환한다. 막힘·범위 밖·연결된 길 없음은 false와 빈 목록이다.
        // path는 기존 내용을 지우고 같은 목록에 결과를 채운다. null 인자는 호출 코드의 오류라 예외다.
        // 한 번의 탐색이 끝난 뒤 지도 상태를 바꾸고 다시 호출할 수 있다. 탐색 도중의 동시 수정은 지원하지 않는다.
        public static bool TryFindPath(GridMap grid, Vector2Int start, Vector2Int goal,
            List<Vector2Int> path, bool allowDiagonal = true)
        {
            // 기존 호출자는 추가 구역 제한 없이 같은 알고리즘을 사용한다. 공개 API와 기본 대각 설정을 유지한다.
            return TryFindPath(grid, start, goal, path, allowDiagonal, null);
        }

        // canTraverse는 '이 칸에서 저 칸으로 몸 전체가 통과 가능한가'를 호출자가 알려 주는 검사 함수다.
        // null이면 기존 동작이다. 시작/목표에는 (cell, cell)을 전달해 그 자리에 설 수 있는지도 확인한다.
        // 검사 함수는 한 탐색 동안 같은 입력에 같은 결과를 내야 하며, 지도나 영역을 도중에 바꾸면 안 된다.
        // 제한을 탐색 중 적용하므로 최단 후보가 구역 밖이어도 내부에 다른 우회로가 있으면 계속 찾아본다.
        public static bool TryFindPath(GridMap grid, Vector2Int start, Vector2Int goal,
            List<Vector2Int> path, bool allowDiagonal, Func<Vector2Int, Vector2Int, bool> canTraverse)
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));
            // 지난번에는 성공했어도 이번에는 실패할 수 있다. 이전 경로로 계속 이동하지 않도록 먼저 비운다.
            path.Clear();
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            // 범위 밖도 IsWalkable이 false로 처리한다. 아래의 '시작=목표'보다 먼저 검사해야
            // 벽 속의 같은 칸을 입력했을 때 이동 가능한 경로라고 잘못 성공하지 않는다.
            if (!grid.IsWalkable(start) || !grid.IsWalkable(goal))
                return false;
            if (canTraverse != null && (!canTraverse(start, start) || !canTraverse(goal, goal)))
                return false;
            if (start == goal)
            {
                // 이동 횟수는 0이지만 경로는 존재한다. 출발 칸 한 개를 반환해 성공 경로의 형식을 지킨다.
                path.Add(start);
                return true;
            }

            // open(열린 목록): 발견했지만 아직 이웃을 조사하지 않은 후보들이다. 처음에는 시작 칸만 있다.
            // closed(닫힌 목록): 최단 비용을 확정하고 조사를 마친 칸들이다. 다시 조사하는 낭비를 막는다.
            // costs는 칸별 g, parents는 그 칸에 가장 싸게 도달할 때 직전 칸이다.
            // 큰 지도에서 반복 호출해도 느려지지 않도록 칸 번호(y*Width+x) 배열을 재사용하고,
            // 이번 탐색 번호(stamp)가 찍힌 칸만 유효한 기록으로 본다. 그래서 호출 사이에 기록이 섞이지 않는다.
            // open은 (f, h, y, x) 오름차순 최소 힙이다. 비용이 줄면 새 항목을 넣고, 꺼낼 때 낡은 항목은 버린다.
            // 한 칸의 h는 고정이고 g는 줄기만 하므로, 유효한 항목 중 최소는 예전 선형 탐색의 선택과 같다.
            Scratch s = Scratch.For(grid.Width * grid.Height);
            int width = grid.Width;
            int startIndex = start.y * width + start.x;
            s.Touch(startIndex);
            s.Costs[startIndex] = 0;
            s.Push(new Entry(Heuristic(start, goal, allowDiagonal), Heuristic(start, goal, allowDiagonal), start, 0));

            while (s.Count > 0)
            {
                Entry entry = s.Pop();
                Vector2Int current = entry.Cell;
                int currentIndex = current.y * width + current.x;
                if (s.Closed[currentIndex] || entry.G != s.Costs[currentIndex])
                    continue;
                // 목표를 '처음 발견했을 때'가 아니라 '최선 후보로 꺼냈을 때' 끝내야 최단 경로가 확정된다.
                if (current == goal)
                {
                    // parents는 바로 전 칸을 가리킨다. G, A, S 순서로 모은 뒤 뒤집는다.
                    path.Add(current);
                    int index = currentIndex;
                    while (index != startIndex)
                    {
                        index = s.Parents[index];
                        path.Add(new Vector2Int(index % width, index / width));
                    }
                    path.Reverse();
                    return true;
                }

                // 이 구현의 h는 일관적인 휴리스틱이므로 꺼낸 칸을 더 싼 경로로 다시 열 필요가 없다.
                s.Closed[currentIndex] = true;
                int directionCount = allowDiagonal ? Directions.Length : 4;
                for (int i = 0; i < directionCount; i++)
                {
                    Vector2Int direction = Directions[i];
                    Vector2Int next = current + direction;
                    if (!grid.IsWalkable(next))
                        continue;
                    int nextIndex = next.y * width + next.x;
                    s.Touch(nextIndex);
                    if (s.Closed[nextIndex])
                        continue;

                    // 대각 이동은 옆의 두 직교 칸도 모두 비어 있어야 한다. 하나만 벽이어도 모서리를 스치며 못 지난다.
                    bool diagonal = direction.x != 0 && direction.y != 0;
                    if (diagonal &&
                        (!grid.IsWalkable(current + new Vector2Int(direction.x, 0)) ||
                         !grid.IsWalkable(current + new Vector2Int(0, direction.y))))
                        continue;

                    // 물리 벽의 모서리 규칙과 이동 목적의 구역 규칙은 둘 다 지킨다.
                    if (canTraverse != null && !canTraverse(current, next))
                        continue;

                    // 직교 한 칸 10, 대각 한 칸 14(≈10×√2). 더 싼 길만 채택해 동점 때 부모가 흔들리지 않는다.
                    long cost = s.Costs[currentIndex] + (diagonal ? 14 : 10);
                    if (cost >= s.Costs[nextIndex])
                        continue;
                    s.Costs[nextIndex] = cost;
                    s.Parents[nextIndex] = currentIndex;
                    long h = Heuristic(next, goal, allowDiagonal);
                    s.Push(new Entry(cost + h, h, next, cost));
                }
            }

            // 모든 후보를 조사했는데 목표를 꺼내지 못했다. 벽이 길을 완전히 끊은 경우 등이 해당한다.
            return false;
        }

        // 힙 항목: 비교 키(f, h, y, x)와 넣을 때의 g(꺼낼 때 최신 g와 다르면 낡은 항목)
        private readonly struct Entry
        {
            public readonly long F, H, G;
            public readonly Vector2Int Cell;
            public Entry(long f, long h, Vector2Int cell, long g) { F = f; H = h; Cell = cell; G = g; }

            // 예전 FindBestIndex와 같은 순서: f, h, y, x 오름차순
            public bool Before(in Entry o)
            {
                if (F != o.F) return F < o.F;
                if (H != o.H) return H < o.H;
                if (Cell.y != o.Cell.y) return Cell.y < o.Cell.y;
                return Cell.x < o.Cell.x;
            }
        }

        // 탐색마다 새로 만들지 않고 재사용하는 작업 공간. 유니티 주 스레드 밖에서 불려도 섞이지 않게 스레드마다 둔다
        private sealed class Scratch
        {
            [ThreadStatic] private static Scratch shared;

            public long[] Costs = new long[0];
            public int[] Parents = new int[0];
            public bool[] Closed = new bool[0];
            private int[] stamps = new int[0];
            private int stamp;
            private Entry[] heap = new Entry[64];
            public int Count;

            public static Scratch For(int cells)
            {
                Scratch s = shared ?? (shared = new Scratch());
                if (s.stamps.Length < cells)
                {
                    s.Costs = new long[cells];
                    s.Parents = new int[cells];
                    s.Closed = new bool[cells];
                    s.stamps = new int[cells];
                    s.stamp = 0;
                }
                s.Count = 0;
                if (++s.stamp == int.MaxValue)
                {
                    Array.Clear(s.stamps, 0, s.stamps.Length);
                    s.stamp = 1;
                }
                return s;
            }

            // 이번 탐색에서 처음 보는 칸이면 기록을 초기화한다
            public void Touch(int index)
            {
                if (stamps[index] == stamp) return;
                stamps[index] = stamp;
                Costs[index] = long.MaxValue;
                Closed[index] = false;
            }

            public void Push(Entry entry)
            {
                if (Count == heap.Length) Array.Resize(ref heap, heap.Length * 2);
                int i = Count++;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (!entry.Before(heap[parent])) break;
                    heap[i] = heap[parent];
                    i = parent;
                }
                heap[i] = entry;
            }

            public Entry Pop()
            {
                Entry top = heap[0];
                Entry last = heap[--Count];
                int i = 0;
                while (true)
                {
                    int child = i * 2 + 1;
                    if (child >= Count) break;
                    if (child + 1 < Count && heap[child + 1].Before(heap[child])) child++;
                    if (!heap[child].Before(last)) break;
                    heap[i] = heap[child];
                    i = child;
                }
                if (Count > 0) heap[i] = last;
                return top;
            }
        }

        // 현재 칸·목표·대각 허용 여부로부터 '장애물이 전혀 없다면 남은 최소 비용' h를 반환한다.
        // dx, dy는 칸 수 차이다. (0,0)→(3,2)라면 4방향은 직교 5회여서 50,
        // 8방향은 대각 2회와 직교 1회여서 14×2+10=38이다.
        // 식의 -6은 직교 두 번의 20을 대각 한 번의 14로 바꿀 때 절약되는 점수다.
        // 실제 벽은 길을 더 길게 만들 뿐이므로 이 값은 정답보다 크게 짐작하지 않는다(허용적 휴리스틱).
        // 또한 한 걸음 이동할 때 h의 감소량은 그 걸음 비용을 넘지 않는다(일관성).
        // 이 성질 덕분에 f가 최소인 칸을 꺼내 확정하면, 나중에 더 싼 경로가 나와 다시 열 필요가 없다.
        private static long Heuristic(Vector2Int cell, Vector2Int goal, bool allowDiagonal)
        {
            long dx = Math.Abs((long)cell.x - goal.x);
            long dy = Math.Abs((long)cell.y - goal.y);
            return allowDiagonal ? 10 * (dx + dy) - 6 * Math.Min(dx, dy) : 10 * (dx + dy);
        }
    }
}
