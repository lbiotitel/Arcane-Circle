namespace Combat
{
    // 계산이 끝난 피해
    public readonly struct DamageResult
    {
        public readonly double Amount;
        public readonly bool IsCritical;
        public readonly bool IsKnockback;   // 맞은 쪽을 밀어내는지
        public readonly Entity Attacker;    // 때린 개체, 모르면 null

        /// <summary>피해량과 크리티컬·넉백 여부를 담아 만든다.</summary>
        /// <param name="amount">최종 피해량</param>
        /// <param name="isCritical">크리티컬이 터졌는지</param>
        /// <param name="isKnockback">넉백이 터졌는지</param>
        /// <param name="attacker">때린 개체, 모르면 null</param>
        public DamageResult(double amount, bool isCritical, bool isKnockback, Entity attacker = null)
        {
            Amount = amount;
            IsCritical = isCritical;
            IsKnockback = isKnockback;
            Attacker = attacker;
        }
    }
}
