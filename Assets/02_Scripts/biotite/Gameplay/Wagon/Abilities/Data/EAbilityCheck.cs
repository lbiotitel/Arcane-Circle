namespace WagonSystem
{
    // 능력이 발동하기 전에 확인하는 조건
    public enum EAbilityCheck
    {
        None,
        WagonHpBelow,    // 마차 체력 비율이 값보다 낮음
        OwnerHpBelow,    // 자기 체력 비율이 값보다 낮음
        EnergyBelow,     // 행동력이 값보다 적음
        EnergyAtLeast,   // 행동력이 값 이상
        HitsPart,        // 맞은 것이 병사가 아니라 기물
        MainUnit,        // 막사가 부대로 내보낸 병사 (능력으로 부른 병사 제외)
        TimeOver,        // 대결이 값(초)보다 오래됨
        RollIs,          // 굴린 주사위 눈이 값과 같음
        HitsFlyer,       // 맞은 것이 떠 있는 공중군
        UnitsAlive,      // 자기가 부대로 내보낸 병사가 값 이상 살아 있음
    }
}
