namespace SceneSystem
{
    // 씬 종류, 이름은 Build Profile에 등록된 씬 파일 이름과 같아야 한다
    public enum EScene
    {
        None = 0,
        Bootstrap,          // Managers가 있는 바닥 씬, 항상 로드돼 있다
        Title,              // 타이틀
        RunScene = 7,       // 성 러너 한 판
        RealtimeScene = 8,  // 실시간 모드 실험
    }
}
