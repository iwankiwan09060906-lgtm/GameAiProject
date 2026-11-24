using System;
using System.Collections.Generic;

namespace GameAi
{
    /// <summary>
    /// 외부 설정 파일(barks.json)에서 로드되는 대사 시스템의 전체 설정 데이터 클래스입니다.
    /// 파일이 없거나 일부 키가 누락된 경우 코드에 정의된 기본값(Default)을 사용합니다.
    /// </summary>
    [Serializable]
    public class BarkConfig
    {
        public int version = 1; // 설정 데이터 스키마 버전

        // 상황별 기본 대사 목록 (LLM 생성 실패·타임아웃·검증 탈락 시 사용되는 안전장치)
        public BarkEntry[] barks = DefaultBarks();

        // 선택적 키([OptionalKey]): JSON에 없어도 기본 성격 목록으로 자동 초기화됨
        [OptionalKey] public PersonaDef[] personas = DefaultPersonas();

        // LLM이 제4의 벽을 깨는 메타 발언을 하지 못하도록 차단하는 기본 금칙어 목록
        [OptionalKey] public string[] banned_words = { "AI", "모델", "플레이어", "게임" };

        /// <summary>
        /// JSON 설정이 없을 때 사용할 상황별 기본(Fallback) 대사 세트를 생성합니다.
        /// </summary>
        static BarkEntry[] DefaultBarks()
        {
            return new[]
            {
                new BarkEntry { when = "investigate_noise", lines = new[] { "뭐지, 방금 그 소리?", "누구 있어?" }, emotion = "의심" },
                new BarkEntry { when = "investigate_sight", lines = new[] { "저기... 뭐가 움직였나?", "잘못 봤나?" }, emotion = "의심" },
                new BarkEntry { when = "detect", lines = new[] { "저기 있다!", "침입자다!", "거기 서!" }, emotion = "놀람" },
                new BarkEntry { when = "hit", lines = new[] { "윽!", "맞았다!" }, emotion = "분노" },
                new BarkEntry { when = "reload", lines = new[] { "장전 중! 엄호해!" }, emotion = "긴장" },
                new BarkEntry { when = "lost", lines = new[] { "어디 숨었어...", "놓쳤다, 찾아!" }, emotion = "긴장" },
                new BarkEntry { when = "search_end", lines = new[] { "기분 탓인가.", "아무도 없군." }, emotion = "안도" },
                new BarkEntry { when = "alert_received", lines = new[] { "연락 받았다, 간다." }, emotion = "긴장" },
            };
        }

        /// <summary>
        /// JSON 설정이 없을 때 사용할 기본 NPC 성격(페르소나) 프리셋을 생성합니다.
        /// </summary>
        static PersonaDef[] DefaultPersonas()
        {
            return new[]
            {
                new PersonaDef { id = "veteran", label = "결단한 고참", style = "짧고 단정적, 명령조" },
                new PersonaDef { id = "rookie", label = "겁 많은 신참", style = "더듬거림, 혼잣말 많음" },
                new PersonaDef { id = "grumpy", label = "투덜이", style = "짜증, 귀찮음" },
                new PersonaDef { id = "cautious", label = "신중한 감시병", style = "차분, 상황 보고조" },
            };
        }

        /// <summary>
        /// 성격 ID(예: "veteran")로 일치하는 PersonaDef 객체를 찾아 반환합니다. (없으면 null)
        /// </summary>
        public PersonaDef FindPersona(string id)
        {
            if (personas != null)
                foreach (PersonaDef p in personas)
                    if (p.id == id) return p;
            return null;
        }
    }

    /// <summary>
    /// 특정 상황과 조건에 매핑되는 개별 대사 묶음 정의입니다.
    /// </summary>
    [Serializable]
    public class BarkEntry
    {
        // 발화 트리거: 일반 상태 계기("investigate_noise") 또는 세부 이벤트 코드("SND_DOOR" 등)
        public string when = "";

        // 해당 조건에서 출력할 수 있는 대사 후보 배열
        public string[] lines = new string[0];

        // 대사와 함께 재생할 NPC 표정/감정 태그 ("의심", "놀람", "긴장", "분노", "안도")
        public string emotion = "";

        // 적용될 긴장도 조건 ("평상", "주의" 등 한국어 구간명, "any"면 모든 긴장도에서 허용)
        public string tension = "any";

        // 적용될 성격 조건 (PersonaDef.id, "any"면 모든 성격에서 허용)
        public string persona = "any";

        // 대사 출처 구분 ("manual": 수동 작성 대사 / "pregen": LLM 사전 생성 대사)
        public string source = "manual";
    }

    /// <summary>
    /// NPC의 성격과 말투 스타일을 정의하는 데이터 클래스입니다.
    /// LLM 프롬프트 생성 및 기본 대사 필터링의 기준으로 쓰입니다.
    /// </summary>
    [Serializable]
    public class PersonaDef
    {
        public string id = "veteran";         // 내부 식별용 영문 ID
        public string label = "결단한 고참";  // LLM 컨텍스트("성격")에 전달될 한국어 명칭
        public string style = "";             // LLM에게 지시할 말투/어조 가이드
    }

    /// <summary>
    /// LLM 대사를 사용할 수 없을 때 규칙 기반으로 적절한 기본 대사를 선택하는 순수(Pure) 정적 클래스입니다.
    /// 전역 난수 대신 주입받은 연출 난수원(RandomSource)을 사용하여 시뮬레이션 재현성을 보장합니다.
    /// </summary>
    public static class BarkFallback
    {
        /// <summary>
        /// 세부 이벤트 코드(예: "SND_DOOR", "SIG_INTRUDER")에 전용 대사가 없을 경우,
        /// 이를 포괄하는 상위 상태 계기(예: "investigate_noise", "detect")로 치환합니다.
        /// </summary>
        public static string Alias(string when)
        {
            if (when == null) return null;
            if (when == "SIG_INTRUDER") return "detect";
            if (when == "SIG_GLIMPSE") return "investigate_sight";
            if (when == "CLU_RADIO_HELP") return "alert_received";

            // "SND_"로 시작하는 모든 소리 단서는 청각 조사 대사로 연결
            if (when.StartsWith("SND_", StringComparison.Ordinal)) return "investigate_noise";

            // "SIG_"(시각) 또는 "CLU_"(단서)로 시작하는 나머지는 시각 조사 대사로 연결
            if (when.StartsWith("SIG_", StringComparison.Ordinal) || when.StartsWith("CLU_", StringComparison.Ordinal))
                return "investigate_sight";

            return null;
        }

        /// <summary>
        /// 현재 상황(when, tensionKo, persona)에 가장 잘 맞는 기본 대사 한 줄과 감정을 뽑아 반환합니다.
        /// 우선순위: [1순위: 정확한 코드 + 전용 성격/긴장도] -> [2순위: 정확한 코드 + 범용(any)]
        ///          -> [3순위: 상위 별칭(Alias) + 전용 성격/긴장도] -> [4순위: 상위 별칭(Alias) + 범용(any)]
        /// </summary>
        public static string Pick(BarkConfig config, string when, string tensionKo, string persona, IList<string> recent, RandomSource rng, out string emotion)
        {
            emotion = "";
            var candidates = new List<(string line, string emotion)>();

            // pass 0: 원래 이벤트 코드(when)로 먼저 검색
            // pass 1: pass 0에서 후보를 하나도 못 찾았을 때만 상위 상태 계기(Alias)로 재검색
            for (int pass = 0; pass < 2 && candidates.Count == 0; pass++)
            {
                string key = pass == 0 ? when : Alias(when);
                if (key == null) continue;

                // 1단계: 현재 긴장도나 성격이 명시적으로 지정된 전용 대사만 우선 수집
                Collect(config, key, tensionKo, persona, true, candidates);

                // 2단계: 전용 대사가 없으면 조건이 모두 "any"인 범용 대사까지 넓혀서 수집
                if (candidates.Count == 0)
                    Collect(config, key, tensionKo, persona, false, candidates);
            }

            // 일치하는 대사가 전혀 없으면 null 반환
            if (candidates.Count == 0) return null;

            // 최근에 이미 출력한 대사(recent)는 가급적 제외하여 반복 발화 방지
            var fresh = candidates.FindAll(c => recent == null || !recent.Contains(c.line));
            var pool = fresh.Count > 0 ? fresh : candidates; // 모든 후보가 최근 대사라면 전체 후보에서 선택

            // 전달받은 연출용 난수원으로 무작위 1개 선택
            var chosen = pool[rng.Int(0, pool.Count)];
            emotion = chosen.emotion;
            return chosen.line;
        }

        /// <summary>
        /// config.barks를 순회하며 조건(키, 긴장도, 성격)에 부합하는 (대사, 감정) 쌍을 리스트에 수집합니다.
        /// </summary>
        /// <param name="specificOnly">true이면 긴장도와 성격이 모두 "any"인 범용 항목을 제외합니다.</param>
        static void Collect(BarkConfig config, string key, string tensionKo, string persona, bool specificOnly, List<(string, string)> into)
        {
            foreach (BarkEntry entry in config.barks)
            {
                if (entry == null || entry.when != key || entry.lines == null) continue;

                bool tAny = string.IsNullOrEmpty(entry.tension) || entry.tension == "any";
                bool pAny = string.IsNullOrEmpty(entry.persona) || entry.persona == "any";

                // 긴장도 조건 불일치 또는 성격 조건 불일치 시 건너뜀
                if (!(tAny || entry.tension == tensionKo) || !(pAny || entry.persona == persona)) continue;

                // 전용 대사만 모으는 단계(specificOnly == true)에서는 둘 다 "any"인 범용 대사 제외
                if (specificOnly && tAny && pAny) continue;

                foreach (string line in entry.lines)
                    if (!string.IsNullOrEmpty(line)) into.Add((line, entry.emotion));
            }
        }
    }
}