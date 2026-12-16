namespace Combat
{
    // 계산이 끝난 피해
    public readonly struct DamageResult
    {
        public readonly double Amount;
        public readonly bool IsCritical;
        public readonly bool IsKnockback;   // 맞은 쪽을 밀어내는지
        public readonly object Attacker;    // 때린 개체나 기물, 모르면 null
        public readonly bool IsStatus;      // 상태이상이 준 피해인지

        /// <summary>피해량과 크리티컬·넉백 여부를 담아 만든다.</summary>
        /// <param name="amount">최종 피해량</param>
        /// <param name="isCritical">크리티컬이 터졌는지</param>
        /// <param name="isKnockback">넉백이 터졌는지</param>
        /// <param name="attacker">때린 개체나 기물, 모르면 null</param>
        /// <param name="isStatus">상태이상이 준 피해인지</param>
        public DamageResult(double amount, bool isCritical, bool isKnockback, object attacker = null, bool isStatus = false)
        {
            Amount = amount;
            IsCritical = isCritical;
            IsKnockback = isKnockback;
            Attacker = attacker;
            IsStatus = isStatus;
        }
    }
}
