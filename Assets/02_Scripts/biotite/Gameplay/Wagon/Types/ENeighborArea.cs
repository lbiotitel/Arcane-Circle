

namespace WagonSystem
{
    // 이웃 보너스와 기물 능력이 닿는 범위
    public enum ENeighborArea
    {
        Adjacent,   // 상하좌우로 맞닿은 기물
        Around,     // 대각선까지 주변 8칸
        Row,        // 기물 기준 같은 가로줄 전체 (90° 돌리면 세로줄)
        Front,      // 기물이 바라보는 쪽 전체 (회전을 따라 돈다)
        Self,       // 자기 자신만
        All,        // 마차 전체 (자기 포함)
        OnTop,      // 판자 위에 놓인 기물
        Enemies,    // 대결 상대의 모든 기물 (패시브만)
    }
}
