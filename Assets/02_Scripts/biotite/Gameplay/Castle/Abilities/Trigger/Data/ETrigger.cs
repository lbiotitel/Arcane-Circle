namespace CastleSystem
{
    // 기물 능력이 반응하는 대결 사건 (에셋에 번호로 저장되니 번호를 바꾸지 않고, 새 사건은 끝에 더한다, 빈 번호는 지운 사건이다)
    public enum ETrigger
    {
        DuelStart,   // 대결이 시작됨
        Fired,       // 포탑·성이 쏘거나 막사의 병사가 공격함
        UnitDied = 3,   // 병사가 쓰러짐
        Hit,             // 공격이 상대 병사나 기물에 맞음
        StatusApplied,   // 상대에게 상태이상을 걺
        Timer,           // 시간이 지남 (횟수 대신 초)
        Struck,          // 기물이 공격에 맞음
        Hurt,            // 기물이 맞아 성이 체력을 잃음
        Critical,        // 치명타가 남
        Blasted,         // 폭발이 터짐
        ThornsDealt = 12,   // 가시로 피해를 줌
        Activated,       // 기물이 능력을 발동함
        Healed,          // 회복 효과가 발동함
        UnitSpawned = 16,   // 병사가 나옴
        Recovered = 20,     // 회복이나 보호막 효과가 발동함
        Evaded = 22,     // 기물이 공격을 피함
        Killed = 29,          // 자기 공격으로 적 병사나 기물을 쓰러뜨림
        HpStep = 31,          // 성벽 체력이 처음으로 10% 더 줄어듦 (20%마다면 2번에 한 번)
        Charged = 33,         // 돌격을 시작함 (포탑도 이때부터 쏜다)
        Clashed,         // 병사가 상대 병사와 처음 맞붙음 (병사마다 한 번)
        UnitsLost,       // 시작 병사의 10%가 더 쓰러짐 (20%마다면 2번에 한 번)
        UnitTick,        // 이곳의 살아 있는 병사마다 시간이 지남 (횟수 대신 초)
        UnitHalved,      // 병사의 체력이 처음으로 절반 아래가 됨
        DuelEnded = 40,       // 대결이 끝남 (남은 병사를 치우기 전)
        Reinforced,      // 막사의 지원군 병사가 나옴
        AttackReady = 44,     // 공격 속도만큼 기다림이 끝남 (평타, 사건으로 알리지 않고 SkillCaster가 센다)
    }
}
