using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace GameAi
{
    /// <summary>
    /// LLM(예: Qwen)에 전달할 NPC의 현재 상황(맥락) 정보를 담는 데이터 클래스입니다.
    /// 환각(Hallucination)이나 불필요한 정보 노출을 막기 위해 좌표·체력 수치 등 원시 숫자 대신
    /// 추상화된 한국어 구간값(예: "가까움", "부상")만 저장합니다.
    /// </summary>
    public sealed class BarkContext
    {
        // --- 1. 사건(이벤트) 발생 정보 ---
        public string Event = "";        // 발생한 사건 (예: "발소리 감지", "시체 발견")
        public string Category = "";     // 사건 분류 (예: "청각", "시각", "전투")
        public string Route = "직접";    // 인지 경로 (예: "직접", "무전", "동료 전파")
        public string Direction = "";    // 사건 발생 방향 ("앞", "뒤", "왼쪽", "오른쪽")
        public string Distance = "";     // 사건 발생 거리 ("가까움", "중간", "멀음")
        public string When = "";         // 사건 발생 시점 ("방금", "조금 전", "오래 전")
        public string Repeat = "처음";   // 동일/유사 사건 반복 횟수 ("처음", "두 번째", "여러 번")
        
        // 상황에 따라 유동적으로 추가되는 세부 정보 목록 (예: ("동료 이름", "김철수"))
        public readonly List<KeyValuePair<string, string>> Detail = new List<KeyValuePair<string, string>>();

        // --- 2. NPC 상태 및 페르소나 정보 ---
        public string Role = "";         // 직책/역할 (예: "경비병", "정찰병")
        public string Persona = "";      // 성격 키워드 (예: "신중함", "다혈질")
        public string PersonaStyle = ""; // 말투 스타일 지침
        public string Task = "";         // 현재 수행 중인 임무 ("순찰", "수색", "교전 준비" 등)
        public string Tension = "";      // 현재 긴장도 단계
        public string Body = "";         // 신체/체력 상태 ("멀쩡", "부상", "위독")
        public string Allies = "";       // 주변 아군 수 ("없음", "한 명", "여럿")

        // --- 3. 주변 환경 및 경계 태세 ---
        public string Place = "";        // 현재 위치 구역명 (예: "창고", "정문")
        public string Light = "";        // 주변 밝기 상태 (예: "어두움", "밝음")
        public string Wind = "";         // 날씨/바람 상태
        public string Alert = "";        // 전체 부대/구역 경계 단계 ("평상", "경계", "전투")

        // --- 4. 대사 이력 및 기본값 ---
        public readonly List<string> Recent = new List<string>(); // 대사 중복 방지를 위한 최근 출력 대사 목록
        public string DefaultEmotion = "의심";                    // 감정 파싱 실패 시 사용할 기본 감정

        // =========================================================================
        // 수치 데이터를 자연어 구간값으로 변환하는 정적 헬퍼 메서드들
        // =========================================================================

        /// <summary>
        /// NPC가 바라보는 방향(facing)을 기준으로 목표 지점(to)의 상대 방향을 반환합니다.
        /// </summary>
        public static string DirectionOf(Vector2 facing, Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            // 거리가 너무 가깝거나 방향 벡터가 유효하지 않으면 기본값 "앞" 반환
            if (d.sqrMagnitude < 1e-4f || facing.sqrMagnitude < 1e-6f) return "앞";

            // Unity 2D에서 SignedAngle은 반시계 방향(왼쪽)이 양수(+), 시계 방향(오른쪽)이 음수(-)
            float angle = Vector2.SignedAngle(facing, d);
            if (Mathf.Abs(angle) <= 45f) return "앞";
            if (Mathf.Abs(angle) >= 135f) return "뒤";
            return angle > 0f ? "왼쪽" : "오른쪽";
        }

        /// <summary>거리(미터)를 3단계 구간 문자열로 변환</summary>
        public static string DistanceOf(float meters) { return meters < 4f ? "가까움" : meters <= 10f ? "중간" : "멀음"; }

        /// <summary>경과 시간(초)을 시점 표현으로 변환</summary>
        public static string WhenOf(float ageSeconds) { return ageSeconds < 2f ? "방금" : ageSeconds < 10f ? "조금 전" : "오래 전"; }

        /// <summary>이전 발생 횟수를 빈도 표현으로 변환</summary>
        public static string RepeatOf(int previous) { return previous <= 0 ? "처음" : previous == 1 ? "두 번째" : "여러 번"; }

        /// <summary>체력 비율(0.0 ~ 1.0)을 신체 상태 문자열로 변환</summary>
        public static string BodyOf(float hpRatio) { return hpRatio >= 0.7f ? "멀쩡" : hpRatio >= 0.3f ? "부상" : "위독"; }

        /// <summary>주변 동료 인원수를 구간 문자열로 변환</summary>
        public static string AlliesOf(int count) { return count <= 0 ? "없음" : count == 1 ? "한 명" : "여럿"; }

        /// <summary>AI 상태 머신(EnemyState)과 이동 여부에 따른 현재 업무 문자열 반환</summary>
        public static string TaskOf(EnemyState state, bool moving, bool returning)
        {
            switch (state)
            {
                case EnemyState.Investigate: return "확인";
                case EnemyState.Search: return "수색";
                case EnemyState.Chase:
                case EnemyState.Engage: return "교전 준비";
                default: return returning ? "복귀" : moving ? "순찰" : "초소 대기";
            }
        }

        /// <summary>경계 레벨 숫자를 경계 상태 문자열로 변환</summary>
        public static string AlertOf(int level) { return level >= 2 ? "전투" : level == 1 ? "경계" : "평상"; }

        // =========================================================================
        // 캐싱, 조회 및 JSON 직렬화 메서드
        // =========================================================================

        /// <summary>
        /// 동일한 맥락에서 생성된 대사를 재사용하기 위한 캐시 키를 조합합니다.
        /// </summary>
        public string CacheKey(string code)
        {
            return code + "|" + Route + "|" + Direction + "|" + Distance + "|" + Repeat + "|" + Task + "|" + Tension + "|" + Persona;
        }

        /// <summary>
        /// Detail 리스트에서 특정 키에 해당하는 값을 찾아 반환합니다. (없으면 null)
        /// </summary>
        public string DetailValue(string key)
        {
            foreach (var kv in Detail)
                if (kv.Key == key) return kv.Value;
            return null;
        }

        /// <summary>
        /// 외부 JSON 라이브러리 없이 StringBuilder로 직접 LLM 프롬프트용 JSON 문자열을 생성합니다.
        /// </summary>
        public string ToJson()
        {
            var sb = new StringBuilder("{");
            Field(sb, "사건", Event);
            Field(sb, "분류", Category);
            Field(sb, "알게 된 경로", Route);
            if (!string.IsNullOrEmpty(Direction)) Field(sb, "방향", Direction); // 방향이 있을 때만 포함
            Field(sb, "거리", Distance);
            Field(sb, "시점", When);
            Field(sb, "반복", Repeat);

            // 세부 정보(Detail)를 중첩 JSON 객체("세부":{...})로 직렬화
            sb.Append("\"세부\":{");
            for (int i = 0; i < Detail.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Quote(Detail[i].Key)).Append(':').Append(Quote(Detail[i].Value));
            }
            sb.Append("},");

            Field(sb, "역할", Role);
            Field(sb, "성격", Persona);
            Field(sb, "업무", Task);
            Field(sb, "긴장도", Tension);
            Field(sb, "몸 상태", Body);
            Field(sb, "주변 동료", Allies);
            Field(sb, "장소", Place);
            Field(sb, "밝기", Light);
            Field(sb, "바람", Wind);
            Field(sb, "전체 경계", Alert);

            // 최근 대사 목록을 JSON 배열("최근 대사":[...])로 직렬화
            sb.Append("\"최근 대사\":[");
            for (int i = 0; i < Recent.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Quote(Recent[i]));
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>JSON의 "키":"값", 형태를 StringBuilder에 추가하는 내부 헬퍼</summary>
        static void Field(StringBuilder sb, string key, string value)
        {
            sb.Append(Quote(key)).Append(':').Append(Quote(value ?? "")).Append(',');
        }

        /// <summary>
        /// 문자열을 큰따옴표로 감싸고 JSON 규칙에 맞게 특수문자 및 제어문자를 이스케이프 처리합니다.
        /// </summary>
        public static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        // ASCII 제어 문자(0x20 미만)는 \uXXXX 유니코드 이스케이프로 변환
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }

    /// <summary>
    /// LLM(Qwen)이 생성한 대사를 후처리하고 게임 규칙에 맞는지 검증하는 정적 유틸리티 클래스입니다.
    /// 검증 중 하나라도 실패하면 사유 코드를 반환하여 하드코딩된 기본 대사로 폴백(Fallback)하도록 합니다.
    /// </summary>
    public static class BarkValidator
    {
        // 허용되는 감정 태그 목록
        public static readonly string[] Emotions = { "의심", "놀람", "긴장", "분노", "안도" };

        // 대사 속 방향 표현과 실제 방향 매핑 테이블.
        // 한 글자("뒤")만 검사하면 "뒤져" 같은 일반 단어까지 오탐지하므로 2글자 이상 표현만 검사함.
        static readonly string[,] Directions = { 
            { "왼쪽", "왼쪽" }, { "오른쪽", "오른쪽" }, 
            { "뒤쪽", "뒤" }, { "뒤에서", "뒤" }, 
            { "앞쪽", "앞" }, { "앞에서", "앞" } 
        };

        // 대사에 직접 언급되면 안 되는 구체적 무기명 (환각 및 설정 충돌 방지)
        static readonly string[] WeaponWords = { "권총", "소총", "소음권총", "AR-30", "P-9", "라이플", "샷건" };

        // 대사에 임의로 사용하면 안 되는 군대 계급 호칭 목록
        static readonly string[] Ranks = { "이병", "일병", "상병", "병장", "하사", "중사", "상사", "소위", "중위", "대위" };

        /// <summary>
        /// LLM 원본 응답에서 추론 과정(<think>...</think>)과 앞뒤 따옴표·공백을 제거하여 순수 대사만 추출합니다.
        /// </summary>
        public static string Clean(string raw)
        {
            if (raw == null) return "";
            string s = raw;

            // 추론 모델(Qwen 등)이 출력하는 <think> 블록이 있다면 닫는 태그 이후의 내용만 취함
            int think = s.IndexOf("</think>", System.StringComparison.Ordinal);
            if (think >= 0) s = s.Substring(think + 8);

            s = s.Replace("<think>", "").Trim();
            // 각종 따옴표 및 괄호류 제거
            s = s.Trim('"', '\'', '“', '”', '‘', '’', '「', '」').Trim();
            return s;
        }

        /// <summary>
        /// 유니코드 결합 문자 등을 고려하여 실제 화면에 표시되는 글자 수(텍스트 요소 개수)를 반환합니다.
        /// </summary>
        public static int Length(string s) { return new StringInfo(s ?? "").LengthInTextElements; }

        /// <summary>
        /// 중복 대사 비교를 위해 문장부호와 공백을 제거하고 문자·숫자만 남깁니다.
        /// </summary>
        public static string Normalize(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "")
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        /// <summary>문자가 한글 완성형(가~힣) 또는 자모(ㄱ~ㅣ)인지 판별합니다.</summary>
        static bool IsHangul(char c) { return c >= 0xAC00 && c <= 0xD7A3 || c >= 0x3131 && c <= 0x318E; }

        /// <summary>
        /// 생성된 대사가 모든 게임 규칙을 통과하는지 검사합니다.
        /// 통과 시 "OK", 실패 시 구체적인 실패 사유 코드를 반환합니다.
        /// </summary>
        public static string Validate(string line, BarkContext context, IList<string> bannedWords, IList<string> recentNpc, IList<string> recentGlobal)
        {
            // 1. 빈 문자열 및 줄바꿈 검사
            if (string.IsNullOrEmpty(line)) return "EMPTY";
            if (line.IndexOf('\n') >= 0 || line.IndexOf('\r') >= 0) return "MULTI_LINE";
            
            // 2. 대사 길이 제한 (20자 초과 시 말풍선 UI 초과 방지)
            if (Length(line) > 20) return "TOO_LONG";

            // 3. 한국어 비율 및 외래어/숫자 혼입 검사
            // 동료 이름(콜사인)에는 영어나 숫자가 포함될 수 있으므로 검사 대상에서 먼저 제외
            string callsign = context.DetailValue("동료 이름") ?? "";
            string withoutName = callsign.Length > 0 ? line.Replace(callsign, "") : line;
            int letters = 0, hangul = 0;
            foreach (char c in withoutName)
            {
                if (char.IsDigit(c)) return "NOT_KOREAN";                 // 숫자 포함 금지
                if (c < 128 && char.IsLetter(c)) return "NOT_KOREAN";     // 영문 알파벳 포함 금지
                if (char.IsLetter(c)) letters++;
                if (IsHangul(c)) hangul++;
            }
            // 전체 문자 중 한글 비율이 60% 미만이면 한자·일본어 등 외국어 혼입으로 간주
            if (letters > 0 && hangul < letters * 0.6f) return "NOT_KOREAN";

            // 4. 정보 누출(LEAK) 및 환각 검사
            // 실제 상황(context.Direction)과 다른 방향을 언급하면 실패
            for (int i = 0; i < Directions.GetLength(0); i++)
                if (withoutName.Contains(Directions[i, 0]) && Directions[i, 1] != context.Direction) return "LEAK";
            // 금지된 무기명이나 계급을 임의로 지어내어 말하면 실패
            foreach (string w in WeaponWords)
                if (withoutName.Contains(w)) return "LEAK";
            foreach (string r in Ranks)
                if (withoutName.Contains(r)) return "LEAK";

            // 5. 금칙어(욕설/비속어 등) 포함 여부 검사
            if (bannedWords != null)
                foreach (string b in bannedWords)
                    if (!string.IsNullOrEmpty(b) && line.IndexOf(b, System.StringComparison.OrdinalIgnoreCase) >= 0) return "BANNED";

            // 6. 최근 대사 중복 검사 (문장부호/띄어쓰기만 바꾼 유사 대사도 차단)
            string n = Normalize(line);
            if (recentNpc != null)
                foreach (string r in recentNpc) if (Normalize(r) == n) return "REPEAT";
            if (recentGlobal != null)
                foreach (string r in recentGlobal) if (Normalize(r) == n) return "REPEAT";

            return "OK";
        }

        /// <summary>
        /// LLM이 반환한 감정 태그가 허용된 5가지(Emotions) 중 하나인지 확인하고,
        /// 유효하지 않으면 기본 감정(fallback)으로 보정합니다.
        /// </summary>
        public static string FixEmotion(string emotion, string fallback)
        {
            foreach (string e in Emotions)
                if (e == emotion) return e;
            return fallback;
        }
    }
}