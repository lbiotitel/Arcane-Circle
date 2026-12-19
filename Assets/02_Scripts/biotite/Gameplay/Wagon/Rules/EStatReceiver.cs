namespace WagonSystem
{
    // 스탯 규칙을 받는 쪽
    public enum EStatReceiver
    {
        Piece,   // 기물, 막사가 받은 공격력처럼 건물이 쓰지 않는 스탯은 병사가 쓴다
        Unit,    // 그 기물이 부르는 병사
        Both,    // 기물과 병사 둘 다
    }
}
