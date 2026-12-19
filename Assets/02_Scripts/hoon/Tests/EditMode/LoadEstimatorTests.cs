using NUnit.Framework;
using UnityEngine;

namespace SettingsSystem.Tests
{
    // LoadEstimator의 예상 부하 계산 테스트
    public class LoadEstimatorTests
    {
        private static readonly Vector2Int FHD = new Vector2Int(1920, 1080);
        private static readonly Vector2Int UHD = new Vector2Int(3840, 2160);

        // 1080p·60프레임·낮음은 8GB 그래픽카드에서 낮음
        [Test]
        public void Estimate_FhdLowPreset_Low()
        {
            LoadEstimate load = LoadEstimator.Estimate(FHD, 60, QualityPreset.Get(EScreenQuality.Low), 8192);

            Assert.AreEqual(ELoadLevel.Low, load.Level);
        }

        // 4K·144프레임·울트라는 4GB 그래픽카드에서 매우 높음이고 막대가 가득 찬다
        [Test]
        public void Estimate_UhdUltraWeakGpu_VeryHighFull()
        {
            LoadEstimate load = LoadEstimator.Estimate(UHD, 144, QualityPreset.Get(EScreenQuality.Ultra), 4096);

            Assert.AreEqual(ELoadLevel.VeryHigh, load.Level);
            Assert.AreEqual(1f, load.Ratio);
        }

        // 같은 설정이면 그래픽 메모리가 작을수록 부하가 크다
        [Test]
        public void Estimate_SmallerGpu_HigherRatio()
        {
            QualityValues high = QualityPreset.Get(EScreenQuality.High);

            Assert.Greater(LoadEstimator.Estimate(FHD, 60, high, 2048).Ratio, LoadEstimator.Estimate(FHD, 60, high, 8192).Ratio);
        }

        // 품질 단계가 오르면 부하가 줄지 않는다
        [Test]
        public void Estimate_HigherQuality_NotLower()
        {
            float previous = 0f;
            for (EScreenQuality quality = EScreenQuality.Low; quality <= EScreenQuality.Ultra; quality++)
            {
                float ratio = LoadEstimator.Estimate(FHD, 60, QualityPreset.Get(quality), 4096).Ratio;

                Assert.GreaterOrEqual(ratio, previous, quality.ToString());
                previous = ratio;
            }
        }

        // 그래픽 메모리를 못 읽어(0) 0으로 나누지 않고 0~1 사이 값을 준다
        [Test]
        public void Estimate_ZeroGpuMemory_RatioInRange()
        {
            LoadEstimate load = LoadEstimator.Estimate(FHD, 60, QualityPreset.Get(EScreenQuality.High), 0);

            Assert.That(load.Ratio, Is.InRange(0f, 1f));
        }
    }
}
