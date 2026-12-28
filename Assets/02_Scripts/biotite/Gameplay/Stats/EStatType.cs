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

        // 보상 (11~16번은 삭제된 속성 스탯, 저장된 번호 유지용으로 비워 둠)
        GoldGain = 17,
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
        AttackSpeed = 25,       // 타고난 초당 평타 횟수 (평타 간격 = 1초 / 값), 빨라지는 효과는 ActionSpeed를 쓴다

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
        ActionSpeed = 37,       // 속도: 하는 일의 시간이 흐르는 배율 (포탑은 발사, 막사는 소환, 그 밖은 N초마다, 병사는 공격과 이동)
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
        ShieldRate = 47,        // 나올 때 갖는 보호막 (최대 체력 비율)
        Leech = 48,             // 준 피해 중 자기 체력으로 채우는 비율
        RegenRate = 49,         // 1초마다 회복하는 최대 체력 비율
        Frenzy = 50,            // 잃은 체력만큼 빨라지는 공격 (체력이 바닥일 때의 값)

        // 기물에만 남는 값 (기본 0, 켜고 끄는 것은 0보다 크면 켜짐)
        SquadSize = 51,         // 부대마다 더 나오는 병사 수
        DamageCap = 53,         // 한 번에 받는 피해의 최대, 0이면 제한 없음
        ChanceBonus = 54,       // 확률 능력에 더할 확률
        CountCut = 55,          // N번마다 발동하는 능력에서 줄일 N
        DeathDouble = 56,       // 이 시간(초)부터 우리 병사의 죽음을 2명으로 셈, 0이면 안 셈
        DiceAdvantage = 57,     // 켜지면 우리 주사위를 2번 굴려 높은 쪽
        DiceReroll = 58,        // 켜지면 우리 주사위 1을 다시 굴림
        ReflectChance = 59,     // 직접 공격을 막고 돌려줄 확률
        ShieldThorns = 60,      // 자기 보호막이 있는 동안 더할 가시
        Piercing = 61,          // 켜지면 공격이 보호막을 무시하고 넘친 피해가 뒤로 이어짐
        HoldsFire = 62,         // 켜지면 포탑이 쏘지 않음
        SpawnsBehind = 63,      // 켜지면 병사가 적 뒷줄에서 나옴
        BurnStacks = 64,        // 우리가 거는 화상이 겹칠 수 있는 최대
        HealPower = 65,         // 이 기물의 능력이 채우는 체력 증가 비율
        AbilityRepeat = 66,     // 능력이 발동할 때 효과를 더 내는 횟수
    }
}
