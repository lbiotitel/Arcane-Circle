namespace Combat
{
    // 계산이 끝난 피해
    public readonly struct DamageResult
    {
        public readonly double Amount;
        public readonly bool IsCritical;

        /// <summary>피해량과 크리티컬 여부를 담아 만든다.</summary>
        /// <param name="amount">최종 피해량</param>
        /// <param name="isCritical">크리티컬이 터졌는지</param>
        public DamageResult(double amount, bool isCritical)
        {
            Amount = amount;
            IsCritical = isCritical;
        }
    }
}
