using System.Collections.Generic;
using UnityEngine;
using NT = NullTrace.AI;

namespace GameAi
{
    // 적이 AI 총괄(AiDirector)에서 받는 공용 기능
    public interface IEnemyWorld
    {
        GridMap Grid { get; }
        AiConfig Ai { get; }
        IReadOnlyList<CombatTarget> Targets { get; }
        float DifficultyMult { get; }
        void OnDetected(EnemyController enemy);
        // NullTrace가 이미 판단에 쓴 감지(흐릿한 목격·무전 수신)를 대사용으로만 알린다
        void ReportPerception(EnemyController enemy, string code, Vector2 position, bool direct);
        void PublishState(EnemyController enemy, EnemyState from, EnemyState to, string reason);
    }

    // 적 1명의 게임 쪽 몸통. 감지·기억·판단(Utility+행동 트리)·순찰·경로·이동은 같은 오브젝트의 NullTrace EnemyAgent가 하고,
    // 여기서는 위치·그림 동기화, 사격(탄창·재장전·명중), 사망, 게임 이벤트 발행만 한다(자체 Update 없음, Tick만)
    public sealed class EnemyController : MonoBehaviour
    {
        IEnemyWorld world;
        Vector2[] patrol = new Vector2[0];
        int mag;
        float reloadLeft;
        bool wasDetected;
        bool wasGlimpse;
        int lastRadio;
        NT.EnemyGoal lastGoal = NT.EnemyGoal.Idle;
        Vector2 lastKnown;

        public NT.EnemyAgent Agent { get; private set; }
        public int Id { get { return Target.Id; } }
        public CombatTarget Target { get; private set; }
        public Health Health { get; private set; }
        public CharacterView View { get; private set; }
        public EnemyTypeDef Type { get; private set; }
        public Vector2 Position { get { return Target.Position; } }
        public Vector2 Facing { get; private set; } = Vector2.right;
        public EnemyState State { get; private set; } = EnemyState.Patrol;
        // 시각 식별 누적(NullTrace Detection 0..1)을 기존 게이지 눈금(0..detect)으로 보여 준다
        public float Gauge { get { return Agent != null ? Agent.Detection * world.Ai.gauge.detect : 0f; } }
        // NullTrace 개인 의심도 0..100
        public float Suspicion { get { return Agent != null ? Agent.Suspicion : 0f; } }
        public Tension Tension { get { return SuspicionMeter.TensionOf(Suspicion, world.Ai.suspicion.tension_bands); } }
        public Vector2 LastKnownPlayer { get { return Agent != null && Agent.HasKnownPosition ? Agent.LastKnownPosition : lastKnown; } }
        public bool PlayerVisible { get { return Agent != null && Agent.IsTargetVisible; } }
        public bool IsMoving { get; private set; }
        public int EpisodeId { get; private set; }
        public int ActionId { get; private set; }
        public string Persona { get; set; } = "veteran";
        public string Callsign { get; set; } = "";
        public Vector2 SpawnPosition { get; private set; }
        public bool IsReturning { get { return Agent != null && Agent.IsReturning; } }
        // 이 적이 이미 본 물체 단서(같은 물체는 1회)
        public readonly HashSet<int> SeenObjects = new HashSet<int>();
        // 이 적이 이미 아는 죽은 동료(무응답 점검)
        public readonly HashSet<int> KnownDead = new HashSet<int>();
        public float NextRadioCheck { get; set; }
        public float ViewRange { get { return Agent != null ? Agent.Profile.BrightViewDistance : Type.view_m * world.DifficultyMult; } }
        public float Fov { get { return Type.fov_deg; } }
        public bool IsDead { get { return State == EnemyState.Dead || !Target.Alive; } }
        // 플레이어가 달리는 중인지(조준 오차 배율). AiDirector가 매 프레임 넣어 준다
        public bool IsPlayerRunning { get; set; }

        public void Init(IEnemyWorld enemyWorld, CombatTarget target, Health health, CharacterView view, EnemyTypeDef type, Vector2 facing, Vector2[] patrolPoints)
        {
            world = enemyWorld;
            Target = target;
            Health = health;
            View = view;
            Type = type;
            Facing = facing.sqrMagnitude > 0f ? facing.normalized : Vector2.right;
            view.SetAim(MathUtil.AngleDeg(Facing));
            patrol = patrolPoints ?? new Vector2[0];
            SpawnPosition = target.Position;
            lastKnown = target.Position;
            mag = type.weapon.mag;
        }

        // NullTrace 월드(벽·문 Collider)가 만들어진 뒤 한 번 부른다. 현재 위치가 초소, 바라보는 방향(transform.right)이 첫 시선이다
        public void StartAi(NullTraceWorld aiWorld, NT.EnemyTarget player, System.Func<Vector2, Vector2, bool> sightCheck)
        {
            var points = new Transform[patrol.Length];
            for (int i = 0; i < patrol.Length; i++)
            {
                points[i] = new GameObject("Patrol_" + Id + "_" + i).transform;
                points[i].SetParent(aiWorld.transform, false);
                points[i].position = patrol[i];
            }
            Agent = gameObject.AddComponent<NT.EnemyAgent>();
            Agent.ManualTick = true;
            Agent.SightCheck = sightCheck;
            Agent.Profile = aiWorld.ProfileFor(Type);
            Agent.World = aiWorld.World;
            Agent.Noise = aiWorld.Noise;
            Agent.Radio = aiWorld.Radio;
            Agent.PatrolPoints = points;
            Agent.Target = player;
            Subscribe();
            Agent.ResetAgent();
        }

        void OnEnable() { Subscribe(); }

        void OnDisable()
        {
            if (Agent == null) return;
            Agent.AttackRequested -= Fire;
            Agent.PatrolCompleted -= RestartPatrol;
        }

        void Subscribe()
        {
            if (Agent == null) return;
            Agent.AttackRequested -= Fire;
            Agent.PatrolCompleted -= RestartPatrol;
            Agent.AttackRequested += Fire;
            Agent.PatrolCompleted += RestartPatrol;
        }

        // NullTrace 순찰은 한 회차(방문 후 초소 복귀)로 끝난다. 게임의 경비는 계속 돌므로 다음 회차를 허가한다
        void RestartPatrol() { Agent.StartPatrol(); }

        // ---- 매 프레임(AiDirector가 부른다) ----

        public void Tick(float dt)
        {
            if (State == EnemyState.Dead) return;
            if (Health.IsDead || !Target.Alive)
            {
                Die();
                return;
            }
            if (reloadLeft > 0f)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0f) mag = Type.weapon.mag;
            }

            Vector2 before = transform.position;
            Agent.Tick(dt);
            Vector2 after = transform.position;
            Target.Position = after;
            IsMoving = (after - before).sqrMagnitude > 1e-8f;
            Facing = Agent.FacingDirection;
            View.SetAim(MathUtil.AngleDeg(Facing));
            View.Tick(dt, IsMoving ? CharacterPose.Walk : CharacterPose.Idle);
            if (Agent.HasKnownPosition) lastKnown = Agent.LastKnownPosition;
            if (Agent.EpisodeId != 0) EpisodeId = Agent.EpisodeId;

            bool detected = Agent.IsTargetIdentified;
            if (detected && !wasDetected) world.OnDetected(this);
            wasDetected = detected;
            bool glimpse = Agent.IsTargetVisible && !detected;
            if (glimpse && !wasGlimpse) world.ReportPerception(this, "SIG_GLIMPSE", Agent.Target.transform.position, true);
            wasGlimpse = glimpse;
            if (Agent.RadioReceivedCount > lastRadio) world.ReportPerception(this, "CLU_RADIO_HELP", LastKnownPlayer, false);
            lastRadio = Agent.RadioReceivedCount;

            if (Agent.CurrentGoal != lastGoal)
            {
                lastGoal = Agent.CurrentGoal;
                ActionId++;
            }
            EnemyState next = NullTraceMapping.StateOf(Agent.CurrentGoal, false);
            if (next != State) ChangeState(next, Agent.GoalReason);
        }

        void ChangeState(EnemyState next, string reason)
        {
            EnemyState from = State;
            State = next;
            world.PublishState(this, from, next, reason ?? "");
        }

        void Die()
        {
            IsMoving = false;
            if (Agent != null)
            {
                Agent.IsAlive = false;
                // 끄면 소리·무전 구독이 풀린다(죽은 적은 듣지도 보고하지도 않는다)
                Agent.enabled = false;
            }
            ChangeState(EnemyState.Dead, "사망");
        }

        // ---- 사격: NullTrace가 조준 위치를 요청하면 실제 탄·피해는 게임 규칙으로 처리한다 ----

        void Fire(Vector2 aimPoint)
        {
            if (reloadLeft > 0f) return;
            if (mag <= 0)
            {
                StartReload();
                return;
            }
            mag--;
            EnemyWeaponDef weapon = Type.weapon;
            CombatConfig combat = world.Ai.combat;
            float error = combat.aim_error_deg / world.DifficultyMult;
            if (IsPlayerRunning) error *= combat.run_aim_mult;
            Vector2 aim = MathUtil.Rotate((aimPoint - Position).normalized, Rng.Ai.Range(-error, error));
            HitResult hit = Hitscan.Cast(world.Grid, Position, aim, weapon.range_m, world.Targets, Team.Enemy);
            View.PlayShoot();
            Vector2 muzzle = View.MuzzlePosition(Position);
            if (!LineOfSight.IsClear(world.Grid, Position, muzzle, RayMask.Bullet)) muzzle = Position;
            EventBus.Publish(new ShotFiredEvent { shooterId = Id, muzzlePos = muzzle, dir = aim, weaponId = Type.id, endPos = hit.End });
            if (hit.HitTarget)
            {
                EventBus.Publish(new DamageEvent
                {
                    targetId = hit.TargetId,
                    amount = weapon.damage,
                    attackerId = Id,
                    hitPoint = hit.End,
                    kind = DamageKind.Bullet,
                    time = Time.time,
                });
            }
            if (mag <= 0) StartReload();
        }

        void StartReload()
        {
            reloadLeft = Type.weapon.reload_s;
            EventBus.Publish(new EnemyActionEvent { enemyId = Id, action = "reload", time = GameClock.Time });
        }
    }
}
