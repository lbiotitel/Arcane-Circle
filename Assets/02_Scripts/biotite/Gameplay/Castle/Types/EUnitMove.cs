namespace CastleSystem
{
    // 병사가 싸우러 가는 방법 (번호를 저장하므로 순서를 바꾸지 않는다)
    public enum EUnitMove
    {
        Ground = 0,    // 성 옆문으로 나와 걸어간다
        Flying = 2,    // 막사 위로 날아오른다 (날개는 병사 그림에 있다)
    }
}
