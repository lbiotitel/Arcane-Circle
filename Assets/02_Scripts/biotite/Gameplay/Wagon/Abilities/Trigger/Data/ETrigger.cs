namespace WagonSystem
{
    // 기물 능력이 반응하는 대결 사건 (에셋에 번호로 저장되니 새 사건은 끝에 더한다)
    public enum ETrigger
    {
        DuelStart,   // 대결이 시작됨
        Fired,       // 포탑·성이 쏘거나 막사의 병사가 공격함
        Broken,      // 기물이 부서짐
        UnitDied,    // 병사가 쓰러짐 (시간이 끝나 돌아간 것은 아님)
        Hit,             // 공격이 상대 병사나 기물에 맞음
        StatusApplied,   // 상대에게 상태이상을 걺
        Timer,           // 시간이 지남 (횟수 대신 초)
        Struck,          // 기물이 공격에 맞음
        Hurt,            // 기물이 어떤 이유로든 체력을 잃음
        Critical,        // 치명타가 남
        Blasted,         // 폭발이 터짐
        Destroyed,       // 자기 공격으로 적 기물을 부숨
        ThornsDealt,     // 가시로 피해를 줌
        Activated,       // 기물이 능력을 발동함
        Healed,          // 회복 효과가 발동함
        SquadOut,        // 막사가 부대를 부름
        UnitSpawned,     // 병사가 나옴
        ChampionWon,     // 우리 투사가 결투에서 이김
        EnergySpent,     // 행동력을 씀 (횟수 대신 양)
        EnergyFull,      // 행동력이 가득 찬 채 시간이 지남 (횟수 대신 초)
        Shielded,        // 기물이 보호막을 얻음 (횟수 대신 양)
        DamageShared,    // 피해를 대신 받음 (횟수 대신 양)
        Evaded,          // 기물이 공격을 피함
        Revived,         // 부서진 기물이 되살아남
        Leeched,         // 흡혈로 체력을 회복함 (양은 회복한 양)
        Restored,        // 기물이 체력을 회복함 (양은 회복한 양)
        Drained,         // 기물이 효과로 체력을 잃음 (양은 잃은 양)
        AirKilled,       // 떠 있는 적 공중군을 쓰러뜨림
        DiceRolled,      // 우리 주사위가 굴러감 (양은 나온 눈)
        Killed,          // 자기 공격으로 적 병사나 기물을 쓰러뜨림
        UnitRevived,     // 쓰러진 병사가 우리 편으로 되살아남
    }
}
