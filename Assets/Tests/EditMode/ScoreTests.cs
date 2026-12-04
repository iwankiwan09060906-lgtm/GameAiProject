using NUnit.Framework;

namespace GameAi.Tests
{
    // 클리어 점수·등급과 최고 점수 저장
    public class ScoreTests
    {
        readonly ScoreConfig c = new ScoreConfig();

        [Test]
        public void 빠르고_조용한_잠입은_S등급이고_어려움은_배율이_붙는다()
        {
            // 1000 + 시간 2000 + 무발각 1000 + 무처치 500 + 체력 100×5
            int normal = ScoreRules.Compute(c, "steal", 30f, 60f, 0, 0, 10, 100f, "normal");
            Assert.AreEqual(5000, normal);
            Assert.AreEqual("S", ScoreRules.Grade(c, normal));
            Assert.AreEqual(7500, ScoreRules.Compute(c, "steal", 30f, 60f, 0, 0, 10, 100f, "hard"));
        }

        [Test]
        public void 느리고_시끄러운_소탕은_C등급이다()
        {
            // 목표 시간 2배 넘김 → 시간 0, 발각 2회 → 0, 소탕은 무처치 보너스 없음, 체력 50×5
            int score = ScoreRules.Compute(c, "eliminate", 130f, 60f, 2, 10, 10, 50f, "normal");
            Assert.AreEqual(1250, score);
            Assert.AreEqual("C", ScoreRules.Grade(c, score));
            Assert.AreEqual(1000, ScoreRules.Compute(c, "eliminate", 130f, 60f, 2, 10, 10, 50f, "easy"));
        }

        [Test]
        public void 시간_보너스는_중간에서_직선으로_줄어든다()
        {
            // 비율 1.25 → 2000 × (2 − 1.25) / 1.5 = 1000
            int score = ScoreRules.Compute(c, "eliminate", 75f, 60f, 5, 0, 0, 0f, "normal");
            Assert.AreEqual(2000, score);
            Assert.AreEqual("A", ScoreRules.Grade(c, 3500));
            Assert.AreEqual("B", ScoreRules.Grade(c, 3499));
        }

        [Test]
        public void 기록을_못_깨도_더_높은_점수는_남는다()
        {
            var save = new SaveData();
            Assert.IsTrue(save.Submit(new MissionRecord { map = "map_01", clear_time_s = 50f, score = 3000 }));
            Assert.IsFalse(save.Submit(new MissionRecord { map = "map_01", clear_time_s = 60f, score = 4000 }));
            Assert.AreEqual(50f, save.Find("map_01", "normal").clear_time_s);
            Assert.AreEqual(4000, save.Find("map_01", "normal").score);
            Assert.IsTrue(save.Submit(new MissionRecord { map = "map_01", clear_time_s = 40f, score = 1000 }));
            Assert.AreEqual(4000, save.Find("map_01", "normal").score);
        }
    }
}
