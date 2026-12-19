using Combat;
using Stats;

namespace WagonSystem
{
    // 상태이상이 걸리는 것 (병사·기물)
    public interface IStatusTarget : ITargetable
    {
        public StatusHolder Status { get; }   // 걸린 상태이상
        public StatContainer Stats { get; }   // 상태이상이 바꾸는 스탯
    }
}
