using System.Collections.Generic;
using UnityEngine;
using NT = NullTrace.AI;

namespace GameAi
{
    // 게임 값 ↔ NullTrace AI 값 변환 규칙(순수 함수). EnemyController·AiDirector·NullTraceWorld가 같이 쓴다
    public static class NullTraceMapping
    {
        // NullTrace 단서 점수에서 총성(Gunshot)의 기본 점수. 게임 이벤트 점수를 이 값으로 나눠 세기로 바꾼다
        public const float GunshotPoints = 50f;

        // 칸 밝기(0..1) → NullTrace 조도 단계
        public static NT.LightLevel LightLevelOf(float brightness, float darkBelow, float dimBelow)
        {
            if (brightness < darkBelow) return NT.LightLevel.Dark;
            return brightness < dimBelow ? NT.LightLevel.Dim : NT.LightLevel.Bright;
        }

        // 게임 소리 이벤트 코드 → NullTrace 소리 종류(발걸음 15·문/충격 25·총성 50점의 기준이 된다)
        public static NT.NoiseKind NoiseKindOf(string code)
        {
            switch (code)
            {
                case "SND_FOOTSTEP": return NT.NoiseKind.Footstep;
                case "SND_GUNSHOT": return NT.NoiseKind.Gunshot;
                case "SND_DOOR": return NT.NoiseKind.Door;
                default: return NT.NoiseKind.Impact;
            }
        }

        // NullTrace 목표 → 게임의 기존 상태 이름(대사·HUD·미션이 이 값을 읽는다)
        public static EnemyState StateOf(NT.EnemyGoal goal, bool dead)
        {
            if (dead) return EnemyState.Dead;
            switch (goal)
            {
                case NT.EnemyGoal.Inspect: return EnemyState.Investigate;
                case NT.EnemyGoal.Search: return EnemyState.Search;
                case NT.EnemyGoal.PrepareCombat: return EnemyState.Chase;
                case NT.EnemyGoal.Attack: return EnemyState.Engage;
                default: return EnemyState.Patrol;
            }
        }

        // 게임 이벤트 기여 점수(점수×세기×신뢰도) → NullTrace 총성 단서의 세기 0..1
        public static float ClueStrength(float value)
        {
            return Mathf.Clamp01(value / GunshotPoints);
        }

        // 이동을 막는 칸(문 제외)을 가로로 이어 붙인 사각형 목록. 사각형 하나가 Collider2D 하나가 된다
        public static List<RectInt> WallRuns(GridMap grid)
        {
            var runs = new List<RectInt>();
            for (int y = 0; y < grid.Height; y++)
            {
                int start = -1;
                for (int x = 0; x <= grid.Width; x++)
                {
                    bool blocked = x < grid.Width && IsWall(grid.GetTile(x, y));
                    if (blocked && start < 0) start = x;
                    else if (!blocked && start >= 0)
                    {
                        runs.Add(new RectInt(start, y, x - start, 1));
                        start = -1;
                    }
                }
            }
            return runs;
        }

        static bool IsWall(TileType tile)
        {
            return tile != TileType.Door && TileRules.BlocksMove(tile, false);
        }
    }
}
