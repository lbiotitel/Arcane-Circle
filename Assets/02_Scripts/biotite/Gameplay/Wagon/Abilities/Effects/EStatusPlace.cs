namespace WagonSystem
{
    // 상태이상을 걸 대상
    public enum EStatusPlace
    {
        Target,         // 맞은 대상 (맞았을 때면 공격자)
        EnemyFront,     // 적 앞줄 기물
        EnemyTurrets,   // 모든 적 포탑
    }
}
