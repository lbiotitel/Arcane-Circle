namespace WagonSystem
{
    // 스탯 규칙이 켜지는 조건
    public enum EStatCondition
    {
        Always,
        RowUnique,         // 같은 줄에 같은 기물이 없음
        WagonUnique,       // 마차에 같은 기물이 없음
        FewerThanEnemy,    // 남은 기물이 적보다 적음
        MoreThanEnemy,     // 남은 기물이 적보다 많음
    }
}
