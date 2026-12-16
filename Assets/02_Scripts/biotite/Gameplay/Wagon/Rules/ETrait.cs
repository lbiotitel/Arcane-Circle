namespace WagonSystem
{
    // 기물에 걸리는 특수 동작 (값의 뜻은 TraitRule 문구를 따른다)
    public enum ETrait
    {
        // 포탑
        DoubleShot,        // 한 번에 두 발
        Scatter,           // 가까울수록 많은 발 (값 ~ 최대)
        Pierce,            // 적 기물 한 줄을 꿰뚫음
        HuntWeakest,       // 체력이 가장 낮은 적 기물을 노림
        DamageVsStatus,    // 그 상태이상에 걸린 적에게 피해 증가
        CritVsStatus,      // 그 상태이상에 걸린 적에게 크리티컬 확률 증가
        DamageVsShield,    // 보호막이 있는 적에게 피해 증가
        Streak,            // 같은 적을 이어 맞힐수록 피해 증가
        Patience,          // 행동력을 기다린 시간만큼 다음 공격 피해 증가
        Overheat,          // 쏠수록 공격 속도 증가, 행동력이 마르면 처음부터
        Misfire,           // 불발 확률
        Jackpot,           // 확률로 피해 최대배
        NthPower,          // N번째 공격마다 피해 최대배
        NthCrit,           // N번째 공격마다 치명타
        CritFree,          // 치명타는 행동력을 쓰지 않음
        CritBuildup,       // 쏠수록 크리티컬 확률 증가, 치명타가 나면 처음부터
        BloodPay,          // 행동력이 모자라면 자기 체력을 씀
        Silenced,          // 공격하지 않음
        ShareStatus,       // 맞닿은 포탑의 상태이상을 같이 걺
        Hungry,            // 행동력이 3보다 적으면 공격 속도 증가

        // 방어
        Reflect,           // 확률로 피해를 막고 돌려줌
        DamageCap,         // 한 번에 받는 피해 제한
        StatusProxy,       // 상태이상을 대신 받아 줌
        DamageShare,       // 피해를 나눠 받아 줌
        FirstHits,         // 처음 몇 번은 피해를 받지 않음
        ShieldKeep,        // 남은 보호막을 다음 대결로 가져감
        OverhealShield,    // 넘친 회복이 보호막이 됨
        Wither,            // 부식된 적 기물의 받는 회복 감소

        // 병사
        UnitShield,        // 보호막을 갖고 나옴
        Frenzy,            // 잃은 체력만큼 공격 속도 증가
        FirstCrit,         // 첫 공격은 치명타
        Veteran,           // 오래 살아남으면 정예가 됨
        UnitRange,         // 병사 사거리 증가
        Ambush,            // 적 뒷줄에서 나옴
        UnitThorns,        // 병사가 가시를 가짐
        Siege,             // 병사를 무시하고 기물에 주는 피해 증가
        Hunter,            // 이동이 빠르고 체력이 낮은 적부터 쫓음
        KillHeal,          // 적을 쓰러뜨리면 체력을 가득 회복
        Sprint,            // 나온 직후 공격·이동 속도 2배
        Gather,            // 모이면 거대 병사로 합쳐짐
        UnitHp,            // 병사 최대 체력 증가

        // 판·조립
        Mimic,             // 맞닿은 가장 비싼 기물을 따라 함
        WideReach,         // 맞닿은 범위가 주변 8칸이 됨
        LevelUp,           // 레벨이 높은 것처럼 작동
        QuickCount,        // N번마다의 N이 줄어듦
        PowerUp,           // 능력 수치 증가
        RoundGold,         // 매 판 골드
        FreeReroll,        // 다시 뽑기 무료
        SellGrow,          // 판마다 판매 가격 증가
        MergeLuck,         // 합칠 때 레벨이 하나 더 오를 확률
    }
}
