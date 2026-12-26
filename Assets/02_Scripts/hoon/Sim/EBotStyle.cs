namespace Sim
{
    // 시뮬레이션 봇이 기물을 고르는 성향
    public enum EBotStyle
    {
        Random,   // 살 수 있는 것 중 아무거나, 놓을 자리도 아무 데나
        Grade,    // 등급·가격이 높은 것부터, 합체 짝 옆에 놓는다
        Score,    // 배치 점수가 가장 많이 오르는 행동부터 (사기·바꾸기·다시 뽑기·옮기기)
    }
}
