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

    // 뒤로(ESC 등)를 눌렀는데 받을 팝업이 없을 때
    public struct BackPressedEvent
    {
    }

    // 디버그 콘솔이 열리거나 닫혔을 때
    public struct ConsoleToggledEvent
    {
        public bool IsOpen;
    }
}
