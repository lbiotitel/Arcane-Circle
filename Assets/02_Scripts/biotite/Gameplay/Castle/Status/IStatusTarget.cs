namespace CastleSystem
{
    // 상태이상까지 걸리는 것 (병사), 기물은 멈추지 않아 IEffectTarget만 쓴다
    public interface IStatusTarget : IEffectTarget
    {
        public StatusHolder Status { get; }   // 걸린 상태이상
    }
}
