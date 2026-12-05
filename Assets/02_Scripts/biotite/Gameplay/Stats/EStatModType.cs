namespace Stats
{
    // 모디파이어 종류
    public enum EStatModType
    {
        Flat,           // 고정값 합산 (+10)
        PercentAdd,     // 증가(%) 합산 (0.1 = +10%)
        PercentMult,    // 배율 곱 (0.1 = ×1.1)
    }
}
