namespace WagonSystem
{
    // 병사와 부품에 걸리는 상태이상
    public enum EStatus
    {
        Burn,      // 화상: 초당 피해, 겹쳐 쌓임
        Slow,      // 둔화: 공격·이동이 느려짐
        Corrode,   // 부식: 받는 피해 증가
        Stun,      // 기절: 잠깐 멈춤
    }
}
