namespace WagonSystem
{
    // 병사와 기물에 걸리는 상태이상
    public enum EStatus
    {
        Burn,      // 화상: 초당 피해, 겹쳐 쌓임
        Slow,      // 둔화: 공격·이동이 느려짐
        Corrode,   // 부식: 받는 피해 증가
        Stun,      // 기절: 잠깐 멈춤
        Seal,      // 봉인: 기물 능력을 못 씀
        Blind,     // 실명: 포탑 공격이 빗나감
    }
}
