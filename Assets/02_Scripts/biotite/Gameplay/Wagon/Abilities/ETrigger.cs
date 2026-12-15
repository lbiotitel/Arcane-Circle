namespace WagonSystem
{
    // 카드 능력이 반응하는 대결 사건
    public enum ETrigger
    {
        DuelStart,   // 대결이 시작됨
        Fired,       // 포탑·성이 쏘거나 막사의 병사가 공격함
        Broken,      // 부품이 부서짐
        UnitDied,    // 병사가 쓰러짐 (시간이 끝나 돌아간 것은 아님)
        Hit,             // 공격이 상대 병사나 부품에 맞음
        StatusApplied,   // 상대에게 상태이상을 걺
    }
}
