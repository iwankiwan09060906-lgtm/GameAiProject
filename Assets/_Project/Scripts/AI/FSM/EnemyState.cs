namespace GameAi
{
    // 적 상태 6가지(대사·HUD·미션·로그가 읽는 표시용 이름). 판단은 NullTrace EnemyAgent의 목표(EnemyGoal)가 하고,
    // NullTraceMapping.StateOf가 목표를 이 이름으로 바꾼다: 업무·복귀 → 순찰, 확인 → 조사, 수색 → 수색, 교전 준비 → 추격, 공격 → 교전
    public enum EnemyState { Patrol, Investigate, Chase, Engage, Search, Dead }
}
