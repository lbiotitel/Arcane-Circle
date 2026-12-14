namespace SceneSystem
{
    // 씬 종류, 이름은 Build Profile에 등록된 씬 파일 이름과 같아야 한다
    public enum EScene
    {
        None = 0,
        Bootstrap,          // Managers가 있는 바닥 씬, 항상 로드돼 있다
        Title,              // 타이틀
        Cottage,            // 오두막 (허브)
        DestructionRoom,    // 파괴의 방
        GameScene,          // 인게임 (오두막, 항상 로드)
        BattleScene,        // 전장, 전투 때만 GameScene 위에 올린다
        RunnerPrototype,    // 러너 프로토타입 (테스트할 때만 Bootstrap의 firstScene으로)
    }
}
