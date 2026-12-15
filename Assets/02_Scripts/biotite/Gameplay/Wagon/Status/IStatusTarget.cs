using Combat;

namespace WagonSystem
{
    // 상태이상이 걸리는 것 (병사·부품)
    public interface IStatusTarget : ITargetable
    {
        public StatusHolder Status { get; }   // 걸린 상태이상
    }
}
