# CLAUDE.md

2D 탑뷰 전술 잠입 슈팅 게임 (Unity 6000.3.24f1, URP 2D, Windows). 단일 기준 문서는 `docs/MASTER_PROMPT.md`이고, **적 AI는 NullTrace AI(`Assets/NullTraceAI/`)**, **맵·맵 에셋·UI는 feature/map(`Assets/Media-3/`)이 기준**이다.

## 문서 우선순위
1. 적 AI(감지·기억·판단·순찰·추적·복귀·경로·무전)는 `docs/NullTraceAI/Docs/AI.md`, `IntegrationContract.md`, `Integration.md`가 우선한다. MASTER_PROMPT·요구사항의 옛 FSM·게이지·경보 규칙보다 앞선다
2. `docs/MASTER_PROMPT.md` — 그 밖의 규칙·수치·데이터 형식·개발 순서(Phase)
3. `docs/요구사항 정의서.md` — 팀 결정 #1~#32 (바뀌면 여기부터 고친다)
4. `docs/DB설계.md` — 월드 이벤트 22종·Qwen 상황 대사 기능 정의와 데이터 표
5. `docs/기능 정의서.md` — 기능별 동작 규칙
6. 맵·UI 모습은 `Assets/Media-3/scenes-3`의 씬(MAP-1, MainMenu, HUD, pause, result, DIA)이 기준. `docs/ASSET_DIRECTION.md` + `docs/reference/*.png`는 그 밖(캐릭터·효과·소리)의 기준

문서에 없는 것은 가장 단순한 방식으로 정하고 `docs/DECISIONS.md`에 한 줄로 적는다. 사용자에게 되묻지 않는다.

## 작업 규칙
- Phase 순서대로, Phase마다 완료 조건 확인 후 `phase-N: 요약`으로 커밋한다.
- 맵·UI 에셋은 `Assets/Media-3/`, 그 밖의 외부 에셋은 `Assets/_Project/`에 있고 후자의 파일 목록은 `docs/ASSET_DIRECTION.md` 3장이 기준이다. 파일이 빠져도 실행되어야 한다(코드 생성 스프라이트·톤). 같은 이름 파일로 덮어쓰면 교체된다.
- 실행 씬(`_Project/Scenes/MainMenu`, `Game`)은 손으로 만들지 않고 `Assets/_Project/Editor/ProjectBuilder.cs`(`Tools/Build Project`)로 생성한다. 빌더는 `Assets/Media-3/scenes-3`의 UI 씬에서 설정이 끝난 오브젝트(카메라 제외)를 옮겨 넣는다. NullTrace의 Demo·Sandbox 씬·프리팹은 검증용이며 게임에 쓰지 않는다.
- 맵은 feature/map이 손으로 만든 맵 씬(예: `MAP-1.unity`)이 원본이다. `missions.json`의 `"scene"`에 적힌 씬을 `MapSceneExporter`(빌더가 같이 실행, `Tools/Export Scene Maps`)가 판정 격자 JSON(`Config/maps/<id>.json`, 0.5m 칸: 벽 타일 #, 문 D, Collider 있는 소품 c)과 그림 프리팹(`_Project/Resources/Maps/<id>.prefab`)으로 바꾼다. 맵 씬을 고쳤으면 빌더를 다시 돌린다.
- 적 수·종류·순찰·조명·시작점·목표·미션은 맵 JSON에서 고친다(`enemies`, `lights`, `rows`의 P/T/X/숫자). 다시 뽑아도 고친 값은 유지된다. 처음 뽑을 때만 검증을 통과하는 임시 배치를 넣는다.
- feature/map UI 스크립트(Assembly-CSharp)는 `MapUiBridge`(`IGameScreens` 구현)로 게임과 잇는다. `GameAi.Runtime`이 Assembly-CSharp를 참조하게 만들지 않는다. 연결부가 없으면 기본(MVP) UI로 돈다.
- 범위 밖 기능(MASTER_PROMPT 2.2, 15장)은 만들지 않는다.

## 적 AI 구조 (NullTrace)
- 판단은 NullTrace `EnemyAgent`: 감각 → 개인 기억(`EnemyMemory`) → Utility 목표 → 행동 트리. 별도 FSM을 만들지 않는다. 게임의 `EnemyState`(순찰·조사·추격·교전·수색·사망)는 `NullTraceMapping.StateOf`로 바꾼 표시용 이름이다.
- 연결부(게임 코드, `Assets/_Project/Scripts/AI/`)
  - `NullTraceWorld`: 게임 격자로 `GridWorld2D`(칸 `cell_m` 0.25, 몸 반경 0.12)·벽/문 `Collider2D`(AiObstacle 레이어 8)·`NoiseBus`·`RadioChannel`을 만들고 게임 `Door` ↔ `AiDoor2D` 열림 상태를 맞춘다. 적 종류별 `EnemyProfile`을 만든다.
  - `EnemyController`: 적 몸통. `EnemyAgent.Tick` 후 위치·그림을 맞추고, `AttackRequested`를 게임 사격(탄창·재장전·Hitscan·DamageEvent)으로 처리한다. 사망 시 `IsAlive=false`.
  - `AiDirector`: 게임 월드 이벤트를 NullTrace 입력으로 바꾼다(소리 → `NoiseBus`, 시체·혈흔·탄피·문·조명 단서 → `Memory.Receive`), 대사용 `PerceptionEvent`·발견·경보·전역 경계를 발행한다.
- 동료 간 위치 공유는 NullTrace 무전(`RadioChannel`)만 쓴다. 무전은 직접 시야·공격 허가가 아니다.
- NullTrace Runtime(`Assets/NullTraceAI/Runtime`)은 되도록 고치지 않는다. 고칠 때는 기본 동작을 유지하는 선택 기능으로만 넣고 NullTrace EditMode 테스트가 통과해야 하며 `docs/DECISIONS.md`에 적는다. 현재 추가분: `EnemyAgent.ManualTick`·`SightCheck`, `RadioChannel.ManualTick`, `GridWorld2D.MarkChanged`(열 수 있는 문 개폐 시 전체 재구축 생략), `AStarPathfinder` 최소 힙·재사용 배열(결과 동일, 속도만).

## 코딩 규칙
- 주석·로그는 한국어, 클래스·변수 이름은 영어.
- 게임 로직(격자, A*, 감지, 소리, 밝기, 체력·방탄, 승패, 기록)은 MonoBehaviour와 분리된 순수 C# + EditMode 테스트. 적 AI 로직은 NullTrace 테스트(`Assets/NullTraceAI/Tests`), 연결 규칙은 `NullTraceMapping` + `NullTraceBridgeTests`가 맡는다.
- 수치는 `Assets/StreamingAssets/Config/*.json`에서 읽는다. 누락 시 기본값 + 경고 로그. 하드코딩 금지. 적 AI 수치는 `enemy_profile.json`(EnemyProfile 필드 이름 그대로)과 `ai.json`의 `nulltrace` 절, 종류별 시야·무기·속도는 `enemies.json`이 덮는다. EnemyProfile 에셋 파일은 쓰지 않는다.
- 시스템 간 통신은 `Core/Events.cs`의 이벤트 버스만. 구독은 `OnEnable`, 해제는 `OnDisable`. NullTrace 컴포넌트의 C# 이벤트(`AttackRequested`·`PatrolCompleted` 등)는 `EnemyController`·`NullTraceWorld`만 구독한다.
- 각 시스템은 자체 `Update` 대신 `Tick(dt)`를 노출하고 `GameManager`가 순서대로 부른다. NullTrace 컴포넌트는 `ManualTick = true`로 두고 `AiDirector.Tick → EnemyController.Tick → EnemyAgent.Tick(dt)`로만 진행한다. NullTrace 시각은 `NullTraceWorld.Now`(게임 dt만 흐름)를 쓴다.
- 난수는 `Rng`에서만. AI 난수원과 연출 난수원을 분리한다(NullTrace 판단은 난수를 쓰지 않는다).
- 총알·밝기·플레이어 시야·적 시야 차폐는 자체 격자 DDA. 적 시야는 `EnemyAgent.SightCheck`로 격자 DDA + 연막을 쓴다. `Physics2D`는 NullTrace 월드(적 이동·경로 격자·소리 벽 개수·문)에만 쓰고, 그 Collider는 `NullTraceWorld`만 만든다. NavMesh·외부 AI 패키지 금지.
- Qwen은 로컬 `llama-server`(`127.0.0.1`)에 `UnityWebRequest`로만 요청하고 대사·감정에만 쓴다(게임 `BarkPicker`·`QwenBarkSource`). NullTrace의 `EnemyDialogue`·`SpeechRequested`는 쓰지 않는다. AI 목표·의심도·이동·공격에 되먹임 금지, 서버가 없어도 기본 대사로 동작.
- 입력은 레거시 `UnityEngine.Input`. 상호작용 키는 Space.
