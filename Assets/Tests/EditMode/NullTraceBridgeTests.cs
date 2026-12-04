using NUnit.Framework;
using UnityEngine;
using NT = NullTrace.AI;

namespace GameAi.Tests
{
    // 게임 ↔ NullTrace AI 변환 규칙(NullTraceMapping)을 확인한다. NullTrace 자체 동작은 NullTrace.AI 테스트가 맡는다
    public class NullTraceBridgeTests
    {
        [TestCase(0.05f, NT.LightLevel.Dark)]
        [TestCase(0.15f, NT.LightLevel.Dim)]
        [TestCase(0.49f, NT.LightLevel.Dim)]
        [TestCase(0.5f, NT.LightLevel.Bright)]
        public void LightLevelUsesDarkAndDimThresholds(float brightness, NT.LightLevel expected)
        {
            Assert.AreEqual(expected, NullTraceMapping.LightLevelOf(brightness, 0.15f, 0.5f));
        }

        [TestCase("SND_FOOTSTEP", NT.NoiseKind.Footstep)]
        [TestCase("SND_GUNSHOT", NT.NoiseKind.Gunshot)]
        [TestCase("SND_DOOR", NT.NoiseKind.Door)]
        [TestCase("SND_CAN", NT.NoiseKind.Impact)]
        [TestCase("SND_SCREAM", NT.NoiseKind.Impact)]
        public void SoundCodesMapToNoiseKinds(string code, NT.NoiseKind expected)
        {
            Assert.AreEqual(expected, NullTraceMapping.NoiseKindOf(code));
        }

        [TestCase(NT.EnemyGoal.Idle, EnemyState.Patrol)]
        [TestCase(NT.EnemyGoal.Patrol, EnemyState.Patrol)]
        [TestCase(NT.EnemyGoal.ReturnToPost, EnemyState.Patrol)]
        [TestCase(NT.EnemyGoal.ReturnToAnchor, EnemyState.Patrol)]
        [TestCase(NT.EnemyGoal.Inspect, EnemyState.Investigate)]
        [TestCase(NT.EnemyGoal.Search, EnemyState.Search)]
        [TestCase(NT.EnemyGoal.PrepareCombat, EnemyState.Chase)]
        [TestCase(NT.EnemyGoal.Attack, EnemyState.Engage)]
        public void GoalsMapToGameStates(NT.EnemyGoal goal, EnemyState expected)
        {
            Assert.AreEqual(expected, NullTraceMapping.StateOf(goal, false));
        }

        [Test]
        public void DeadOverridesAnyGoal()
        {
            Assert.AreEqual(EnemyState.Dead, NullTraceMapping.StateOf(NT.EnemyGoal.Attack, true));
        }

        [Test]
        public void ClueStrengthIsGameScoreOverGunshotPointsClamped()
        {
            Assert.AreEqual(0.5f, NullTraceMapping.ClueStrength(25f), 1e-5f);
            Assert.AreEqual(1f, NullTraceMapping.ClueStrength(80f));
            Assert.AreEqual(0f, NullTraceMapping.ClueStrength(-3f));
        }

        [Test]
        public void WallRunsMergeRowsAndSkipDoorsAndFloor()
        {
            // 0행: 벽 벽 문 벽 바닥 / 1행: 바닥 낮은엄폐 창문 바닥 벽
            var grid = new GridMap(5, 2);
            grid.SetTile(0, 0, TileType.Wall);
            grid.SetTile(1, 0, TileType.Wall);
            grid.SetTile(2, 0, TileType.Door);
            grid.SetTile(3, 0, TileType.Wall);
            grid.SetTile(1, 1, TileType.CoverLow);
            grid.SetTile(2, 1, TileType.Window);
            grid.SetTile(4, 1, TileType.Wall);

            var runs = NullTraceMapping.WallRuns(grid);

            CollectionAssert.AreEqual(new[]
            {
                new RectInt(0, 0, 2, 1),
                new RectInt(3, 0, 1, 1),
                new RectInt(1, 1, 2, 1),
                new RectInt(4, 1, 1, 1),
            }, runs);
        }
    }
}
