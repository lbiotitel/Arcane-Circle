namespace SceneSystem
{
    // 씬 종류, 이름은 Build Profile에 등록된 씬 파일 이름과 같아야 한다
    public enum EScene
    {
        None = 0,
        Bootstrap,          // Managers가 있는 바닥 씬, 항상 로드돼 있다
        Title,              // 타이틀
        GameScene = 5,      // 인게임 (오두막), hoon 정리 전까지 남긴다
        RunScene = 7,       // 마차 러너 한 판
    }
}
