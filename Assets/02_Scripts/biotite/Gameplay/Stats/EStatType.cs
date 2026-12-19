namespace Stats
{
    /// <summary>스탯 종류. StatContainer의 딕셔너리 키로 쓴다.</summary>
    public enum EStatType
    {
        None = 0,

        // 공격 (1~5번은 삭제된 마나 스탯, 저장된 번호 유지용으로 비워 둠)
        Attack = 6,             // 공격력: 모든 스킬 피해의 기준값
        Damage = 7,                // 모든 피해 증가 (배율)
        CritChance,             // 크리티컬 확률 (0~1)
        CritDamage,             // 크리티컬 데미지 배율
        CooldownAcceleration = 10,   // 쿨타임 가속: 평타 1회당 쌓이는 스킬 충전량 (기본 1)

        // 속성
        FireDamage,
        WaterDamage,
        EarthDamage,
        LightDamage,
        DarkDamage,
        AllElementDamage,       // 전 속성: 피해 계산에서 자기 속성 데미지와 더해진다

        // 보상
        GoldGain,
        EssenceGain,

        // 이동
        MoveSpeed,              // 이동 속도 (초당 거리)

        // 스킬
        SkillSlotCount,         // 스킬 등록 슬롯 수 (기본 4, 최대 8)

        // 파괴 대상
        PrismChance,            // 프리즘 대상 출현 확률 (0~1, 기본 0.04)

        // 체력
        MaxHp = 23,             // 최대 체력
        Hp = 24,                // 현재 체력 (ResourceStat)

        // 평타
        AttackSpeed = 25,       // 공격 속도: 초당 평타 횟수 (평타 간격 = 1초 / 값)

        // 회복
        HpRegen = 26,           // 전투 중 초당 체력 회복량

        // 27번은 삭제된 항아리 합성 확률, 저장된 번호 유지용으로 비워 둠

        // 가방
        BackpackSlots = 28,     // 전투 가방의 열린 칸 수 (윗줄부터 열림)

        // 포탑
        AttackRange = 29,       // 사거리: 포탑이 적을 노리는 거리 (m)
        KnockbackChance = 30,   // 넉백 확률: 맞힌 적을 밀어낼 확률 (0~1)

        // 행동력
        MaxEnergy = 31,         // 최대 행동력
        EnergyRegen = 32,       // 싸우는 동안 초당 행동력 회복
        EnergyCost = 33,        // 포탑 한 발의 행동력 소모 배율

        // 기물
        Thorns = 34,            // 가시: 맞을 때마다 공격자에게 주는 피해
        BlastDamage = 35,       // 폭발 피해 배율
        Evasion = 36,           // 회피: 직접 공격을 피할 확률 (0~1)

        // 상태이상이 바꾸는 기물·병사 몸의 배율 (기본 1, 아래 둘은 기본 0)
        ActionSpeed = 37,       // 행동 빠르기: 공격·이동·소환의 시간이 흐르는 배율
        DamageDealt = 38,       // 주는 피해 배율
        DamageTaken = 39,       // 받는 피해 배율
        HealTaken = 40,         // 받는 회복 배율
        PoisonTaken = 41,       // 받는 독 피해 배율
        CritTaken = 42,         // 나를 노리는 공격의 크리티컬 확률 증가
        DamageShare = 43,       // 건 쪽이 받는 피해 중 나눠 받는 비율

        // 병사
        KnockbackResist = 44,   // 넉백 저항: 밀려나는 거리가 줄어드는 비율 (0~1, 1이면 안 밀린다)
        MaxShield = 45,         // 병사가 갖고 나오는 보호막
        Shield = 46,            // 남은 보호막 (ResourceStat), 체력보다 먼저 깎인다
    }
}
