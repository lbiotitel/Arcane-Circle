namespace SettingsSystem
{
    // 예상 기기 부하, 막대 길이와 단계
    public readonly struct LoadEstimate
    {
        public float Ratio { get; }        // 막대 길이 (0~1)
        public ELoadLevel Level { get; }

        /// <summary>막대 길이와 단계를 묶는다.</summary>
        /// <param name="ratio">막대 길이 (0~1)</param>
        /// <param name="level">부하 단계</param>
        public LoadEstimate(float ratio, ELoadLevel level)
        {
            Ratio = ratio;
            Level = level;
        }
    }
}
