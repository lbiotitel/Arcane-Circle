namespace Prototype.Runner
{
    // 러너 한 판의 단계
    public enum ERunPhase
    {
        Contract,   // 첫 거래처 계약
        Prep,       // 출발 준비·아침 손질 (마차 조립)
        Day,        // 낮: 달리며 싸움
        Lord,       // 지역 경계 영주와 싸움 (마차 멈춤)
        Reward,     // 교역로 개척 카드 고르기 (시간 멈춤)
        Night,      // 밤 야영: 짐 더미를 가방에 정리
        Morning,    // 아침 길거리 장사
        Dead,       // 쓰러짐 (판 끝)
    }
}
