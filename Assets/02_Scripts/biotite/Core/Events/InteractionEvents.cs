namespace GameEvents
{
    // 이 물건을 플레이어 손에 바로 들려 달라는 요청 (예: 상점 구매)
    public struct HoldItemRequestedEvent
    {
        public IPickable Item;
    }
}
