namespace WagonSystem
{
    // 피해 한 번: 맞는 쪽이 정보를 적고, 효과들이 고쳐 쓰고, 적힌 대로 맞는다
    public class HitDraft
    {
        public IStatusTarget Target { get; private set; }   // 맞는 기물이나 병사

        public double Rate { get; set; }                    // 받는 피해에 곱할 배율 (기물만)

        public PlacedPart Guardian { get; set; }            // 피해를 나눠 받을 기물, 없으면 null (기물만)
        public double GuardRatio { get; set; }              // 나눠 받을 비율

        public bool IsSurviving { get; set; }                  // 쓰러질 피해를 한 번 체력 1로 버티는지 (병사만)

        /// <summary>새 피해를 적고 지난 피해에서 고친 것을 지운다.</summary>
        /// <param name="target">맞는 기물이나 병사</param>
        public void Reset(IStatusTarget target)
        {
            Target = target;
            Rate = 1d;
            Guardian = null;
            GuardRatio = 0d;
            IsSurviving = false;
        }
    }

    // 회복 한 번: 회복하는 기물이 적고, 효과들이 고쳐 쓰고, 적힌 대로 회복한다
    public class HealDraft
    {
        public IStatusTarget Target { get; private set; }   // 회복하는 기물
        public double Cut { get; set; }                     // 줄어들 회복 비율
        public double ShieldLimit { get; set; }             // 넘친 회복으로 채울 수 있는 보호막 한도, 0이면 보호막이 안 됨

        /// <summary>새 회복을 적고 지난 회복에서 고친 것을 지운다.</summary>
        /// <param name="target">회복하는 기물</param>
        public void Reset(IStatusTarget target)
        {
            Target = target;
            Cut = 0d;
            ShieldLimit = 0d;
        }
    }
}
