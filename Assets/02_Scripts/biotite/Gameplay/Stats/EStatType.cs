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

        // 10~18번은 삭제된 스탯, 저장된 번호 유지용으로 비워 둠

        // 이동
        MoveSpeed = 19,              // 이동 속도 (초당 거리)

        // 20~21번은 삭제된 스탯, 저장된 번호 유지용으로 비워 둠

        // 체력
        MaxHp = 23,             // 최대 체력
        Hp = 24,                // 현재 체력 (ResourceStat)

        // 평타
        AttackSpeed = 25,       // 타고난 초당 평타 횟수 (평타 간격 = 1초 / 값), 빨라지는 효과는 ActionSpeed를 쓴다

        // 회복
        HpRegen = 26,           // 전투 중 초당 체력 회복량

        // 27~28번은 삭제된 스탯, 저장된 번호 유지용으로 비워 둠

        // 포탑
        AttackRange = 29,       // 사거리: 포탑이 적을 노리는 거리 (m)
        KnockbackPower = 30,    // 넉백 힘: 맞힌 적을 밀어내는 거리 (m), 0이면 밀지 않는다

        // 31~33번은 삭제된 행동력 스탯, 저장된 번호 유지용으로 비워 둠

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
        SquadRate = 63,         // 부대 병사 수 증가 비율
        BurnStacks = 64,        // 우리가 거는 화상이 겹칠 수 있는 최대
        HealPower = 65,         // 이 기물의 능력이 채우는 체력 증가 비율
        AbilityRepeat = 66,     // 능력이 발동할 때 효과를 더 내는 횟수

        // 병사
        Guard = 67,             // 켜지면 옆 병사가 쓰러질 피해를 한 번 대신 받음
        RangedTaken = 68,       // 받는 원거리 피해 배율
        WallDamage = 69,        // 성벽에 주는 피해 배율
    }
}
