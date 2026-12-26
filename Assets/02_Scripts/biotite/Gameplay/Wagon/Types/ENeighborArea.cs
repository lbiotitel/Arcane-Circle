

namespace WagonSystem
{
    // 이웃 보너스와 기물 능력이 닿는 범위
    public enum ENeighborArea
    {
        Star = 0,      // 기물에 그린 별 칸에 놓인 기물 (번호는 에셋에 저장되어 바꾸지 않는다)
        Self = 4,      // 자기 자신만
        All = 5,       // 마차 전체 (자기 포함)
        OnTop = 6,     // 판자 위에 놓인 기물
        Enemies = 7,   // 대결 상대의 모든 기물 (패시브만)
    }
}
