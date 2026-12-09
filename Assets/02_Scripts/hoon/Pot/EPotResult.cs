namespace Pot
{
    // 항아리 합성 결과 종류
    public enum EPotResult
    {
        Success,   // 높은 쪽보다 한 등급 위 마법서
        Keep,      // 넣은 두 등급 중 하나의 마법서
        Fail,      // 둘 다 사라짐
    }
}
