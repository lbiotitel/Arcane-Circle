using Combat;
using Stats;

namespace CastleSystem
{
    // 능력의 강화와 회복을 받는 것 (병사·기물)
    public interface IEffectTarget : ITargetable
    {
        public StatContainer Stats { get; }   // 지금 스탯
        public StatBoosts Boosts { get; }     // 능력으로 받은 강화
        public double MaxHp { get; }

        /// <summary>살아 있으면 체력을 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount);
    }
}
