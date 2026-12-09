namespace GameEvents
{
    // 플레이어 전투 모드가 켜지거나 꺼졌을 때 (안전 구역을 나가면 켜짐)
    public struct BattleModeChangedEvent
    {
        public bool IsBattle;
    }

    // 파괴의 방 대상이 부서졌을 때 (제한 시간 초과로 사라진 것은 제외)
    public struct BreakableBrokenEvent
    {
        public string Id;        // BreakableObjectData.Id
        public bool IsGolden;
    }

    // 단계 보스를 처치했을 때
    public struct BossDefeatedEvent
    {
        public string Id;        // 보스가 된 대상의 BreakableObjectData.Id
    }

    // 플레이어가 파괴의 방에 들어오거나 나갔을 때
    public struct DestructionRoomChangedEvent
    {
        public bool IsInside;
    }
}
