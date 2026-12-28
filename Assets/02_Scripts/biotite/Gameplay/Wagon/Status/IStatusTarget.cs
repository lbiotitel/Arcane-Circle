using Combat;
using Stats;

namespace WagonSystem
{
    // 상태이상·강화가 걸리고 체력을 회복하는 것 (병사·기물)
    public interface IStatusTarget : ITargetable
    {
        public StatusHolder Status { get; }   // 걸린 상태이상
        public StatContainer Stats { get; }   // 상태이상이 바꾸는 스탯
        public StatBoosts Boosts { get; }     // 능력으로 받은 강화
        public double MaxHp { get; }
        public double HpScale { get; }        // 시트 체력을 대결 체력으로 바꾸는 배율

        /// <summary>살아 있으면 체력을 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        public void Heal(double amount);
    }
}
