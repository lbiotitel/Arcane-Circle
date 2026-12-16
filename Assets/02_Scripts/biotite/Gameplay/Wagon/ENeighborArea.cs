

namespace WagonSystem
{
    // 이웃 보너스와 기물 능력이 닿는 범위
    public enum ENeighborArea
    {
        Adjacent,   // 상하좌우로 맞닿은 기물
        Around,     // 대각선까지 주변 8칸
        Row,        // 같은 가로줄 전체
        Front,      // 같은 세로줄의 앞쪽 전체
        Self,       // 자기 자신만
        All,        // 마차 전체 (자기 포함)
        OnTop,      // 판자 위에 놓인 기물
    }
}
