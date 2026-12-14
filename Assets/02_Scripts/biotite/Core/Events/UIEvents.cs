namespace GameEvents
{
    // 열린 UI가 0개에서 1개가 됐을 때
    public struct UIOpenedEvent
    {
    }

    // 열린 UI가 모두 닫혔을 때
    public struct UIAllClosedEvent
    {
    }

    // 스킬 등록 시트를 열어 달라는 요청 (패시브 트리 시트의 스킬 등록 탭)
    public struct SkillUIOpenRequestedEvent
    {
    }

    // 패시브 트리 시트를 열어 달라는 요청 (스킬 책상 상호작용, 스킬 등록 시트의 패시브 트리 탭)
    public struct SkillTreeOpenRequestedEvent
    {
    }

    // 몬스터 도감 시트를 열어 달라는 요청 (패시브 트리·스킬 등록 시트의 몬스터 도감 탭)
    public struct BestiaryOpenRequestedEvent
    {
    }

    // 지도를 열어 달라는 요청 (전투로 가는 문)
    public struct MapOpenRequestedEvent
    {
        public TeleportDoor Door;   // 노드를 고르면 이 문으로 이동한다
    }

    // 디버그 콘솔이 열리거나 닫혔을 때
    public struct ConsoleToggledEvent
    {
        public bool IsOpen;
    }
}
