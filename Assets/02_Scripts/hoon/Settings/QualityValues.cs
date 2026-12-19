namespace SettingsSystem
{
    // 화면 품질 프리셋이 한꺼번에 정하는 네 값
    public readonly struct QualityValues
    {
        public float RenderScale { get; }
        public EAntiAliasing AntiAliasing { get; }
        public EShadowQuality Shadow { get; }
        public EEffectAmount Effects { get; }

        /// <summary>네 값을 묶는다.</summary>
        /// <param name="renderScale">렌더 크기 (0.5~1)</param>
        /// <param name="antiAliasing">안티앨리어싱</param>
        /// <param name="shadow">그림자 품질</param>
        /// <param name="effects">효과 양</param>
        public QualityValues(float renderScale, EAntiAliasing antiAliasing, EShadowQuality shadow, EEffectAmount effects)
        {
            RenderScale = renderScale;
            AntiAliasing = antiAliasing;
            Shadow = shadow;
            Effects = effects;
        }
    }
}
