using System;

// 큰 수를 한글 단위로 줄여 표시한다 (예: 1,000,000 → 100만)
public static class NumberFormatter
{
    private static readonly string[] units = { "", "만", "억", "조", "경", "해", "자", "양", "구" };   // 4자리마다 붙는 한글 단위

    /// <summary>1만 미만은 그대로, 이상은 큰 단위 두 개까지 정수로 붙여 만든다 (예: 1억 2345만, 아랫단위가 0이면 생략).</summary>
    /// <param name="amount">표시할 수</param>
    /// <returns>표시 문자열</returns>
    public static string ToKorean(double amount)
    {
        if (amount < 10000d) return amount.ToString("N0");
        int unit = 0;
        double scaled = amount;
        while (scaled >= 10000d && unit < units.Length - 1)
        {
            scaled /= 10000d;
            unit++;
        }
        if (scaled >= 10000d) return amount.ToString("0.0e0");
        double upper = Math.Floor(scaled);
        double lower = Math.Floor((scaled - upper) * 10000d + 1e-6);   // 나눗셈 오차로 9999.999가 되는 것을 막는다
        if (lower >= 10000d) { upper += 1d; lower = 0d; }
        return lower > 0d ? $"{upper}{units[unit]} {lower}{units[unit - 1]}" : $"{upper}{units[unit]}";
    }
}
