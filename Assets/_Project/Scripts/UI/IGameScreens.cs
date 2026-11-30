namespace GameAi
{
    // 게임 씬에 이 인터페이스를 구현한 컴포넌트(feature/map UI 연결부)가 있으면 GameManager는
    // 기본 HUD·일시정지·결과 화면 대신 그것을 쓴다. 없으면 기본 화면으로 동작한다
    public interface IGameScreens
    {
        bool PauseOpen { get; }
        // 열고 닫을 때 PauseEvent를 발행해야 게임 진행이 멈추고 다시 돈다
        void SetPauseOpen(bool open);
        bool ResultOpen { get; }
        void ShowResult(MissionManager mission, bool newRecord, bool hasNext, bool saveFailed);
    }
}
