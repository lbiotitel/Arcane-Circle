namespace Prototype.Runner
{
    // 이웃 보너스가 닿는 범위
    public enum ENeighborArea
    {
        Adjacent,   // 상하좌우로 맞닿은 부품
        Around,     // 대각선까지 주변 8칸
        Row,        // 같은 가로줄 전체
        Front,      // 같은 세로줄의 앞쪽 전체
    }
}
