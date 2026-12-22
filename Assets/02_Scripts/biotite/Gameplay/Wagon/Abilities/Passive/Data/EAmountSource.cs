namespace WagonSystem
{
    // 효과·패시브의 수치에 곱할 개수를 세는 방법
    public enum EAmountSource
    {
        One,                 // 고정
        KindCount,           // 우리 마차의 그 종류 기물 수
        TagCount,            // 우리 마차의 그 태그 기물 수
        AdjacentKindCount,   // 맞닿은 그 종류 기물 수
        AdjacentTagCount,    // 맞닿은 그 태그 기물 수
        AdjacentAttack,      // 맞닿은 포탑의 공격력 합
        BrokenCount,         // 부서진 우리 기물 수
        Rounds,              // 놓은 뒤 지난 판 수
        HeldGold,            // 가진 골드
        LostHp,              // 자기가 잃은 체력
        EventPower,          // 사건이 폭발이면 그 피해 배율
        EventPrice,          // 사건을 일으킨 기물의 가격
        BlastCount,          // 이번 대결에서 우리 폭발이 터진 수
        EnemyStatusCount,    // 그 상태이상에 걸린 적 기물 수
        DistinctKindCount,   // 우리 마차의 그 종류 기물 중 이름이 다른 것의 수
        PartCount,           // 우리 마차의 기물 수 (판자 제외)
        RowNameCount,        // 같은 줄에서 이름에 그 글자가 든 다른 기물 수
        AdjacentAlone,       // 맞닿은 기물이 하나뿐이면 1
    }
}
