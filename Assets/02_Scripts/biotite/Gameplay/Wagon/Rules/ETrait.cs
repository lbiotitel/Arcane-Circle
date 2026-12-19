namespace WagonSystem
{
    // 기물에 걸리는 특수 동작 (값의 뜻은 TraitEffect 문구를 따른다, 에셋에 번호로 저장되니 지운 자리는 다음 것에 번호를 적어 건너뛴다)
    public enum ETrait
    {
        // 포탑
        HuntWeakest = 3,   // 체력이 가장 낮은 적 기물을 노림
        Overheat = 9,      // 쏠수록 공격 속도 증가, 행동력이 마르면 처음부터
        BloodPay = 16,     // 행동력이 모자라면 자기 체력을 씀
        Silenced,          // 공격하지 않음
        ShareStatus,       // 맞닿은 포탑의 상태이상을 같이 걺

        // 방어
        Reflect = 20,   // 확률로 피해를 막고 돌려줌
        DamageCap,         // 한 번에 받는 피해 제한
        StatusProxy,       // 상태이상을 대신 받아 줌
        DamageShare,       // 피해를 나눠 받아 줌
        OverhealShield = 26,   // 넘친 회복이 보호막이 됨
        Wither,            // 부식된 적 기물의 받는 회복 감소

        // 병사
        UnitShield,        // 보호막을 갖고 나옴
        Frenzy,            // 잃은 체력만큼 공격 속도 증가
        Veteran = 31,      // 오래 살아남으면 정예가 됨
        Ambush = 33,       // 적 뒷줄에서 나옴
        Siege = 35,   // 병사를 무시하고 기물에 주는 피해 증가
        Hunter,            // 이동이 빠르고 체력이 낮은 적부터 쫓음
        KillHeal,          // 적을 쓰러뜨리면 체력을 가득 회복
        Sprint,            // 나온 직후 공격·이동 속도 2배
        Gather,            // 모이면 거대 병사로 합쳐짐

        // 판·조립
        Mimic = 41,        // 맞닿은 가장 비싼 기물을 따라 함
        WideReach,         // 맞닿은 범위가 주변 8칸이 됨
        QuickCount = 44,   // N번마다의 N이 줄어듦
        PowerUp,           // 능력 수치 증가
        SellGrow = 48,   // 판마다 판매 가격 증가

        // 맞는 쪽 조건
        PoisonFrailty = 54,    // 독이 최대값 겹 이상 쌓인 적 기물이 받는 피해 증가

        // 병사 (추가)
        UnitLeech = 57,    // 병사가 준 피해만큼 자기 체력 회복
        UnitRegen,         // 병사가 1초마다 최대 체력 비율만큼 회복
        LastStand,         // 쓰러질 피해를 한 번 체력 1로 버티고 공격력 증가
        SelfDestruct,      // 처음 닿은 적에게 자폭
        UnitGuard,         // 우리 요새 앞을 지키며 공중군도 막음
        FirstStun = 64,    // 병사의 첫 공격이 기절을 걺
        SpawnGuard,        // 나온 뒤 몇 초 동안 피해를 받지 않음

        // 공중군
        AirPull = 71,      // 맞힌 공중군을 몇 초 동안 땅으로 끌어내림

        // 기운
        DreadAura,         // 본 병사가 살아 있는 동안 적 기물·병사에 공포를 건다

        // 남은 기물
        SquadSize,         // 막사 부대 크기 증감
        BackRow = 77,      // 적 뒷줄 기물을 먼저 노림
        ShieldThorns,      // 자기 보호막이 있는 동안 가시 증가
        DeathDouble,       // 대결이 몇 초 지나면 우리 병사가 죽을 때 2명으로 셈
        DiceAdvantage,     // 우리 주사위를 2번 굴려 높은 쪽을 씀
        DiceReroll,        // 우리 주사위가 1이면 한 번 다시 굴림
        ChanceUp,          // 확률 효과의 확률 증가
        SpawnHaste = 84,   // 막사 소환 대기 시간 감소 비율
        ArmorPierce,       // 보호막을 무시하고 넘친 피해가 뒤 기물로 이어짐
    }
}
