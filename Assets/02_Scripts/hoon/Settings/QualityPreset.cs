using System;

namespace SettingsSystem
{
    // 화면 품질 단계별 렌더 크기·안티앨리어싱·그림자·효과 양
    public static class QualityPreset
    {
        private static readonly QualityValues[] PRESETS =
        {
            new QualityValues(0.7f, EAntiAliasing.Off, EShadowQuality.Off, EEffectAmount.Low),         // 낮음
            new QualityValues(0.85f, EAntiAliasing.Fxaa, EShadowQuality.Low, EEffectAmount.Medium),    // 보통
            new QualityValues(1f, EAntiAliasing.Msaa2x, EShadowQuality.Medium, EEffectAmount.Full),    // 높음
            new QualityValues(1f, EAntiAliasing.Msaa4x, EShadowQuality.High, EEffectAmount.Full)       // 울트라
        };

        /// <summary>화면 품질 단계의 값을 돌려준다.</summary>
        /// <param name="quality">화면 품질 (Custom 제외)</param>
        /// <returns>그 단계의 네 값</returns>
        public static QualityValues Get(EScreenQuality quality)
        {
            if (quality == EScreenQuality.Custom)
            {
                throw new ArgumentException("사용자 설정에는 프리셋 값이 없다", nameof(quality));
            }
            return PRESETS[(int)quality - 1];
        }
    }
}
