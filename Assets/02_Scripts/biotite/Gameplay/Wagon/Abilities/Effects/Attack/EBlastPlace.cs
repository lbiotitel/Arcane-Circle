namespace WagonSystem
{
    // 폭발이 터지는 자리
    public enum EBlastPlace
    {
        Here,         // 사건이 일어난 자리
        EnemyFront,   // 적 앞줄
        EnemyAll,     // 모든 적 기물
        EnemyLine,    // 맞은 적 기물의 한 줄 (없으면 앞의 적 기물부터)
    }
}
