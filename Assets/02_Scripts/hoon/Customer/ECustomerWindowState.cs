namespace Customer
{
    // 손님 창구 상태
    public enum ECustomerWindowState
    {
        Closed,     // 밤, 셔터 내림
        Empty,      // 영업 중, 벨을 기다림
        Arriving,   // 손님이 걸어오는 중
        Talking,    // 요청을 보여 주고 선택을 기다림
        Trading,    // 수락한 거래 처리 중
        Leaving,    // 손님이 떠나는 중
    }
}
