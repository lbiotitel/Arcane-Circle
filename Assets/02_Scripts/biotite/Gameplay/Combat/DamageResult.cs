namespace Combat
{
    // 계산이 끝난 피해
    public readonly struct DamageResult
    {
        public readonly double Amount;
        public readonly bool IsCritical;
        public readonly double KnockbackPower;   // 맞은 쪽을 밀어내는 힘 (m), 0이면 밀지 않는다
        public readonly object Attacker;    // 때린 개체나 기물, 모르면 null
        public readonly bool IsStatus;      // 상태이상이 준 피해인지
        public readonly EDamageKind Kind;   // 화상·독인지
        public readonly int HitWeight;      // 명중으로 세는 무게, 0이면 빔이 이어서 때린 것

        /// <summary>피해량과 크리티컬 여부, 넉백 힘을 담아 만든다.</summary>
        /// <param name="amount">최종 피해량</param>
        /// <param name="isCritical">크리티컬이 터졌는지</param>
        /// <param name="knockbackPower">넉백 힘 (m)</param>
        /// <param name="attacker">때린 개체나 기물, 모르면 null</param>
        /// <param name="isStatus">상태이상이 준 피해인지</param>
        /// <param name="kind">화상·독인지</param>
        /// <param name="hitWeight">명중으로 세는 무게</param>
        public DamageResult(double amount, bool isCritical, double knockbackPower, object attacker = null, bool isStatus = false, EDamageKind kind = EDamageKind.Normal, int hitWeight = 1)
        {
            Amount = amount;
            IsCritical = isCritical;
            KnockbackPower = knockbackPower;
            Attacker = attacker;
            IsStatus = isStatus;
            Kind = kind;
            HitWeight = hitWeight;
        }

        /// <summary>피해량만 바꾼 결과를 만든다 (실제로 깎인 양을 적을 때 쓴다).</summary>
        /// <param name="amount">피해량</param>
        /// <returns>바꾼 결과</returns>
        public DamageResult WithAmount(double amount)
        {
            return new DamageResult(amount, IsCritical, KnockbackPower, Attacker, IsStatus, Kind, HitWeight);
        }
    }
}
