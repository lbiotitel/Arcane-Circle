namespace WagonSystem
{
    // 상태이상을 걸 대상
    public enum EStatusPlace
    {
        Target,         // 맞은 대상 (맞았을 때면 공격자)
        EnemyFront,     // 적 앞줄 기물
        EnemyTurrets,   // 모든 적 포탑
        EnemyAll,       // 모든 적 기물
        Source,         // 사건을 일으킨 기물 (적 기물이 발동했을 때 그 기물)
        EnemyPicked,    // 기준으로 고른 적 기물 하나
    }
}
