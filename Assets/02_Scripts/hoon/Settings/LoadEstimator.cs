using UnityEngine;

namespace SettingsSystem
{
    // 고른 그래픽 설정과 그래픽카드 메모리로 기기 부하를 어림한다 (실제 측정이 아닌 예상치)
    public static class LoadEstimator
    {
        private const float BASE_PIXELS = 1920f * 1080f;   // 이 화소 수를 1로 본다
        private const float BASE_FPS = 60f;                // 이 프레임을 1로 본다
        private const float BASE_GPU_MB = 4096f;           // 이 그래픽 메모리를 성능 1로 본다
        private const float MIN_GPU_MB = 512f;             // 메모리를 못 읽으면 이 값으로 본다
        private const float FULL_SCORE = 8f;               // 이 점수면 막대가 가득 찬다

        private static readonly float[] LEVEL_LIMITS = { 0.25f, 0.5f, 0.75f };   // 보통·높음·매우 높음이 시작되는 막대 길이
        private static readonly float[] AA_COST = { 0f, 0.05f, 0.2f, 0.4f };     // EAntiAliasing 순서
        private static readonly float[] SHADOW_COST = { 0f, 0.1f, 0.2f, 0.4f };  // EShadowQuality 순서
        private static readonly float[] EFFECT_COST = { 0f, 0.15f, 0.3f };       // EEffectAmount 순서

        /// <summary>설정으로 예상 부하를 계산한다.</summary>
        /// <param name="resolution">해상도</param>
        /// <param name="fps">목표 프레임</param>
        /// <param name="quality">렌더 크기·안티앨리어싱·그림자·효과 양</param>
        /// <param name="gpuMemoryMb">그래픽카드 메모리 (MB)</param>
        /// <returns>막대 길이와 단계</returns>
        public static LoadEstimate Estimate(Vector2Int resolution, int fps, QualityValues quality, int gpuMemoryMb)
        {
            float pixels = resolution.x * resolution.y * quality.RenderScale * quality.RenderScale / BASE_PIXELS;
            float frames = fps / BASE_FPS;
            float features = 1f + AA_COST[(int)quality.AntiAliasing] + SHADOW_COST[(int)quality.Shadow] + EFFECT_COST[(int)quality.Effects];
            float device = Mathf.Max(gpuMemoryMb, MIN_GPU_MB) / BASE_GPU_MB;
            float ratio = Mathf.Clamp01(pixels * frames * features / device / FULL_SCORE);
            return new LoadEstimate(ratio, ToLevel(ratio));
        }

        /// <summary>막대 길이를 부하 단계로 바꾼다.</summary>
        /// <param name="ratio">막대 길이 (0~1)</param>
        /// <returns>부하 단계</returns>
        private static ELoadLevel ToLevel(float ratio)
        {
            int level = 0;
            while (level < LEVEL_LIMITS.Length && ratio >= LEVEL_LIMITS[level])
            {
                level++;
            }
            return (ELoadLevel)level;
        }
    }
}
