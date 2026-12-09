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

    // 스킬 UI를 열어 달라는 요청 (스킬 책상 상호작용)
    public struct SkillUIOpenRequestedEvent
    {
    }

    // 디버그 콘솔이 열리거나 닫혔을 때
    public struct ConsoleToggledEvent
    {
        public bool IsOpen;
    }
}
