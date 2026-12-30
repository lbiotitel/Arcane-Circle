namespace CastleSystem
{
    // 기물 능력이 반응하는 대결 사건 (에셋에 번호로 저장되니 번호를 바꾸지 않고, 새 사건은 끝에 더한다)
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
        SquadOut,        // 막사가 부대를 내보냄 (대결마다 한 번, 지원군은 세지 않는다)
        UnitSpawned,     // 병사가 나옴
        ChampionWon,     // 우리 투사가 결투에서 이김
        Shielded = 20,        // 성이 보호막을 얻음 (횟수 대신 양)
        Evaded = 22,     // 기물이 공격을 피함
        Leeched = 24,    // 흡혈로 체력을 회복함 (양은 회복한 양)
        Restored,        // 성이 체력을 회복함 (양은 회복한 양)
        Drained,         // 성이 대가로 체력을 잃음 (양은 잃은 양)
        AirKilled,       // 떠 있는 적 공중군을 쓰러뜨림
        DiceRolled,      // 우리 주사위가 굴러감 (양은 나온 눈)
        Killed,          // 자기 공격으로 적 병사나 기물을 쓰러뜨림
        UnitRevived,     // 쓰러진 병사가 우리 편으로 되살아남
        HpStep,          // 성벽 체력이 처음으로 10% 더 줄어듦 (20%마다면 2번에 한 번)
        LinedUp,         // 병사가 모두 줄을 섬
        Charged,         // 돌격을 시작함 (포탑도 이때부터 쏜다)
        Clashed,         // 병사가 상대 병사와 처음 맞붙음 (병사마다 한 번)
        UnitsLost,       // 시작 병사의 10%가 더 쓰러짐 (20%마다면 2번에 한 번)
        UnitTick,        // 이곳의 살아 있는 병사마다 시간이 지남 (횟수 대신 초)
        UnitHalved,      // 병사의 체력이 처음으로 절반 아래가 됨
        UnitHurt,        // 병사가 피해를 받음 (양은 받은 피해)
        SquadLost,       // 막사가 내보낸 병사가 모두 쓰러짐
        DuelEnded,       // 대결이 끝남 (남은 병사를 치우기 전)
        Reinforced,      // 막사의 지원군 병사가 나옴
        WallHit,         // 막사의 병사가 상대 성벽을 때림
        SelfDestructed,  // 병사가 적이나 성벽에 부딪혀 자폭함 (양은 그 병사의 피해 배율)
        AttackReady,     // 공격 속도만큼 기다림이 끝남 (평타, 사건으로 알리지 않고 SkillCaster가 센다)
    }
}
