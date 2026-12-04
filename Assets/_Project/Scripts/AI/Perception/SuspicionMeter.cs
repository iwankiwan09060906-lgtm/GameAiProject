using System.Collections.Generic;
using UnityEngine;

namespace GameAi
{
    // 적 AI의 현재 긴장도 상태 (6단계: 평상 -> 주의 -> 수색 -> 적극 수색 -> 교전 준비 -> 높은 위협)
    public enum Tension { Calm, Caution, Searching, ActiveSearch, CombatReady, HighThreat }

    // [단서 메모장 1쪽] 적이 보고 들은 '사건 1건'에 대한 기억 데이터
    public sealed class ClueRecord
    {
        public int EventId;      // 사건 고유 번호 (같은 사건을 중복으로 의심하지 않기 위해 구분용)
        public string Code;      // 사건 종류 코드 (예: "SND_FOOTSTEP" 발소리, "CLU_BODY" 시체 등)
        public Vector2 Position; // 사건이 발생한 위치 좌표
        public float Value;      // 이 단서가 처음에 준 원래 의심 점수
        public float Remaining;  // 시간이 지나면서 깎이고 현재 남아있는 의심 점수
        public float ExpiresAt;  // 이 기억이 완전히 잊히는 유통기한(게임 시간 기준)
        public bool Direct;      // 남에게 무전으로 들은 게 아니라 내가 직접 보고 들었는지 여부
        public bool Sight;       // 소리가 아니라 '눈으로 직접 본' 단서인지 여부 (눈으로 본 게 더 중요함)
        public float Time;       // 마지막으로 이 사건을 인지한 시간
        public bool Handled;     // 적이 해당 위치에 가서 이미 조사를 마쳤는지 여부 (true면 조사 완료)
    }

    // [적의 의심도 관리기]
    // 전체 의심도(0~100점) = 현재 기억하고 있는 모든 단서들의 남은 점수(Remaining) 합계
    public sealed class SuspicionMeter
    {
        // 적이 머릿속에 동시에 기억할 수 있는 단서는 최대 16개까지 (너무 많아지면 옛날/약한 기억부터 잊음)
        public const int MaxRecords = 16;

        // 단서 기억들을 담아두는 리스트
        readonly List<ClueRecord> records = new List<ClueRecord>();
        // 가장 최근에 새로운 단서를 발견한 시간 (조용한 시간이 얼마나 흘렀는지 재기 위함)
        float lastAddTime = float.NegativeInfinity;
        // 현재 플레이어를 확실히 발각(시야 게이지 100 달성)했는지 여부
        bool detected;
        // 발각 상태일 때 보장되는 최소 의심도 점수 (기본 90점)
        float detectedFloor = 90f;

        // 외부에서 단서 목록을 읽기 전용으로 볼 수 있게 공개
        public IReadOnlyList<ClueRecord> Records { get { return records; } }

        // 현재 총 의심도 점수 (0 ~ 100점) 계산 프로퍼티
        public float Value
        {
            get
            {
                // 기억 속 모든 단서의 남은 점수를 다 더함
                float sum = 0f;
                foreach (ClueRecord r in records) sum += r.Remaining;

                // 만약 플레이어를 이미 확실히 발견했다면, 점수가 최소 detectedFloor(90점) 이상은 되도록 보장
                if (detected) sum = Mathf.Max(sum, detectedFloor);

                // 총점이 100점을 넘지 않도록 100으로 잘라서 반환
                return Mathf.Min(100f, sum);
            }
        }

        // 플레이어 발각 상태 및 최소 보장 점수 설정
        public void SetDetected(bool value, float floor)
        {
            detected = value;
            detectedFloor = floor;
        }

        // [단서 추가] 새로운 사건을 인지했을 때 호출
        // 반환값: 완전히 새로운 사건이면 true / 이미 알던 사건이면 false
        public bool Add(int eventId, string code, Vector2 position, float value, float now, float lifetime, bool direct, bool sight)
        {
            if (value < 0f) value = 0f; // 의심 점수가 음수가 되지 않게 방어

            // 1. 이미 머릿속에 있는 똑같은 사건(eventId)인지 먼저 찾아봄 (중복 방지)
            ClueRecord existing = Find(eventId);
            if (existing != null)
            {
                // 새 점수가 기존 점수보다 작거나 같으면 무시 (예: 내가 직접 봤는데 뒤늦게 동료가 무전으로 또 알려준 경우)
                if (value <= existing.Value) return false;

                // 새 점수가 더 크다면(예: 무전으로 들었던 사건을 내가 직접 눈으로 확인함), 기존 감쇠 비율을 유지한 채 점수 업그레이드
                float ratio = existing.Value > 0f ? existing.Remaining / existing.Value : 1f;
                existing.Value = value;
                existing.Remaining = value * ratio;
                existing.Direct |= direct; // 직접 목격 여부 갱신
                lastAddTime = now;         // 최근 자극 시간 갱신
                return false;              // 기존 사건 갱신이므로 새 사건(true)은 아님
            }

            // 2. 기억 용량(16개)이 꽉 찼다면 가장 쓸모없는 기억 1개를 지워서 자리를 만듦
            if (records.Count >= MaxRecords) RemoveWeakest();

            // 3. 새 단서 기억을 리스트에 추가
            records.Add(new ClueRecord
            {
                EventId = eventId,
                Code = code,
                Position = position,
                Value = value,
                Remaining = value, // 처음엔 원래 점수 그대로 시작
                // 수명(lifetime)이 음수면 영구 지속(무한대), 아니면 현재 시간 + 수명 뒤에 만료
                ExpiresAt = lifetime < 0f ? float.PositiveInfinity : now + lifetime,
                Direct = direct,
                Sight = sight,
                Time = now,
            });
            lastAddTime = now; // 방금 단서를 얻었으니 시간 기록
            return true;       // 새로운 사건 추가 완료!
        }

        // [단서 점수 누적] 플레이어가 시야 끝자락에서 계속 움직이는 것처럼, 같은 사건이 실시간으로 계속 쌓일 때 사용
        public void Accumulate(int eventId, float amount, float cap, float now, Vector2 position)
        {
            ClueRecord r = Find(eventId);
            if (r == null) return;

            // 최대 한도(cap)를 넘지 않는 선에서만 추가할 점수 계산
            float add = Mathf.Min(amount, Mathf.Max(0f, cap - r.Value));
            r.Value += add;
            r.Remaining += add;
            r.Position = position; // 움직인 최신 위치로 좌표 갱신
            r.Time = now;
            if (add > 0f) lastAddTime = now;
        }

        // 사건 번호(eventId)로 기억 속 단서 찾기
        public ClueRecord Find(int eventId)
        {
            foreach (ClueRecord r in records)
                if (r.EventId == eventId) return r;
            return null;
        }

        // [기억 비우기] 16개가 꽉 찼을 때 가장 중요도가 떨어지는 단서 1개 삭제
        void RemoveWeakest()
        {
            int weakest = 0; // 일단 0번 단서가 가장 약하다고 가정
            for (int i = 1; i < records.Count; i++)
            {
                // 우선순위 1: 이미 가서 조사를 마친(Handled == true) 단서를 1순위로 지움
                // 우선순위 2: 둘 다 조사 여부가 같다면 남은 점수(Remaining)가 더 적은 단서를 지움
                bool a = records[i].Handled, b = records[weakest].Handled;
                if (a != b ? a : records[i].Remaining < records[weakest].Remaining) weakest = i;
            }
            records.RemoveAt(weakest); // 선택된 가장 약한 단서 삭제
        }

        // [매 프레임 시간 경과 처리] 오래된 기억 삭제 및 조용할 때 의심도 서서히 감소(감쇠)
        public void Tick(float now, float dt, SuspicionConfig config)
        {
            // 1. 유통기한(ExpiresAt)이 지난 단서는 즉시 기억에서 삭제
            records.RemoveAll(r => now >= r.ExpiresAt);

            // 2. 마지막으로 단서를 얻은 뒤 '조용한 대기 시간(quiet_s, 예: 3초)'이 아직 안 지났으면 점수를 깎지 않고 유지
            if (now - lastAddTime < config.quiet_s) return;

            // 3. 현재 남은 총점 계산 (0점이면 더 깎을 게 없으니 종료)
            float total = 0f;
            foreach (ClueRecord r in records) total += r.Remaining;
            if (total <= 0f) return;

            // 4. 이번 프레임에 깎을 총 점수 계산 (초당 감쇠량 * 경과 시간)
            float decay = Mathf.Min(total, config.decay_per_s * dt);

            // 5. 각 단서가 차지하는 비중(r.Remaining / total)에 맞춰 공평하게 점수를 조금씩 깎음
            foreach (ClueRecord r in records)
                r.Remaining = Mathf.Max(0f, r.Remaining - decay * (r.Remaining / total));
        }

        // [가장 먼저 조사하러 갈 단서 고르기] 아직 조사 안 한 단서 중 최우선 목표 1개 반환
        public ClueRecord BestClue(Vector2 from)
        {
            ClueRecord best = null;
            foreach (ClueRecord r in records)
            {
                if (r.Handled) continue; // 이미 조사 끝난 곳은 패스
                if (best == null || Better(r, best, from)) best = r;
            }
            return best;
        }

        // 두 단서(a와 b) 중 어느 쪽을 먼저 조사해야 더 합리적인지 비교 (a가 더 급하면 true)
        static bool Better(ClueRecord a, ClueRecord b, Vector2 from)
        {
            // 1순위: 소리로 들은 것보다 '눈으로 직접 본(Sight)' 단서가 무조건 우선
            if (a.Sight != b.Sight) return a.Sight;

            // 2순위: 둘 다 눈으로 본 거라면 '가장 최근(Time)'에 본 쪽이 우선
            if (a.Sight) return a.Time > b.Time;

            // 3순위: 의심 점수(Remaining)가 더 큰 쪽이 우선
            if (!Mathf.Approximately(a.Remaining, b.Remaining)) return a.Remaining > b.Remaining;

            // 4순위: 점수까지 똑같다면 내 현재 위치(from)에서 '거리가 더 가까운' 쪽이 우선 (제곱 거리 비교로 최적화)
            return Vector2.SqrMagnitude(a.Position - from) < Vector2.SqrMagnitude(b.Position - from);
        }

        // 특정 사건 위치를 조사 완료했다고 도장 찍기
        public void MarkHandled(int eventId)
        {
            ClueRecord r = Find(eventId);
            if (r != null) r.Handled = true;
        }

        // 모든 기억과 발각 상태 초기화
        public void Clear()
        {
            records.Clear();
            detected = false;
        }

        // [긴장도 단계 계산] 현재 의심 점수(0~100)와 기준표(bands, 예: [10, 30, 50, 70, 90])를 비교해 0~5단계 판정
        public static Tension TensionOf(float value, float[] bands)
        {
            int level = 0; // 기본 0단계 (평상)
            for (int i = 0; i < bands.Length && i < 5; i++)
                if (value >= bands[i]) level = i + 1; // 기준 점수를 넘을 때마다 긴장도 1단계씩 상승
            return (Tension)level;
        }

        // [한글 변환] 긴장도 Enum 값을 Qwen AI 프롬프트나 UI에 넘길 한글 단어로 변환
        public static string TensionKo(Tension t)
        {
            switch (t)
            {
                case Tension.Caution: return "주의";
                case Tension.Searching: return "수색";
                case Tension.ActiveSearch: return "적극 수색";
                case Tension.CombatReady: return "교전 준비";
                case Tension.HighThreat: return "높은 위협";
                default: return "평상";
            }
        }
    }
}