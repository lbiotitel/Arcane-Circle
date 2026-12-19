using System;
using NUnit.Framework;

namespace SettingsSystem.Tests
{
    // QualityPreset의 단계별 값 테스트
    public class QualityPresetTests
    {
        // 높음은 지금 게임 기본값: 렌더 100%, MSAA 2x, 그림자 보통, 효과 전부
        [Test]
        public void Get_High_DefaultValues()
        {
            QualityValues values = QualityPreset.Get(EScreenQuality.High);

            Assert.AreEqual(1f, values.RenderScale);
            Assert.AreEqual(EAntiAliasing.Msaa2x, values.AntiAliasing);
            Assert.AreEqual(EShadowQuality.Medium, values.Shadow);
            Assert.AreEqual(EEffectAmount.Full, values.Effects);
        }

        // 단계가 오를수록 네 값이 모두 같거나 높다
        [Test]
        public void Get_HigherQuality_NeverLower()
        {
            for (EScreenQuality quality = EScreenQuality.Medium; quality <= EScreenQuality.Ultra; quality++)
            {
                QualityValues lower = QualityPreset.Get(quality - 1);
                QualityValues higher = QualityPreset.Get(quality);

                Assert.GreaterOrEqual(higher.RenderScale, lower.RenderScale, quality.ToString());
                Assert.GreaterOrEqual((int)higher.AntiAliasing, (int)lower.AntiAliasing, quality.ToString());
                Assert.GreaterOrEqual((int)higher.Shadow, (int)lower.Shadow, quality.ToString());
                Assert.GreaterOrEqual((int)higher.Effects, (int)lower.Effects, quality.ToString());
            }
        }

        // 사용자 설정에는 프리셋 값이 없다
        [Test]
        public void Get_Custom_Throws()
        {
            Assert.Throws<ArgumentException>(() => QualityPreset.Get(EScreenQuality.Custom));
        }
    }
}
