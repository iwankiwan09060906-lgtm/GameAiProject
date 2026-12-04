using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace GameAi
{
    public sealed class BarkRequest
    {
        public int Id;
        public BarkTrigger Trigger;
        public EnemyController Enemy;
        public BarkContext Context;
        public string CacheKey;
        public float Score;
        public int EpisodeId;
        public int ActionId;
        public float SentAt;
        public float QueuedAt;
        public bool FellBack;
        public bool Cancelled;
        public bool Warmup;
        public UnityWebRequest Web;
        public string Line, Emotion;
    }

    public struct QwenLogEntry
    {
        public int RequestId;
        public int EnemyId;
        public string Code;
        public float LatencyMs;
        public string Input;
        public string Raw;
        public string Line;
        public string Emotion;
        public string Result;
    }

    public sealed class QwenBarkSource : IBarkLineSource
    {
        [Serializable] class ChatResponse { public Choice[] choices; }
        [Serializable] class Choice { public Message message; }
        [Serializable] class Message { public string content; }
        [Serializable] class BarkOutput { public string line; public string emotion; }

        readonly QwenConfig config;
        readonly BarkPicker picker;
        readonly BarkConfig barks;
        readonly Func<EnemyController, BarkTrigger, BarkContext> buildContext;
        readonly Func<Vector2> cameraCenter;
        readonly List<BarkRequest> queue = new List<BarkRequest>();
        readonly List<BarkRequest> inFlight = new List<BarkRequest>();
        readonly List<BarkRequest> held = new List<BarkRequest>();
        readonly Dictionary<string, List<(string line, string emotion)>> cache = new Dictionary<string, List<(string, string)>>();
        readonly Dictionary<int, int> eventOwner = new Dictionary<int, int>();
        int nextId;
        int consecutiveFailures;
        bool paused;

        public bool Enabled { get; private set; }
        public bool Offline { get; private set; }
        public bool Stopped { get; private set; }
        public readonly List<QwenLogEntry> Log = new List<QwenLogEntry>();
        public int Requests { get; private set; }
        public int Successes { get; private set; }
        public int CacheHits { get; private set; }
        public readonly Dictionary<string, int> FailCounts = new Dictionary<string, int>();
        public int QueueCount { get { return queue.Count; } }
        public float AverageLatencyMs
        {
            get
            {
                var ok = Log.Where(e => e.Result == "OK").ToList();
                return ok.Count > 0 ? ok.Average(e => e.LatencyMs) : 0f;
            }
        }
        public string Status { get { return !Enabled ? "꺼짐" : Offline ? "서버 없음" : Stopped ? "중지(연속 실패)" : "연결"; } }

        public QwenBarkSource(QwenConfig qwen, BarkPicker barkPicker, BarkConfig barkConfig,
            Func<EnemyController, BarkTrigger, BarkContext> contextBuilder, Func<Vector2> center, bool fixedSeed)
        {
            config = qwen;
            picker = barkPicker;
            barks = barkConfig;
            buildContext = contextBuilder;
            cameraCenter = center;
            Enabled = config.enabled && !fixedSeed;
            if (config.enabled && !config.IsLocal)
            {
                Debug.LogWarning("[Qwen] endpoint가 로컬 주소가 아니라 끕니다: " + config.endpoint);
                Enabled = false;
            }
            if (Enabled && config.warmup_on_start)
                inFlight.Add(new BarkRequest { Id = ++nextId, Warmup = true, SentAt = Time.realtimeSinceStartup, Web = Post("너는 게임 속 경비병이다.", "{\"사건\":\"준비\"}", 4) });
        }

        public void SetPaused(bool value) { paused = value; }

        public bool TryRequest(BarkTrigger trigger, EnemyController enemy)
        {
            if (!Enabled || Offline || Stopped) return false;
            BarkContext context = buildContext(enemy, trigger);
            string key = context.CacheKey(trigger.When);

            if (cache.TryGetValue(key, out var lines))
            {
                List<string> recent = picker.Recent(enemy.Id);
                foreach (var (line, emotion) in lines)
                {
                    if (recent.Contains(line)) continue;
                    CacheHits++;
                    return picker.Say(enemy, trigger, line, emotion, "Cache");
                }
            }

            if (trigger.Chatter && (queue.Count > 0 || inFlight.Count > 0)) return true;

            if (trigger.EventId > 0 && eventOwner.TryGetValue(trigger.EventId, out int ownerId) && ownerId != enemy.Id)
            {
                BarkRequest owner = queue.Find(r => r.Enemy.Id == ownerId && r.Trigger.EventId == trigger.EventId);
                if (owner == null) return false;
                if (Vector2.Distance(enemy.Position, cameraCenter()) >= Vector2.Distance(owner.Enemy.Position, cameraCenter())) return false;
                queue.Remove(owner);
                FallBack(owner);
            }
            if (trigger.EventId > 0) eventOwner[trigger.EventId] = enemy.Id;

            queue.RemoveAll(r => r.Enemy.Id == enemy.Id);
            foreach (BarkRequest old in inFlight)
                if (old.Enemy != null && old.Enemy.Id == enemy.Id) old.Cancelled = true;

            queue.Add(new BarkRequest
            {
                Id = ++nextId,
                Trigger = trigger,
                Enemy = enemy,
                Context = context,
                CacheKey = key,
                Score = trigger.Score,
                EpisodeId = enemy.EpisodeId,
                ActionId = enemy.ActionId,
                QueuedAt = Time.realtimeSinceStartup,
            });
            while (queue.Count > config.queue_max)
            {
                BarkRequest lowest = queue.OrderBy(r => r.Score).First();
                queue.Remove(lowest);
                FallBack(lowest);
            }
            Requests++;
            return true;
        }

        void FallBack(BarkRequest request)
        {
            if (request.FellBack || request.Enemy == null) return;
            request.FellBack = true;
            if (!request.Enemy.IsDead) picker.SayFallback(request.Trigger, request.Enemy);
        }

        static bool Stale(BarkRequest r)
        {
            return r.Cancelled || r.Enemy.IsDead || r.Enemy.EpisodeId != r.EpisodeId || r.Enemy.ActionId != r.ActionId;
        }

        public void Tick(float dt)
        {
            while (Enabled && !Offline && !Stopped && queue.Count > 0 && inFlight.Count(r => !r.Warmup) < Mathf.Max(1, config.max_concurrent))
            {
                BarkRequest best = queue.OrderByDescending(r => r.Score).First();
                queue.Remove(best);
                if (best.Enemy.IsDead) continue;
                best.SentAt = Time.realtimeSinceStartup;
                best.Web = Post(SystemPrompt(best.Context), best.Context.ToJson(), config.max_tokens);
                inFlight.Add(best);
            }

            float now = Time.realtimeSinceStartup;
            // 매 프레임 도는 곳이라 LINQ 목록을 만들지 않는다. 처리 순서는 예전처럼 앞에서부터
            for (int i = 0; i < queue.Count;)
            {
                BarkRequest late = queue[i];
                if (now - late.QueuedAt <= config.timeout_s) { i++; continue; }
                queue.RemoveAt(i);
                Count("TIMEOUT");
                FallBack(late);
            }
            for (int i = inFlight.Count - 1; i >= 0; i--)
            {
                BarkRequest r = inFlight[i];
                float waited = now - r.SentAt;
                if (!r.Warmup && !r.FellBack && !r.Cancelled && waited > config.timeout_s)
                {
                    AddLog(r, waited, "", "TIMEOUT");
                    Count("TIMEOUT");
                    FallBack(r);
                }
                if (r.Web == null || !r.Web.isDone) continue;
                inFlight.RemoveAt(i);
                Finish(r, waited);
            }

            if (!paused)
            {
                foreach (BarkRequest r in held) Deliver(r);
                held.Clear();
            }
        }

        void Finish(BarkRequest r, float waited)
        {
            bool ok = r.Web.result == UnityWebRequest.Result.Success;
            string body = ok ? r.Web.downloadHandler.text : "";
            r.Web.Dispose();
            r.Web = null;
            if (!ok)
            {
                if (!Offline) Debug.LogWarning("[Qwen] 서버에 연결할 수 없어 기본 대사만 씁니다: " + config.endpoint);
                Offline = true;
                if (r.Warmup) return;
                AddLog(r, waited, "", "OFFLINE");
                Count("OFFLINE");
                FallBack(r);
                return;
            }
            if (r.Warmup) return;

            r.Context.Recent.Clear();
            string content = ExtractContent(body);
            ParseOutput(content, r.Context.DefaultEmotion, out r.Line, out r.Emotion);
            var global = picker.History.Skip(Mathf.Max(0, picker.History.Count - config.history_global)).Select(h => h.text).ToList();
            string result = BarkValidator.Validate(r.Line, r.Context, barks.banned_words, picker.Recent(r.Enemy.Id), global);
            if (result == "OK" && Stale(r)) result = "STALE";

            if (result == "OK")
            {
                consecutiveFailures = 0;
                AddToCache(r.CacheKey, r.Line, r.Emotion);
            }
            else if (result != "STALE" && ++consecutiveFailures >= config.fail_stop_count && !Stopped)
            {
                Stopped = true;
                Debug.LogWarning("[Qwen] 검증 실패가 연속 " + consecutiveFailures + "회라 이번 실행 동안 Qwen을 끕니다.");
            }
            if (!r.FellBack || result != "OK") AddLog(r, waited, content, r.FellBack && result == "OK" ? "LATE_CACHED" : result);
            Count(result);
            if (r.FellBack) return;
            if (result != "OK")
            {
                FallBack(r);
                return;
            }
            Successes++;
            r.Trigger.DefaultEmotion = r.Emotion;
            if (paused) held.Add(r);
            else Deliver(r);
        }

        void Deliver(BarkRequest r)
        {
            if (!Stale(r)) picker.Say(r.Enemy, r.Trigger, r.Line, r.Emotion, "Qwen");
        }

        void AddToCache(string key, string line, string emotion)
        {
            if (!cache.TryGetValue(key, out var list)) cache[key] = list = new List<(string, string)>();
            if (list.Exists(x => x.line == line)) return;
            list.Add((line, emotion));
            if (list.Count > 5) list.RemoveAt(0);
        }

        void Count(string result)
        {
            FailCounts.TryGetValue(result, out int n);
            FailCounts[result] = n + 1;
        }

        void AddLog(BarkRequest r, float waited, string raw, string result)
        {
            Log.Add(new QwenLogEntry
            {
                RequestId = r.Id,
                EnemyId = r.Enemy != null ? r.Enemy.Id : -1,
                Code = r.Trigger != null ? r.Trigger.When : "",
                LatencyMs = waited * 1000f,
                Input = r.Context != null ? r.Context.ToJson() : "",
                Raw = raw,
                Line = r.Line ?? "",
                Emotion = r.Emotion ?? "",
                Result = result,
            });
            if (Log.Count > config.log_max) Log.RemoveAt(0);
        }

        public QwenLogEntry? LastFor(int enemyId)
        {
            for (int i = Log.Count - 1; i >= 0; i--)
                if (Log[i].EnemyId == enemyId) return Log[i];
            return null;
        }

        string SystemPrompt(BarkContext c)
        {
            return "너는 2D 잠입 게임 속 적 " + c.Role + "이다. 성격: " + c.Persona + "(" + c.PersonaStyle + "). " +
                   "사용자가 주는 상황에 맞는 혼잣말 대사 한 줄을 한국어로, 공백과 문장부호를 포함해 20자 이내로 말한다. " +
                   "입력에 없는 정보(위치, 방향, 무기, 이름)는 말하지 않는다. 세부에 동료 이름이 있으면 활용한다. 최근 대사와 같은 말은 피한다. " +
                   "숫자, 영어, 'AI·모델·플레이어·게임' 같은 말은 쓰지 않는다. " +
                   "감정은 의심·놀람·긴장·분노·안도 중 하나. 반드시 {\"line\":\"대사\",\"emotion\":\"감정\"} JSON으로만 답한다.";
        }

        UnityWebRequest Post(string system, string user, int maxTokens)
        {
            var sb = new StringBuilder("{");
            sb.Append("\"model\":").Append(BarkContext.Quote(config.model)).Append(',');
            sb.Append("\"max_tokens\":").Append(maxTokens).Append(',');
            sb.Append("\"temperature\":").Append(config.temperature.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"stream\":false,");
            sb.Append("\"messages\":[{\"role\":\"system\",\"content\":").Append(BarkContext.Quote(system)).Append("},");
            sb.Append("{\"role\":\"user\",\"content\":").Append(BarkContext.Quote(user)).Append("}]");
            if (config.use_json_schema)
            {
                sb.Append(",\"response_format\":{\"type\":\"json_schema\",\"json_schema\":{\"name\":\"bark\",\"schema\":{\"type\":\"object\",");
                sb.Append("\"properties\":{\"line\":{\"type\":\"string\"},\"emotion\":{\"type\":\"string\",\"enum\":[\"의심\",\"놀람\",\"긴장\",\"분노\",\"안도\"]}},");
                sb.Append("\"required\":[\"line\",\"emotion\"]}}}");
            }
            sb.Append('}');
            var web = new UnityWebRequest(config.endpoint, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(sb.ToString())),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 60,
            };
            web.SetRequestHeader("Content-Type", "application/json");
            web.SendWebRequest();
            return web;
        }

        static string ExtractContent(string body)
        {
            try
            {
                ChatResponse response = JsonUtility.FromJson<ChatResponse>(body);
                return response?.choices?.FirstOrDefault()?.message?.content ?? "";
            }
            catch (ArgumentException) { return ""; }
        }

        public static void ParseOutput(string content, string defaultEmotion, out string line, out string emotion)
        {
            emotion = defaultEmotion;
            line = BarkValidator.Clean(content);
            if (!line.StartsWith("{")) return;
            try
            {
                BarkOutput output = JsonUtility.FromJson<BarkOutput>(line);
                if (output == null) return;
                line = BarkValidator.Clean(output.line);
                emotion = BarkValidator.FixEmotion(output.emotion, defaultEmotion);
            }
            catch (ArgumentException) { }
        }

        public void Dispose()
        {
            foreach (BarkRequest r in inFlight) r.Web?.Dispose();
            inFlight.Clear();
        }
    }
}