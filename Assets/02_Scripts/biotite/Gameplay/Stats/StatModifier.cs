namespace Stats
{
    // 불변 스탯 수정치, 퍼센트는 소수 (10% = 0.1)
    public class StatModifier
    {
        public float Value { get; }
        public EStatModType ModType { get; }
        public object Source { get; }

        public StatModifier(float value, EStatModType modType, object source = null)
        {
            Value = value;
            ModType = modType;
            Source = source;
        }
    }
}
