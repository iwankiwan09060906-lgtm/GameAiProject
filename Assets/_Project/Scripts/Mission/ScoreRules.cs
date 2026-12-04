using System;
using UnityEngine;

namespace GameAi
{
    // 클리어 점수와 등급. 수치는 game.json "score"(ScoreConfig). 기록 비교(RecordRules)와 별개인 표시용 점수다
    public static class ScoreRules
    {
        // 성공한 판의 점수. 실패는 0
        public static int Compute(ScoreConfig c, string mission, float clearTimeS, float targetTimeS,
            int detections, int kills, int totalEnemies, float hp, string difficulty)
        {
            if (c == null) c = new ScoreConfig();
            float score = c.base_points;

            // 목표 시간의 time_full_ratio 배 안이면 만점, time_zero_ratio 배를 넘기면 0, 그 사이는 직선
            if (targetTimeS > 0f)
            {
                float ratio = clearTimeS / targetTimeS;
                float span = Mathf.Max(0.01f, c.time_zero_ratio - c.time_full_ratio);
                score += c.time_max * Mathf.Clamp01((c.time_zero_ratio - ratio) / span);
            }

            // 잠입: 발각 횟수마다 정한 보너스(배열을 넘으면 0)
            if (c.stealth_bonus != null && detections >= 0 && detections < c.stealth_bonus.Length)
                score += c.stealth_bonus[detections];

            // 소탕이 아닌 미션은 덜 죽일수록 보너스
            if (mission != "eliminate" && totalEnemies > 0)
                score += c.ghost_max * Mathf.Clamp01(1f - (float)kills / totalEnemies);

            score += Mathf.Max(0f, hp) * c.hp_points;
            return Mathf.RoundToInt(score * DifficultyMult(c, difficulty));
        }

        public static float DifficultyMult(ScoreConfig c, string difficulty)
        {
            switch (difficulty)
            {
                case "easy": return c.mult_easy;
                case "hard": return c.mult_hard;
                default: return c.mult_normal;
            }
        }

        // S / A / B / C
        public static string Grade(ScoreConfig c, int score)
        {
            if (c == null) c = new ScoreConfig();
            if (score >= c.grade_s) return "S";
            if (score >= c.grade_a) return "A";
            if (score >= c.grade_b) return "B";
            return "C";
        }
    }

    [Serializable]
    public class ScoreConfig
    {
        public float base_points = 1000f;
        public float time_max = 2000f;
        // 목표 시간 대비 비율: 이 안이면 시간 점수 만점, 이 이상이면 0
        public float time_full_ratio = 0.5f;
        public float time_zero_ratio = 2f;
        // 발각 0회, 1회, ... 보너스
        public float[] stealth_bonus = { 1000f, 500f };
        public float ghost_max = 500f;
        public float hp_points = 5f;
        public float mult_easy = 0.8f;
        public float mult_normal = 1f;
        public float mult_hard = 1.5f;
        public int grade_s = 4500;
        public int grade_a = 3500;
        public int grade_b = 2500;
    }
}
