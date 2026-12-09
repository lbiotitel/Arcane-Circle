namespace Stats
{
    // 불변 스탯 수정치, 퍼센트는 소수 (10% = 0.1)
    public class StatModifier
    {
        public double Value { get; }
        public EStatModType ModType { get; }
        public object Source { get; }

        /// <summary>수정치를 생성한다.</summary>
        /// <param name="value">수정 값 (퍼센트는 소수, 10% = 0.1)</param>
        /// <param name="modType">합산 방식</param>
        /// <param name="source">수정치를 건 주체 (일괄 제거용, 없으면 null)</param>
        public StatModifier(double value, EStatModType modType, object source = null)
        {
            Value = value;
            ModType = modType;
            Source = source;
        }
    }
}
