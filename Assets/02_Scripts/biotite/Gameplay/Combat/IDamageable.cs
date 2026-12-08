namespace Combat
{
    // 피해를 받는 대상, 피해량 계산은 DamageCalculator에 맡긴다
    public interface IDamageable
    {
        public double Hp { get; }

        /// <summary>피해 정보를 받아 계산한 피해만큼 Hp를 줄인다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context);
    }
}
