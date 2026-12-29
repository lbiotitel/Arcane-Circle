namespace CastleSystem
{
    // 효과·패시브의 수치에 곱할 개수를 세는 방법 (에셋에 번호로 저장되니 번호를 바꾸지 않는다)
    public enum EAmountSource
    {
        One,                 // 고정
        KindCount,           // 우리 성의 그 종류 기물 수
        TagCount,            // 우리 성의 그 태그 기물 수
        StarKindCount,   // 별 칸에 놓인 그 종류 기물 수
        StarTagCount,    // 별 칸에 놓인 그 태그 기물 수
        StarAttack,      // 별 칸에 놓인 포탑의 공격력 합
        Rounds = 7,           // 놓은 뒤 지난 판 수
        HeldGold,            // 가진 골드
        LostHp,              // 우리 성이 잃은 체력
        EventPower,          // 사건이 폭발이면 그 피해 배율
        EventPrice,          // 사건을 일으킨 기물의 가격
        BlastCount,          // 이번 대결에서 우리 폭발이 터진 수
        EnemyStatusCount,    // 그 상태이상에 걸린 적 병사 수
        DistinctKindCount,   // 우리 성의 그 종류 기물 중 이름이 다른 것의 수
        PartCount,           // 우리 성의 기물 수 (판자 제외)
        StarNameCount,        // 별 칸에 놓인, 이름에 그 글자가 든 다른 기물 수
        StarAlone,       // 별 칸에 놓인 기물이 하나뿐이면 1
        NearbyUnits,     // 사건의 병사 주변에 있는 같은 막사 병사 수
        UnitsAlive,      // 살아 있는 우리 병사 수
        StarPrice,       // 별 칸에 놓인 기물의 가격 합
        StarPieces,      // 별 칸에 놓인 기물 수
        OnTopPieces,     // 판자 위에 놓인 기물 수
        SquadUnits,      // 이 막사가 부대로 내보내 살아 있는 병사 수
    }
}
