using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameAi
{
    // 문 하나. 닫힘은 이동·시야·총알·빛을 막고, 열림은 모두 통과시킨다(FN-MAP-02).
    // 열림 여부의 진짜 값은 GridMap에 있고, 이 클래스는 그림과 그림자만 맞춘다.
    // 칸이 작은 맵(cell_m 0.5)에서는 이어진 D 칸 여러 개가 문 하나가 된다.
    // 그림은 양문: 문 폭의 반씩인 두 짝이 양 끝 경첩 쪽으로 열린다
    public sealed class Door : MonoBehaviour, IInteractable
    {
        // 열린 문 막대를 문 끝에서 안쪽으로 들이는 거리(m)
        const float BarInset = 0.06f;

        // shortcut: 두께·열리는 시간은 상수, 튜닝이 잦아지면 Config JSON으로 옮긴다
        const float OpenSeconds = 0.5f;

        // 0 = 닫힘, 1 = 활짝 열림. 화면에 보이는 문의 진행 정도
        float progress;

        GridMap grid;

        // 열린 문 칸에 서 있는 대상을 찾는 데 쓴다
        IReadOnlyList<CombatTarget> occupants;
        // 0 = 왼쪽(세로 문은 아래) 짝, 1 = 오른쪽(위) 짝
        SpriteRenderer[] leaves;
        ShadowCaster2D shadow;
        Sprite panel;

        // 가로로 놓인 문(복도를 가로막는 문)이면 가로 막대로 닫힌다
        bool isHorizontal;

        // 문 폭(m). 막대 그림을 이 길이로 늘린다
        float length;

        // 화면에 마지막으로 보여 준 상태. 시야 밖에서는 실제 상태가 바뀌어도 이 값을 유지한다(FN-VIS-03)
        bool shownOpen;

        public int Id { get; private set; }
        public RectInt Area { get; private set; }
        public Vector2 Position { get { return grid.AreaCenter(Area); } }
        public bool IsOpen { get { return grid.IsDoorOpen(Area.x, Area.y); } }
        public string PromptAction { get { return IsOpen ? "닫기" : "열기"; } }

        // 열린 문 칸에 살아 있는 대상이 서 있으면 닫지 못한다
        public bool CanInteract { get { return !IsOpen || !IsOccupied(); } }

        // 평소 상태(맵 open_doors). 문 기대 상태 단서의 기준(7.21)
        public bool UsualOpen { get; private set; }
        // 마지막으로 여닫은 개체. 아직 아무도 안 건드렸으면 -1
        public int LastActorId { get; private set; } = -1;
        // 마지막으로 상태가 바뀐 게임 시각
        public float LastChangedTime { get; private set; } = float.NegativeInfinity;

        // 맵이 정한 평소 열린 문을 소리·이벤트 없이 연다
        public void SetUsualOpen()
        {
            UsualOpen = true;
            SetCells(true);
            shownOpen = true;
            progress = 1f;
            ApplyView();
        }

        // 열린 문은 빛을 막지 않으므로 그림자 상자도 함께 끈다
        void SetCells(bool open)
        {
            for (int y = Area.yMin; y < Area.yMax; y++)
                for (int x = Area.xMin; x < Area.xMax; x++)
                    grid.SetDoorOpen(x, y, open);
            shadow.enabled = !open;
        }

        public void Init(int id, RectInt area, GridMap map, IReadOnlyList<CombatTarget> targets,
            SpriteRenderer[] leafRenderers, ShadowCaster2D caster, Sprite sprite)
        {
            Id = id;
            Area = area;
            grid = map;
            occupants = targets;
            leaves = leafRenderers;
            shadow = caster;
            panel = sprite;

            // 여러 칸이면 긴 쪽 방향, 한 칸이면 양옆이 벽인지로 정한다
            if (area.width != area.height) isHorizontal = area.width > area.height;
            else isHorizontal = IsWall(area.x - 1, area.y) || IsWall(area.xMax, area.y);
            length = Mathf.Max(area.width, area.height) * map.CellSize;

            shownOpen = IsOpen;
            progress = shownOpen ? 1f : 0f;
            ApplyView();
        }

        bool IsWall(int x, int y)
        {
            return grid.GetTile(x, y) == TileType.Wall;
        }

        // 문 칸과 겹치는 살아 있는 대상이 있는지. 시체는 막지 않는다.
        // foreach 대신 인덱스로 순회해 매 프레임 호출돼도 메모리를 할당하지 않는다
        bool IsOccupied()
        {
            Rect rect = grid.AreaRect(Area);
            for (int i = 0; i < occupants.Count; i++)
            {
                CombatTarget target = occupants[i];
                if (!target.Alive) continue;
                var closest = new Vector2(Mathf.Clamp(target.Position.x, rect.xMin, rect.xMax), Mathf.Clamp(target.Position.y, rect.yMin, rect.yMax));
                if ((closest - target.Position).sqrMagnitude < target.Radius * target.Radius)
                    return true;
            }
            return false;
        }

        // 열림 ↔ 닫힘 전환. 격자 값, 그림자, 그림을 바꾸고 DoorChangedEvent를 보낸다
        public void Interact(int actorId)
        {
            bool open = !IsOpen;
            SetCells(open);
            LastActorId = actorId;
            LastChangedTime = GameClock.Time;

            // 플레이어가 직접 연 문은 방금 본 것이니 바로 그림을 바꾼다
            RefreshView(actorId == EntityIds.Player);
            EventBus.Publish(new DoorChangedEvent { doorId = Id, isOpen = open, actorId = actorId, time = GameClock.Time });
            if (actorId == EntityIds.Player) WorldEvents.Raise("SND_DOOR", Position, actorId, Id);
        }

        // 보이는 문만 목표 상태를 실제 상태로 맞춘다. 시야 밖 문은 마지막으로 본 모습을 유지한다
        public void RefreshView(bool visible)
        {
            if (visible) shownOpen = IsOpen;
        }

        // 열림 정도(progress)를 목표 쪽으로 서서히 옮기고 그림에 반영한다
        public void Tick(float dt)
        {
            float target = shownOpen ? 1f : 0f;
            if (Mathf.Approximately(progress, target)) return;
            progress = Mathf.MoveTowards(progress, target, dt / OpenSeconds);
            ApplyView();
        }

        // 닫힘 자세에서 열림 자세로 두 짝을 회전·이동시킨다(가로 문은 0°→90°, 세로 문은 90°→0°)
        void ApplyView()
        {
            Vector2 size = panel != null ? (Vector2)panel.bounds.size : Vector2.one;
            float leaf = length / 2f;
            // 두께는 한 짝 문일 때와 같게, 길이만 반으로 줄인다
            float thickness = length / Mathf.Max(0.01f, size.x);
            Vector2 axis = isHorizontal ? Vector2.right : Vector2.up;
            float closedAngle = isHorizontal ? 0f : 90f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(closedAngle, 90f - closedAngle, progress));

            for (int i = 0; i < leaves.Length; i++)
            {
                SpriteRenderer view = leaves[i];
                float side = i == 0 ? -1f : 1f;
                view.sprite = panel;
                view.flipX = i == 1;
                view.transform.localScale = new Vector3(leaf / Mathf.Max(0.01f, size.x), thickness, 1f);
                view.transform.rotation = rotation;

                // 닫히면 문 가운데에서 맞닿고, 열리면 각자 끝(경첩)에 붙는다
                Vector2 closedCenter = Position + axis * (side * leaf / 2f);
                Vector2 openCenter = Position + axis * (side * (length / 2f - BarInset));
                view.transform.position = Vector2.Lerp(closedCenter, openCenter, progress);
            }
        }
    }
}
