namespace CastleSystem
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
        Poison,    // 독: 겹마다 초당 피해, 대결 끝까지 남음
        Fear,      // 공포: 주는 피해 감소, 봉인과 함께면 받는 피해 증가
        Weaken,    // 약화: 겹마다 주는 피해 감소
        Mark,         // 표식: 상대 포탑이 먼저 노리고 받는 피해 증가
        MarkPrey,     // 사냥감 표식: 받는 피해 증가
        MarkTarget,   // 표적: 노리는 포탑의 크리티컬 확률 증가
        MarkBounty,   // 현상 수배: 가장 비싼 기물을 노림
        Linked,       // 저주 연결: 건 쪽 기물이 받는 피해를 나눠 받음
        Plague,       // 역병: 받는 회복 감소
        Acid,         // 산성: 받는 독 피해 증가
        Shield,       // 보호막: 양은 PartBody가 들고 있음만 나타냄
        Invincible,   // 무적: 피해를 받지 않음
        Charm,        // 매혹: 병사가 자기편을 공격함
        Bless,        // 축복: 받는 피해 감소
        Down,         // 넘어짐: 병사가 잠깐 멈춤, 5초에 한 번
        Root,         // 묶임: 병사가 움직이지 못함
        Flee,         // 도망: 병사가 자기 성 쪽으로 달아남
        Lure,         // 홀림: 병사가 상대 성 쪽으로 걸어감
        Taunt,        // 도발: 가까운 적이 먼저 노림
        AttackBuff,    // 공격력 증가: 크기는 거는 스킬이 정한다
        SpeedBuff,     // 속도 증가
        EvasionBuff,   // 회피 증가
        RangedGuard,   // 원거리 방어: 받는 원거리 피해 감소
    }
}
