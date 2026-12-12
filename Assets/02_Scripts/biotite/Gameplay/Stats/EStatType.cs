namespace Stats
{
    /// <summary>스탯 종류. StatContainer의 딕셔너리 키로 쓴다.</summary>
    public enum EStatType
    {
        None = 0,

        // 마나 (폐지, hoon 코드가 참조를 지우면 삭제)
        [System.Obsolete("마나 폐지")] Mana = 1,
        [System.Obsolete("마나 폐지")] MaxMana = 2,
        [System.Obsolete("마나 폐지")] ManaRegen = 4,           // 3번은 삭제된 클릭 마나, 저장된 번호 유지용
        [System.Obsolete("마나 폐지")] ManaCostMultiplier = 5,

        // 공격
        Attack,                 // 공격력: 모든 스킬 피해의 기준값
        [System.Obsolete("Attack으로 바뀜")] SpellPower = Attack,   // hoon 코드가 Attack으로 옮기면 삭제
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
        TicketChance,           // 프리즘 대상이 티켓을 줄 확률 (0~1, 기본 0.1)

        // 체력
        MaxHp = 23,             // 최대 체력
        Hp = 24,                // 현재 체력 (ResourceStat)

        // 평타
        AttackSpeed = 25,       // 공격 속도: 평타 간격 = 평타 공격 간격 / 값 (기본 1)

        // 회복
        HpRegen = 26,           // 전투 중 초당 체력 회복량

        // 합성
        PotSuccessChance = 27,  // 항아리 합성 성공 확률 보너스 (0~1, 더해짐)
    }
}
