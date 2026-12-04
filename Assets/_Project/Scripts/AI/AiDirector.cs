using System;
using System.Collections.Generic;
using UnityEngine;
using NT = NullTrace.AI;

namespace GameAi
{
    // 적 AI 총괄(NullTrace 연결부). 판단·시각 감지·청각 감쇠·무전·경로는 적마다 NullTrace EnemyAgent가 한다.
    // 여기서는 게임 월드 이벤트를 NullTrace 입력으로 바꾸고(소리 → NoiseBus, 물체·문·조명 단서 → 개인 기억),
    // 대사용 PerceptionEvent·발견·경보·전역 경계도를 발행한다. 플레이어 위치는 여기서만 읽는다.
    public sealed class AiDirector : MonoBehaviour, IEnemyWorld
    {
        // 사물 단서(탄피·혈흔·시체·떨어진 무기). 미션 끝까지 남고 적마다 한 번만 본다
        struct ClueObject
        {
            public int EventId;
            public string Code;
            public Vector2 Position;
            public int ObjectId;
        }

        readonly List<EnemyController> enemies = new List<EnemyController>();
        readonly List<WorldEvent> pending = new List<WorldEvent>();
        readonly List<WorldEvent> processing = new List<WorldEvent>();
        readonly List<ClueObject> clueObjects = new List<ClueObject>();
        readonly Dictionary<int, (float time, int eventId)> doorChangeEvents = new Dictionary<int, (float, int)>();
        // 게임 이벤트 번호 → NullTrace 사건 번호. 같은 사건을 두 번 보면 같은 기록으로 합쳐진다
        readonly Dictionary<int, long> clueIds = new Dictionary<int, long>();

        GridMap grid;
        AiConfig ai;
        EventTypeTable table;
        IReadOnlyList<CombatTarget> targets;
        IReadOnlyList<Door> doors;
        PlayerController player;
        NT.EnemyTarget playerTarget;
        NullTraceWorld aiWorld;
        Func<Vector2, float> lightAt = p => 1f;
        float difficulty = 1f;
        int frame;
        int globalLevel;
        bool gustActive;

        public GridMap Grid { get { return grid; } }
        public AiConfig Ai { get { return ai; } }
        public IReadOnlyList<CombatTarget> Targets { get { return targets; } }
        public float DifficultyMult { get { return difficulty; } }
        public int GlobalAlertLevel { get { return globalLevel; } }
        public bool GustActive { get { return gustActive; } }
        public IReadOnlyList<EnemyController> Enemies { get { return enemies; } }
        public int PathsThisFrame { get { return aiWorld != null ? aiWorld.PathsThisFrame : 0; } }
        // 플레이어가 사격해 순간 밝아진 시각(7.17)
        public float LastPlayerShotTime { get; private set; } = float.NegativeInfinity;

        public void Init(GridMap map, AiConfig aiConfig, EventTypeTable eventTable, IReadOnlyList<CombatTarget> allTargets,
            IReadOnlyList<Door> allDoors, PlayerController playerController, NT.EnemyTarget playerAiTarget, float difficultyMult)
        {
            grid = map;
            ai = aiConfig;
            table = eventTable;
            targets = allTargets;
            doors = allDoors;
            player = playerController;
            playerTarget = playerAiTarget;
            difficulty = difficultyMult;
        }

        // 단계별 누적 시간(ms): 0 시작, 1 이벤트, 2 단서 감지, 3 경보, 4 적 판단·이동(NullTrace). 부하 측정용
        readonly System.Diagnostics.Stopwatch stage = new System.Diagnostics.Stopwatch();
        public readonly double[] StageMs = new double[5];
        double lastMark;

        void Mark(int index)
        {
            if (index == 0) { stage.Restart(); lastMark = 0; return; }
            double t = stage.Elapsed.TotalMilliseconds;
            StageMs[index] += t - lastMark;
            lastMark = t;
        }

        Func<Vector2, Vector2, bool> sightBlocked = (a, b) => false;

        // 연막탄 연기처럼 시선을 가리는 것(a→b)
        public void SetSightBlocker(Func<Vector2, Vector2, bool> blocked) { sightBlocked = blocked ?? ((a, b) => false); }

        public void SetLightSource(Func<Vector2, float> source) { lightAt = source ?? (p => 1f); }

        // NullTrace 시야 차폐: 게임 격자 DDA(창문·낮은 엄폐물은 통과, 벽·닫힌 문은 막음) + 연막
        bool SightClear(Vector2 from, Vector2 to)
        {
            return LineOfSight.IsClear(grid, from, to, RayMask.Sight) && !sightBlocked(from, to);
        }

        public void Add(EnemyController enemy)
        {
            enemies.Add(enemy);
            // 소총병 무전 점검은 서로 엇갈리게
            enemy.NextRadioCheck = ai.clue.radio_check_s + enemies.Count * 3f;
            if (aiWorld != null) enemy.StartAi(aiWorld, playerTarget, SightClear);
        }

        // 문·벽 Collider가 준비된 뒤 한 번. 이미 등록된 적의 NullTrace를 시작한다
        public void StartAi(NullTraceWorld world)
        {
            aiWorld = world;
            aiWorld.OpenerNear = NearestEnemyId;
            foreach (EnemyController enemy in enemies) enemy.StartAi(aiWorld, playerTarget, SightClear);
        }

        void OnEnable()
        {
            EventBus.Subscribe<WorldEvent>(OnWorldEvent);
            EventBus.Subscribe<DeathEvent>(OnDeath);
            EventBus.Subscribe<DoorChangedEvent>(OnDoorChanged);
            EventBus.Subscribe<ShotFiredEvent>(OnShot);
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<LightChangedEvent>(OnLightChanged);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<WorldEvent>(OnWorldEvent);
            EventBus.Unsubscribe<DeathEvent>(OnDeath);
            EventBus.Unsubscribe<DoorChangedEvent>(OnDoorChanged);
            EventBus.Unsubscribe<ShotFiredEvent>(OnShot);
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<LightChangedEvent>(OnLightChanged);
        }

        // ---- 이벤트 수집(처리는 Tick의 정해진 순서에서) ----

        void OnWorldEvent(WorldEvent e)
        {
            // 적 한 명만 아는 이벤트(발견·무전 점검·문 상태)는 만든 자리에서 바로 처리했다
            if (e.code == "SIG_INTRUDER" || e.code == "CLU_NO_ANSWER" || e.code == "CLU_DOOR_OPEN" || e.code == "CLU_DOOR_CLOSED") return;
            pending.Add(e);
        }

        void OnShot(ShotFiredEvent e)
        {
            if (e.shooterId != EntityIds.Player) return;
            LastPlayerShotTime = GameClock.Time;
            // 총구 화염(시야 각도 무관)과 떨어진 탄피. 탄피 위치는 연출 난수 없이 사수 옆으로 정한다
            WorldEvents.Raise("SIG_FLASH", e.muzzlePos, EntityIds.Player);
            Vector2 side = new Vector2(e.dir.y, -e.dir.x) * 0.6f;
            WorldEvents.Raise("CLU_CASING", e.muzzlePos + side, EntityIds.Player);
        }

        void OnDamage(DamageEvent e)
        {
            if (e.kind != DamageKind.Bullet) return;
            WorldEvents.Raise("CLU_BLOOD", e.hitPoint, e.targetId);
        }

        void OnDeath(DeathEvent e)
        {
            if (e.isPlayer) return;
            EnemyController dead = Find(e.entityId);
            WorldEvents.Raise("SIG_ALLY_DOWN", e.position, e.entityId, e.entityId);
            WorldEvents.Raise("CLU_CORPSE", e.position, e.entityId, e.entityId);
            Vector2 offset = MathUtil.FromAngleDeg(e.rotationDeg + 90f) * ai.clue.dropped_weapon_offset_m;
            WorldEvents.Raise("CLU_WEAPON", e.position + offset, e.entityId, e.entityId);
            EventBus.Publish(new DroppedWeaponEvent { position = e.position + offset, weaponSprite = dead != null && dead.Type.id == "rifleman" ? "held_rifle" : "held_pistol" });
        }

        void OnDoorChanged(DoorChangedEvent e)
        {
            if (e.actorId != EntityIds.Player) return;
            Door door = FindDoor(e.doorId);
            if (door != null) WorldEvents.Raise("SIG_DOOR_MOVE", door.Position, e.actorId, e.doorId);
        }

        void OnLightChanged(LightChangedEvent e)
        {
            if (!e.isOn) pendingLightOff.Add(e.lightId);
        }

        readonly List<int> pendingLightOff = new List<int>();
        public Func<int, (Vector2 pos, float radius)> LightInfo { get; set; }

        // ---- 매 프레임 ----

        public void Tick(float dt)
        {
            float now = GameClock.Time;
            frame++;
            TickWind(now);
            UpdatePlayerTarget(now);
            Mark(0);
            ProcessEvents(now);
            ProcessLightOff(now);
            Mark(1);
            SenseClues(now);
            Mark(2);
            RadioChecks(now);
            Mark(3);
            bool running = player.Mode == MoveMode.Run && player.IsMoving;
            foreach (EnemyController enemy in enemies)
            {
                if (enemy.IsDead && enemy.State == EnemyState.Dead) continue;
                enemy.IsPlayerRunning = running;
                enemy.Tick(dt);
            }
            UpdateGlobalLevel();
            Mark(4);
        }

        // NullTrace가 읽는 플레이어 입력: 생존, 조도 단계. 위치는 플레이어 Transform이다
        void UpdatePlayerTarget(float now)
        {
            playerTarget.IsAlive = player.Target.Alive;
            playerTarget.Light = NullTraceMapping.LightLevelOf(PlayerLight(player.Position, now), ai.light.dark_threshold, ai.nulltrace.dim_light);
        }

        void TickWind(float now)
        {
            if (ai.wind.period_s <= 0f) return;
            bool gust = now % ai.wind.period_s < ai.wind.gust_s && now >= ai.wind.period_s;
            if (gust && !gustActive) WorldEvents.Raise("SND_WIND", player.Position, -1, -1, 0f);
            gustActive = gust;
        }

        void ProcessEvents(float now)
        {
            if (pending.Count == 0) return;
            processing.Clear();
            processing.AddRange(pending);
            pending.Clear();
            foreach (WorldEvent e in processing)
            {
                EventTypeDef def = table.Get(e.code);
                if (def == null) continue;
                if (def.IsSound)
                {
                    if (e.code != "SND_WIND") HearSound(e, def, now);
                    continue;
                }
                switch (e.code)
                {
                    case "CLU_CASING":
                    case "CLU_BLOOD":
                        // 1m 안에 같은 종류 단서가 이미 있으면 하나로 본다(교전 중 탄피·혈흔이 수백 개 쌓이는 것을 막는다)
                        if (HasNearbyClue(e.code, e.position, 1f)) break;
                        clueObjects.Add(new ClueObject { EventId = e.eventId, Code = e.code, Position = e.position, ObjectId = e.objectId });
                        break;
                    case "CLU_CORPSE":
                    case "CLU_WEAPON":
                        clueObjects.Add(new ClueObject { EventId = e.eventId, Code = e.code, Position = e.position, ObjectId = e.objectId });
                        break;
                    case "SIG_FLASH":
                        foreach (EnemyController enemy in enemies)
                        {
                            if (enemy.IsDead) continue;
                            if (Vector2.Distance(enemy.Position, e.position) > enemy.ViewRange * 2f) continue;
                            if (!LineOfSight.IsClear(grid, enemy.Position, e.position, RayMask.Sight)) continue;
                            Perceive(enemy, e.eventId, def, e.position, 1f, 1f, true, false, now);
                        }
                        break;
                    case "SIG_ALLY_DOWN":
                        foreach (EnemyController enemy in enemies)
                        {
                            if (enemy.IsDead || enemy.Id == e.objectId) continue;
                            if (!SightSensor.CanSeeObject(grid, enemy.Position, enemy.Facing, enemy.Fov, enemy.ViewRange, e.position, 1f, 0f)) continue;
                            enemy.KnownDead.Add(e.objectId);
                            Perceive(enemy, e.eventId, def, e.position, 1f, 1f, true, false, now);
                        }
                        break;
                    case "SIG_DOOR_MOVE":
                        foreach (EnemyController enemy in enemies)
                        {
                            if (enemy.IsDead || enemy.PlayerVisible) continue;
                            Door door = FindDoor(e.objectId);
                            if (door == null) continue;
                            if (Vector2.Distance(enemy.Position, door.Position) > enemy.ViewRange) continue;
                            if (!SightSensor.InCone(enemy.Position, enemy.Facing, enemy.Fov, door.Position)) continue;
                            if (!LineOfSight.ReachesArea(grid, enemy.Position, door.Area, RayMask.Sight)) continue;
                            Perceive(enemy, e.eventId, def, door.Position, 1f, 1f, true, false, now);
                        }
                        break;
                }
            }
        }

        // 소리는 NullTrace 소리 버스로 낸다(듣는지·얼마나 크게 듣는지는 적마다 NullTrace가 거리·벽으로 계산).
        // 대사 고르기용 PerceptionEvent만 게임 소리 전파로 따로 낸다
        void HearSound(WorldEvent e, EventTypeDef def, float now)
        {
            Vector2Int sourceCell = grid.WorldToCell(e.position);
            bool masked = gustActive && grid.GetFloor(sourceCell.x, sourceCell.y) == FloorType.Outdoor;
            float loudness = e.flag && def.score_silenced > 0f && def.score > 0f ? def.score_silenced / def.score : 1f;
            if (masked) loudness *= ai.wind.mult;
            if (aiWorld != null) aiWorld.PublishNoise(e.code, e.position, e.radius, loudness);
            foreach (EnemyController enemy in enemies)
            {
                if (enemy.IsDead || enemy.Id == e.sourceId) continue;
                float strength = SoundPropagation.Intensity(grid, e.position, e.radius, enemy.Position, ai.hearing.wall_mult);
                if (masked) strength *= ai.wind.mult;
                if (strength < ai.hearing.react_threshold) continue;
                PublishPerception(enemy, e.eventId, def, e.position, strength, def.score * strength, true, e.flag, now, true);
            }
        }

        void ProcessLightOff(float now)
        {
            if (pendingLightOff.Count == 0 || LightInfo == null) return;
            EventTypeDef def = table.Get("SIG_LIGHT_OFF");
            foreach (int lightId in pendingLightOff)
            {
                (Vector2 pos, float radius) = LightInfo(lightId);
                int eventId = WorldEvents.Raise("SIG_LIGHT_OFF", pos, EntityIds.Player, lightId);
                foreach (EnemyController enemy in enemies)
                {
                    if (enemy.IsDead) continue;
                    bool sameRoom = Vector2.Distance(enemy.Position, pos) <= radius && LineOfSight.IsClear(grid, enemy.Position, pos, RayMask.Light);
                    bool seen = SightSensor.CanSeeObject(grid, enemy.Position, enemy.Facing, enemy.Fov, enemy.ViewRange, pos, 1f, 0f);
                    if (sameRoom || seen) Perceive(enemy, eventId, def, pos, 1f, 1f, true, false, now);
                }
            }
            pendingLightOff.Clear();
        }

        // 적 한 명이 게임 단서 1건을 알게 됨: NullTrace 개인 기억에 총성급 단서로 넣고(세기 = 게임 점수/50),
        // 대사용 PerceptionEvent를 낸다. 의심도·조사·수색 판단은 NullTrace가 한다
        public void Perceive(EnemyController enemy, int eventId, EventTypeDef def, Vector2 position, float strength, float confidence,
            bool direct, bool flag, float now)
        {
            float score = flag && def.score_silenced > 0f ? def.score_silenced : def.score;
            float value = score * strength * confidence;
            bool isNew = InjectClue(enemy, eventId, def, position, value, direct);
            PublishPerception(enemy, eventId, def, position, strength, value, direct, flag, now, isNew);
        }

        bool InjectClue(EnemyController enemy, int eventId, EventTypeDef def, Vector2 position, float value, bool direct)
        {
            NT.EnemyAgent agent = enemy.Agent;
            if (agent == null || value <= 0f) return false;
            if (!clueIds.TryGetValue(eventId, out long id))
            {
                id = NT.AiEventIds.Next();
                clueIds[eventId] = id;
            }
            double t = agent.GameTime;
            float lifetime = def.lifetime_s > 0f ? def.lifetime_s : agent.Profile.SoundMemorySeconds;
            var report = new NT.ClueReport(id, NT.ClueKind.Sound, NT.NoiseKind.Gunshot, position, t, t, t + lifetime,
                0, agent.GetInstanceID(), 0, NullTraceMapping.ClueStrength(value), 1f);
            return agent.Memory.Receive(report, t, direct);
        }

        void PublishPerception(EnemyController enemy, int eventId, EventTypeDef def, Vector2 position, float strength, float value,
            bool direct, bool flag, float now, bool isNew)
        {
            EventBus.Publish(new PerceptionEvent
            {
                enemyId = enemy.Id,
                eventId = eventId,
                code = def.code,
                direct = direct,
                position = position,
                strength = strength,
                contribution = value,
                time = now,
                flag = flag,
                isNew = isNew,
            });
        }

        // 바닥 단서·문 상태 보기. 적마다 phase = id % 4, frame % 4 == phase인 적만 판정(5.4)
        void SenseClues(float now)
        {
            int phases = Mathf.Max(1, ai.perception_phase_count);
            foreach (EnemyController enemy in enemies)
            {
                if (enemy.IsDead) continue;
                if (enemy.Id % phases != frame % phases) continue;
                SeeClueObjects(enemy, now);
                SeeDoors(enemy, now);
            }
        }

        public float PlayerLight(Vector2 playerPos, float now)
        {
            if (now - LastPlayerShotTime <= ai.light.shot_flash_s) return 1f;
            return lightAt(playerPos);
        }

        bool HasNearbyClue(string code, Vector2 position, float radius)
        {
            for (int i = 0; i < clueObjects.Count; i++)
                if (clueObjects[i].Code == code && (clueObjects[i].Position - position).sqrMagnitude <= radius * radius) return true;
            return false;
        }

        public int ClueObjectCount { get { return clueObjects.Count; } }

        void SeeClueObjects(EnemyController enemy, float now)
        {
            // 추격·교전 중에는 바닥을 살피지 않는다(눈앞의 침입자가 우선)
            if (enemy.State == EnemyState.Chase || enemy.State == EnemyState.Engage) return;
            for (int i = 0; i < clueObjects.Count; i++)
            {
                ClueObject o = clueObjects[i];
                if (enemy.SeenObjects.Contains(o.EventId)) continue;
                if (o.Code != "CLU_CASING" && o.ObjectId == enemy.Id) continue;
                EventTypeDef def = table.Get(o.Code);
                float range = def.range_m > 0f ? def.range_m : enemy.ViewRange;
                if (!SightSensor.CanSeeObject(grid, enemy.Position, enemy.Facing, enemy.Fov, range, o.Position, lightAt(o.Position), def.min_light)) continue;
                enemy.SeenObjects.Add(o.EventId);
                if (o.Code == "CLU_CORPSE") enemy.KnownDead.Add(o.ObjectId);
                Perceive(enemy, o.EventId, def, o.Position, 1f, 1f, true, false, now);
            }
        }

        // 마지막 개폐자가 플레이어이고 평소와 다른 문을 보면 문 상태 단서(7.21)
        void SeeDoors(EnemyController enemy, float now)
        {
            if (doors == null) return;
            foreach (Door door in doors)
            {
                if (door.LastActorId != EntityIds.Player || door.IsOpen == door.UsualOpen) continue;
                string code = door.IsOpen ? "CLU_DOOR_OPEN" : "CLU_DOOR_CLOSED";
                EventTypeDef def = table.Get(code);
                if (Vector2.Distance(enemy.Position, door.Position) > def.range_m) continue;
                if (lightAt(door.Position) < def.min_light) continue;
                if (!SightSensor.InCone(enemy.Position, enemy.Facing, enemy.Fov, door.Position)) continue;
                if (!LineOfSight.ReachesArea(grid, enemy.Position, door.Area, RayMask.Sight)) continue;
                if (!doorChangeEvents.TryGetValue(door.Id, out var change) || change.time != door.LastChangedTime)
                {
                    change = (door.LastChangedTime, WorldEvents.Raise(code, door.Position, EntityIds.Player, door.Id));
                    doorChangeEvents[door.Id] = change;
                }
                if (!enemy.SeenObjects.Add(change.eventId)) continue;
                Perceive(enemy, change.eventId, def, door.Position, 1f, 1f, true, false, now);
            }
        }

        // ---- 발견·경보(7.8). 동료에게 위치를 알리는 무전은 NullTrace RadioChannel이 목격 보고로 전한다 ----

        public void OnDetected(EnemyController enemy)
        {
            float now = GameClock.Time;
            EventBus.Publish(new DetectionEvent { enemyId = enemy.Id, time = now });
            EventTypeDef def = table.Get("SIG_INTRUDER");
            int id = WorldEvents.Raise("SIG_INTRUDER", enemy.LastKnownPlayer, enemy.Id, enemy.Id);
            PublishPerception(enemy, id, def, enemy.LastKnownPlayer, 1f, def.score, true, false, now, true);
            bool shout = enemy.Type.alert != "radio";
            EventBus.Publish(new AlertEvent { kind = shout ? AlertKind.Shout : AlertKind.Radio, position = enemy.LastKnownPlayer, time = now, senderId = enemy.Id });
        }

        public void ReportPerception(EnemyController enemy, string code, Vector2 position, bool direct)
        {
            EventTypeDef def = table.Get(code);
            if (def == null) return;
            int id = WorldEvents.Raise(code, position, enemy.Id, enemy.Id);
            PublishPerception(enemy, id, def, position, 1f, def.score, direct, false, GameClock.Time, true);
        }

        // 소총병이 45초마다 무전 점검: 모르는 죽은 동료가 있으면 무응답(간접 단서)
        void RadioChecks(float now)
        {
            EventTypeDef def = table.Get("CLU_NO_ANSWER");
            foreach (EnemyController rifleman in enemies)
            {
                if (rifleman.IsDead || rifleman.Type.alert != "radio" || now < rifleman.NextRadioCheck) continue;
                rifleman.NextRadioCheck = now + ai.clue.radio_check_s;
                foreach (EnemyController ally in enemies)
                {
                    if (ally == rifleman || !ally.IsDead || rifleman.KnownDead.Contains(ally.Id)) continue;
                    rifleman.KnownDead.Add(ally.Id);
                    int id = WorldEvents.Raise("CLU_NO_ANSWER", ally.SpawnPosition, rifleman.Id, ally.Id);
                    Perceive(rifleman, id, def, ally.SpawnPosition, 1f, 1f, false, false, now);
                    break;
                }
            }
        }

        public void PublishState(EnemyController enemy, EnemyState from, EnemyState to, string reason)
        {
            EventBus.Publish(new EnemyStateChangedEvent { enemyId = enemy.Id, from = from, to = to, reason = reason, time = GameClock.Time });
        }

        void UpdateGlobalLevel()
        {
            int level = 0;
            foreach (EnemyController enemy in enemies)
            {
                if (enemy.IsDead) continue;
                if (enemy.State == EnemyState.Chase || enemy.State == EnemyState.Engage) { level = 2; break; }
                if (enemy.State == EnemyState.Investigate || enemy.State == EnemyState.Search) level = 1;
            }
            if (level == globalLevel) return;
            globalLevel = level;
            EventBus.Publish(new GlobalAlertChangedEvent { level = level });
        }

        int NearestEnemyId(Vector2 position)
        {
            int best = -1;
            float bestD = float.MaxValue;
            foreach (EnemyController enemy in enemies)
            {
                if (enemy.IsDead) continue;
                float d = (enemy.Position - position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = enemy.Id; }
            }
            return best;
        }

        EnemyController Find(int id)
        {
            foreach (EnemyController enemy in enemies)
                if (enemy.Id == id) return enemy;
            return null;
        }

        Door FindDoor(int id)
        {
            if (doors == null) return null;
            foreach (Door door in doors)
                if (door.Id == id) return door;
            return null;
        }

        public bool AllPatrolling()
        {
            foreach (EnemyController enemy in enemies)
                if (!enemy.IsDead && enemy.State != EnemyState.Patrol) return false;
            return true;
        }
    }
}
