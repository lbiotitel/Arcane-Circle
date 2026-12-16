namespace WagonSystem
{
    // 병사가 싸우러 가는 방법 (번호를 저장하므로 순서를 바꾸지 않는다)
    public enum EUnitMove
    {
        Ground = 0,    // 요새 뒷문으로 나와 걸어간다
        Flying = 1,    // 날개를 달고 막사 위로 날아오른다
        Winged = 2,    // 그림에 날개가 있거나 떠다녀서 날개를 달지 않고 난다
    }
}
