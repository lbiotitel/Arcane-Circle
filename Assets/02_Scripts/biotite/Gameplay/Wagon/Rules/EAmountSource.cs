namespace WagonSystem
{
    // 효과·규칙의 수치에 곱할 개수를 세는 방법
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
    }
}
