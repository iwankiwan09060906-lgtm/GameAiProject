using GameAi;
using UnityEngine;

/// <summary>
/// feature/map UI(일시정지·결과 화면)를 게임 흐름(GameManager·SceneFlow)에 잇는 연결부.
/// ProjectBuilder가 게임 씬에 놓으며, 이 컴포넌트가 있으면 GameManager는 기본 일시정지·결과·HUD 대신 feature/map UI를 쓴다.
/// HUD(STEALTH·HEALTH·WEAPON·MISSION·미니맵)와 대화(DialogueHUD)는 스스로 GameManager를 찾아 읽으므로 여기서 다루지 않는다.
/// </summary>
public sealed class MapUiBridge : MonoBehaviour, IGameScreens
{
    PauseUI pause;
    Result result;
    Result_R resultButtons;

    public bool PauseOpen => pause != null && pause.IsOpen;
    public bool ResultOpen => result != null && result.IsOpen;

    private void Awake()
    {
        pause = FindFirstObjectByType<PauseUI>(FindObjectsInactive.Include);
        result = FindFirstObjectByType<Result>(FindObjectsInactive.Include);
        // Result는 Start에서 Result_R을 찾고 없으면 만든다. 버튼 연결을 위해 미리 붙여 둔다
        if (result != null)
            resultButtons = result.GetComponent<Result_R>() ?? result.gameObject.AddComponent<Result_R>();
        // 미니맵은 씬에 미리 둔 것이 없으면 여기서 만든다
        if (FindFirstObjectByType<MiniMapHUD>(FindObjectsInactive.Include) == null)
            new GameObject("MiniMapHUD").AddComponent<MiniMapHUD>();
        if (pause == null || result == null)
            Debug.LogWarning("[MapUiBridge] 게임 씬에 PauseUI 또는 Result가 없습니다.");
    }

    private void OnEnable()
    {
        if (pause != null)
        {
            pause.OnResumeRequested.AddListener(Resume);
            pause.OnRedeployRequested.AddListener(SceneFlow.Restart);
            pause.OnStopOperationRequested.AddListener(SceneFlow.LoadMainMenu);
        }
        if (resultButtons != null)
        {
            resultButtons.OnRedeployRequested.AddListener(SceneFlow.Restart);
            resultButtons.OnWithdrawRequested.AddListener(SceneFlow.LoadMainMenu);
            resultButtons.OnNextRequested.AddListener(LoadNext);
        }
    }

    private void OnDisable()
    {
        if (pause != null)
        {
            pause.OnResumeRequested.RemoveListener(Resume);
            pause.OnRedeployRequested.RemoveListener(SceneFlow.Restart);
            pause.OnStopOperationRequested.RemoveListener(SceneFlow.LoadMainMenu);
        }
        if (resultButtons != null)
        {
            resultButtons.OnRedeployRequested.RemoveListener(SceneFlow.Restart);
            resultButtons.OnWithdrawRequested.RemoveListener(SceneFlow.LoadMainMenu);
            resultButtons.OnNextRequested.RemoveListener(LoadNext);
        }
    }

    private void Resume() { SetPauseOpen(false); }

    private void LoadNext()
    {
        GameManager game = FindFirstObjectByType<GameManager>();
        if (game != null) game.LoadNextMission();
        else SceneFlow.LoadMainMenu();
    }

    public void SetPauseOpen(bool open)
    {
        if (pause == null) return;
        pause.SetOpen(open);
        // 기본 일시정지 메뉴와 같은 신호. GameManager가 이것을 받아 진행을 멈춘다
        EventBus.Publish(new PauseEvent { isPaused = open });
    }

    public void ShowResult(MissionManager mission, bool newRecord, bool hasNext, bool saveFailed)
    {
        if (result == null) return;
        GameManager game = FindFirstObjectByType<GameManager>();
        bool success = mission.Outcome == MissionResult.Success;
        MissionRecord best = GameSession.Data.Find(SceneFlow.SelectedMapId, SceneFlow.SelectedDifficulty);
        result.SetResultData(
            game != null ? game.MapName : SceneFlow.SelectedMapId,
            MissionName(mission.MissionType),
            DifficultyName(SceneFlow.SelectedDifficulty),
            success,
            mission.Kills,
            mission.TotalEnemies,
            mission.Detections,
            mission.Stolen,
            game != null ? game.Player.Health.Hp : 0,
            game != null ? game.Player.Health.Armor : 0,
            success ? mission.ClearTime.ToString("F3") + "초" : "-",
            best != null ? best.clear_time_s.ToString("F3") + "초" : "-",
            newRecord,
            success ? mission.Score : 0,
            success ? mission.Grade : "");
        result.SetOpen(true);
        if (resultButtons != null) resultButtons.SetNextAvailable(success && hasNext);
    }

    static string MissionName(string mission)
    {
        switch (mission)
        {
            case "steal": return "자료 탈취";
            case "steal_exit": return "탈취 후 탈출";
            default: return "적 소탕";
        }
    }

    static string DifficultyName(string difficulty)
    {
        switch (difficulty)
        {
            case "easy": return "쉬움";
            case "hard": return "어려움";
            default: return "보통";
        }
    }
}
