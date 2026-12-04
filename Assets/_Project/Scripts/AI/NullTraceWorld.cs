using System;
using System.Collections.Generic;
using UnityEngine;
using NT = NullTrace.AI;

namespace GameAi
{
    // NullTrace AI가 쓰는 월드를 게임 격자로 만든다: 벽·문 Collider2D(AiObstacle 레이어) + GridWorld2D + 소리 버스 + 무전.
    // 게임 문(Door)과 AI 문(AiDoor2D)의 열림 상태를 서로 맞춘다
    public sealed class NullTraceWorld : MonoBehaviour
    {
        struct DoorPair
        {
            public Door Game;
            public NT.AiDoor2D Ai;
        }

        readonly List<DoorPair> doorPairs = new List<DoorPair>();
        readonly Dictionary<string, NT.EnemyProfile> profiles = new Dictionary<string, NT.EnemyProfile>();
        string profileJson;
        AiConfig ai;
        EnemyMoveConfig move;
        float difficulty;
        double clockBase;

        public NT.GridWorld2D World { get; private set; }
        public NT.NoiseBus Noise { get; private set; }
        public NT.RadioChannel Radio { get; private set; }

        // NPC가 연 문을 게임 문에 반영할 때 누가 열었는지(가까운 적 id)
        public Func<Vector2, int> OpenerNear { get; set; } = p => -1;

        // NullTrace 수동 Tick 시계. 적은 만들 때 Unity 시각에서 시작해 게임 dt만큼만 흐른다
        public double Now { get { return clockBase + GameClock.Time; } }

        public int PathsThisFrame
        {
            get
            {
                var budget = World.GetComponent<NT.PathRequestBudget>();
                return budget != null ? budget.RequestsThisTick : 0;
            }
        }

        public static NullTraceWorld Create(Transform parent, GridMap grid, IReadOnlyList<Door> doors, AiConfig aiConfig,
            EnemyMoveConfig moveConfig, float difficultyMult)
        {
            NullTraceConfig cfg = aiConfig.nulltrace;
            var go = new GameObject("NullTraceWorld");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var self = go.AddComponent<NullTraceWorld>();
            self.ai = aiConfig;
            self.move = moveConfig;
            self.difficulty = difficultyMult;
            self.clockBase = Time.timeAsDouble - GameClock.Time;
            self.profileJson = ConfigLoader.ReadText("enemy_profile.json");
            if (self.profileJson == null) Debug.LogWarning("[NullTrace] enemy_profile.json이 없어 NullTrace 기본값을 사용합니다.");

            self.World = go.AddComponent<NT.GridWorld2D>();
            NT.GridWorld2D world = self.World;
            world.Origin = Vector2.zero;
            world.CellSize = cfg.cell_m;
            world.Width = Mathf.CeilToInt(grid.Width * grid.CellSize / cfg.cell_m);
            world.Height = Mathf.CeilToInt(grid.Height * grid.CellSize / cfg.cell_m);
            world.AgentRadius = cfg.agent_radius_m;
            world.ObstacleMask = 1 << cfg.obstacle_layer;
            // 한 프레임에 시작할 A* 수. 적 20명이 몰려 계산하면 프레임이 튀므로 나눠서 한다
            go.AddComponent<NT.PathRequestBudget>().RequestsPerFrame = Mathf.Max(1, aiConfig.nav.max_paths_per_frame);

            var walls = new GameObject("AiWalls");
            walls.layer = cfg.obstacle_layer;
            walls.transform.SetParent(go.transform, false);
            foreach (RectInt run in NullTraceMapping.WallRuns(grid))
            {
                Rect r = grid.AreaRect(run);
                var box = walls.AddComponent<BoxCollider2D>();
                box.offset = r.center;
                box.size = r.size;
            }

            foreach (Door door in doors)
            {
                var doorGo = new GameObject("AiDoor_" + door.Id);
                doorGo.layer = cfg.obstacle_layer;
                doorGo.transform.SetParent(go.transform, false);
                Rect r = grid.AreaRect(door.Area);
                var box = doorGo.AddComponent<BoxCollider2D>();
                box.offset = r.center;
                box.size = r.size;
                box.enabled = !door.IsOpen;
                // World는 활성화 뒤에 잇는다. 문마다 OnEnable에서 전체 격자를 다시 만들지 않게 한다
                var aiDoor = doorGo.AddComponent<NT.AiDoor2D>();
                aiDoor.DoorCollider = box;
                self.doorPairs.Add(new DoorPair { Game = door, Ai = aiDoor });
            }

            self.Noise = go.AddComponent<NT.NoiseBus>();
            self.Radio = go.AddComponent<NT.RadioChannel>();
            self.Radio.ManualTick = true;
            self.Radio.DeliveryDelay = cfg.radio_delay_s;
            go.SetActive(true);
            foreach (DoorPair pair in self.doorPairs) pair.Ai.World = world;
            world.Rebuild();
            if (!world.IsReady) Debug.LogError("[NullTrace] AI 격자를 만들지 못했습니다: " + world.LastError);
            return self;
        }

        void OnEnable()
        {
            EventBus.Subscribe<DoorChangedEvent>(OnDoorChanged);
            foreach (DoorPair pair in doorPairs) pair.Ai.StateChanged += OnAiDoorChanged;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<DoorChangedEvent>(OnDoorChanged);
            foreach (DoorPair pair in doorPairs)
                if (pair.Ai != null) pair.Ai.StateChanged -= OnAiDoorChanged;
        }

        // 플레이어(또는 게임 코드)가 문을 여닫으면 AI 문 Collider도 맞춘다
        void OnDoorChanged(DoorChangedEvent e)
        {
            foreach (DoorPair pair in doorPairs)
                if (pair.Game.Id == e.doorId && pair.Ai.IsOpen != e.isOpen) pair.Ai.TrySetOpen(e.isOpen);
        }

        // NPC가 문을 열면(TryOpenDoorAhead) 게임 문(격자·그림·소리 이벤트)도 연다
        void OnAiDoorChanged(NT.AiDoor2D aiDoor)
        {
            foreach (DoorPair pair in doorPairs)
                if (pair.Ai == aiDoor && pair.Game.IsOpen != aiDoor.IsOpen) pair.Game.Interact(OpenerNear(pair.Game.Position));
        }

        // 게임 소리 이벤트를 NullTrace 소리로 낸다. 감쇠(거리·벽)는 듣는 적마다 NullTrace가 계산한다
        public void PublishNoise(string code, Vector2 position, float radius, float loudness)
        {
            if (radius <= 0f || loudness <= 0f) return;
            Noise.PublishAt(position, radius, Now, loudness, NullTraceMapping.NoiseKindOf(code));
        }

        // 적 종류별 프로필: enemy_profile.json(NullTrace 수치) 위에 enemies.json의 시야·무기·속도를 덮는다
        public NT.EnemyProfile ProfileFor(EnemyTypeDef type)
        {
            if (profiles.TryGetValue(type.id, out NT.EnemyProfile profile)) return profile;
            profile = ScriptableObject.CreateInstance<NT.EnemyProfile>();
            profile.name = "Profile_" + type.id;
            if (profileJson != null) JsonUtility.FromJsonOverwrite(profileJson, profile);
            float view = type.view_m * difficulty;
            profile.ViewAngle = type.fov_deg;
            profile.BrightViewDistance = view;
            profile.DarkViewDistance = view * ai.light.view_min_mult;
            profile.DimViewDistance = view * (1f + ai.light.view_min_mult) * 0.5f;
            profile.AttackRange = type.weapon.range_m;
            profile.AttackInterval = type.weapon.interval_s;
            profile.MoveSpeed = move.patrol_speed;
            profile.CombatMoveSpeed = move.chase_speed;
            profile.ValidateValues();
            profiles[type.id] = profile;
            return profile;
        }

        void OnDestroy()
        {
            foreach (NT.EnemyProfile profile in profiles.Values)
                if (profile != null) Destroy(profile);
        }
    }
}
