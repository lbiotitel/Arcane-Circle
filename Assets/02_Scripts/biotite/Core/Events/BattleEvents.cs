namespace GameEvents
{
    // 플레이어 전투 모드가 켜지거나 꺼졌을 때 (안전 구역을 나가면 켜짐)
    public struct BattleModeChangedEvent
    {
        public bool IsBattle;
    }

    // 플레이어가 파괴의 방에 들어오거나 나갔을 때
    public struct DestructionRoomChangedEvent
    {
        public bool IsInside;
    }
}
