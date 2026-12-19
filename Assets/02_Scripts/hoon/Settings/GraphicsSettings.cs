using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SettingsSystem
{
    // 화면·품질 설정 값을 들고 화면, URP 에셋, 카메라, 캔버스에 적용한다
    public class GraphicsSettings
    {
        public const float MIN_RENDER_SCALE = 0.5f;
        public const float MIN_UI_SCALE = 0.8f;
        public const float MAX_UI_SCALE = 1.2f;

        private static readonly int[] SHADOW_RESOLUTIONS = { 0, 1024, 2048, 4096 };   // EShadowQuality 순서

        // 파일에 저장하는 값 묶음, 해상도가 0이면 저장한 적 없음
        [Serializable]
        public class GraphicsData
        {
            public int width;
            public int height;
            public FullScreenMode screenMode = FullScreenMode.FullScreenWindow;
            public bool vSync = true;
            public int frameLimit = 60;
            public EScreenQuality quality = EScreenQuality.High;
            public float renderScale = 1f;
            public EAntiAliasing antiAliasing = EAntiAliasing.Msaa2x;
            public EShadowQuality shadow = EShadowQuality.Medium;
            public EEffectAmount effects = EEffectAmount.Full;
            public float uiScale = 1f;
        }

        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private readonly Dictionary<CanvasScaler, Vector2> baseResolutions = new Dictionary<CanvasScaler, Vector2>();   // 캔버스별 원래 기준 해상도
        private UniversalRenderPipelineAsset pipeline;
        // 원래 값은 처음 한 번만 기억한다 (Managers를 다시 만들면 이미 바뀐 값을 원래 값으로 알게 되므로)
        private static bool originalSaved;
        private static float baseShadowDistance;
#if UNITY_EDITOR
        private static UniversalRenderPipelineAsset originalPipeline;
        private static float originalRenderScale;
        private static int originalMsaa;
        private static int originalShadowResolution;
#endif

        public FullScreenMode ScreenMode { get; private set; }
        public Vector2Int Resolution { get; private set; }
        public IReadOnlyList<Vector2Int> Resolutions => resolutions;   // 모니터가 지원하는 해상도 (주사율 중복 제외, 작은 것부터)
        public bool VSync { get; private set; }
        public int FrameLimit { get; private set; }   // 0이면 제한 없음
        public EScreenQuality Quality { get; private set; }
        public float RenderScale { get; private set; }
        public EAntiAliasing AntiAliasing { get; private set; }
        public EShadowQuality Shadow { get; private set; }
        public EEffectAmount Effects { get; private set; }
        public float UiScale { get; private set; }

        public event Action OnChanged;

        /// <summary>씬이 열릴 때마다 카메라·캔버스에 다시 적용하도록 구독한다.</summary>
        public GraphicsSettings()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>지원 해상도를 모으고 저장한 값을 적용한다 (해상도는 저장한 적이 있을 때만 바꾼다).</summary>
        /// <param name="data">저장한 값, 없으면 기본값</param>
        public void Load(GraphicsData data)
        {
            resolutions.Clear();
            foreach (UnityEngine.Resolution resolution in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(resolution.width, resolution.height);
                if (!resolutions.Contains(size))
                {
                    resolutions.Add(size);
                }
            }
            FindPipeline();
            bool saved = data.width > 0 && data.height > 0;
            Resolution = saved ? new Vector2Int(data.width, data.height) : new Vector2Int(Screen.width, Screen.height);
            ScreenMode = saved ? data.screenMode : Screen.fullScreenMode;
            SetValues(data);
            if (saved)
            {
                ApplyScreen();
            }
            Apply();
        }

        /// <summary>지금 값을 저장용 묶음으로 만든다.</summary>
        /// <returns>저장할 값</returns>
        public GraphicsData ToData()
        {
            return new GraphicsData
            {
                width = Resolution.x,
                height = Resolution.y,
                screenMode = ScreenMode,
                vSync = VSync,
                frameLimit = FrameLimit,
                quality = Quality,
                renderScale = RenderScale,
                antiAliasing = AntiAliasing,
                shadow = Shadow,
                effects = Effects,
                uiScale = UiScale
            };
        }

        /// <summary>화면 모드를 바꿔 바로 적용한다.</summary>
        /// <param name="mode">전체 화면·테두리 없는 창·창 모드</param>
        public void SetScreenMode(FullScreenMode mode)
        {
            ScreenMode = mode;
            ApplyScreen();
            OnChanged?.Invoke();
        }

        /// <summary>해상도를 바꿔 바로 적용한다.</summary>
        /// <param name="size">가로×세로 (픽셀)</param>
        public void SetResolution(Vector2Int size)
        {
            Resolution = size;
            ApplyScreen();
            OnChanged?.Invoke();
        }

        /// <summary>수직 동기화를 켜거나 끈다.</summary>
        /// <param name="on">켤지</param>
        public void SetVSync(bool on)
        {
            VSync = on;
            ApplyFrame();
            OnChanged?.Invoke();
        }

        /// <summary>최대 프레임을 바꾸고 수직 동기화를 끈다 (켜져 있으면 프레임이 모니터 주사율에 묶이기 때문).</summary>
        /// <param name="fps">최대 프레임, 0이면 제한 없음</param>
        public void SetFrameLimit(int fps)
        {
            FrameLimit = Mathf.Max(0, fps);
            VSync = false;
            ApplyFrame();
            OnChanged?.Invoke();
        }

        /// <summary>화면 품질을 고른다. 사용자 설정이 아니면 프리셋의 네 값을 한꺼번에 적용한다.</summary>
        /// <param name="quality">화면 품질</param>
        public void SetQuality(EScreenQuality quality)
        {
            Quality = quality;
            if (quality != EScreenQuality.Custom)
            {
                QualityValues values = QualityPreset.Get(quality);
                RenderScale = values.RenderScale;
                AntiAliasing = values.AntiAliasing;
                Shadow = values.Shadow;
                Effects = values.Effects;
                ApplyPipeline();
                ApplyCameraAntiAliasing();
            }
            OnChanged?.Invoke();
        }

        /// <summary>렌더 크기를 바꾸고 화면 품질을 사용자 설정으로 바꾼다.</summary>
        /// <param name="scale">렌더 크기 (0.5~1)</param>
        public void SetRenderScale(float scale)
        {
            RenderScale = Mathf.Clamp(scale, MIN_RENDER_SCALE, 1f);
            ApplyPipeline();
            ChangeCustom();
        }

        /// <summary>안티앨리어싱을 바꾸고 화면 품질을 사용자 설정으로 바꾼다.</summary>
        /// <param name="antiAliasing">안티앨리어싱</param>
        public void SetAntiAliasing(EAntiAliasing antiAliasing)
        {
            AntiAliasing = antiAliasing;
            ApplyPipeline();
            ApplyCameraAntiAliasing();
            ChangeCustom();
        }

        /// <summary>그림자 품질을 바꾸고 화면 품질을 사용자 설정으로 바꾼다.</summary>
        /// <param name="shadow">그림자 품질</param>
        public void SetShadow(EShadowQuality shadow)
        {
            Shadow = shadow;
            ApplyPipeline();
            ChangeCustom();
        }

        /// <summary>효과 양을 바꾸고 화면 품질을 사용자 설정으로 바꾼다 (기술 시전 때 읽으니 적용할 것은 없다).</summary>
        /// <param name="effects">효과 양</param>
        public void SetEffects(EEffectAmount effects)
        {
            Effects = effects;
            ChangeCustom();
        }

        /// <summary>UI 크기를 바꿔 모든 캔버스에 적용한다.</summary>
        /// <param name="scale">UI 크기 (0.8~1.2)</param>
        public void SetUiScale(float scale)
        {
            UiScale = Mathf.Clamp(scale, MIN_UI_SCALE, MAX_UI_SCALE);
            ApplyUiScale();
            OnChanged?.Invoke();
        }

        /// <summary>모든 값을 기본값으로 되돌린다 (해상도는 모니터 해상도, 테두리 없는 창).</summary>
        public void ResetToDefault()
        {
            GraphicsData data = new GraphicsData();
            Resolution = new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            ScreenMode = data.screenMode;
            SetValues(data);
            ApplyScreen();
            Apply();
            OnChanged?.Invoke();
        }

        /// <summary>지금 설정으로 예상 기기 부하를 계산한다.</summary>
        /// <returns>막대 길이와 단계</returns>
        public LoadEstimate EstimateLoad()
        {
            int refresh = Mathf.Max(1, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
            int fps = VSync ? refresh : FrameLimit <= 0 ? refresh * 2 : FrameLimit;
            QualityValues quality = new QualityValues(RenderScale, AntiAliasing, Shadow, Effects);
            return LoadEstimator.Estimate(Resolution, fps, quality, SystemInfo.graphicsMemorySize);
        }

        /// <summary>저장 묶음의 해상도 외 값을 옮긴다.</summary>
        /// <param name="data">옮길 값</param>
        private void SetValues(GraphicsData data)
        {
            VSync = data.vSync;
            FrameLimit = Mathf.Max(0, data.frameLimit);
            Quality = data.quality;
            RenderScale = Mathf.Clamp(data.renderScale, MIN_RENDER_SCALE, 1f);
            AntiAliasing = data.antiAliasing;
            Shadow = data.shadow;
            Effects = data.effects;
            UiScale = Mathf.Clamp(data.uiScale, MIN_UI_SCALE, MAX_UI_SCALE);
        }

        /// <summary>프리셋 항목이 바뀌었으니 사용자 설정으로 두고 알린다 (적용은 부른 쪽이 필요한 것만 한다).</summary>
        private void ChangeCustom()
        {
            Quality = EScreenQuality.Custom;
            OnChanged?.Invoke();
        }

        /// <summary>해상도 외 모든 값을 적용한다.</summary>
        private void Apply()
        {
            ApplyFrame();
            ApplyPipeline();
            ApplyCameraAntiAliasing();
            ApplyUiScale();
        }

        /// <summary>해상도와 화면 모드를 화면에 적용한다.</summary>
        private void ApplyScreen()
        {
            Screen.SetResolution(Resolution.x, Resolution.y, ScreenMode);
        }

        /// <summary>수직 동기화와 최대 프레임을 적용한다.</summary>
        private void ApplyFrame()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync || FrameLimit <= 0 ? -1 : FrameLimit;
        }

        /// <summary>렌더 크기·MSAA·그림자를 URP 에셋에 적용한다.</summary>
        private void ApplyPipeline()
        {
            if (pipeline == null)
            {
                return;
            }
            pipeline.renderScale = RenderScale;
            pipeline.msaaSampleCount = AntiAliasing == EAntiAliasing.Msaa4x ? 4 : AntiAliasing == EAntiAliasing.Msaa2x ? 2 : 1;
            pipeline.shadowDistance = Shadow == EShadowQuality.Off ? 0f : baseShadowDistance;
            if (Shadow != EShadowQuality.Off)
            {
                pipeline.mainLightShadowmapResolution = SHADOW_RESOLUTIONS[(int)Shadow];
            }
        }

        /// <summary>FXAA를 모든 카메라에 켜거나 끈다 (카메라를 찾으니 안티앨리어싱이 바뀌거나 씬이 열릴 때만 부른다).</summary>
        private void ApplyCameraAntiAliasing()
        {
            AntialiasingMode mode = AntiAliasing == EAntiAliasing.Fxaa ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                camera.GetUniversalAdditionalCameraData().antialiasing = mode;
            }
        }

        /// <summary>화면 크기에 맞춰 늘어나는 캔버스마다 기준 해상도를 UI 크기만큼 줄이거나 늘린다.</summary>
        private void ApplyUiScale()
        {
            foreach (CanvasScaler scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    continue;
                }
                if (!baseResolutions.TryGetValue(scaler, out Vector2 baseResolution))
                {
                    baseResolution = scaler.referenceResolution;
                    baseResolutions.Add(scaler, baseResolution);
                }
                scaler.referenceResolution = baseResolution / UiScale;
            }
        }

        /// <summary>쓰고 있는 URP 에셋을 찾고, 처음이면 원래 그림자 거리를 기억한다 (에디터에서는 끝날 때 원래 값으로 돌린다).</summary>
        private void FindPipeline()
        {
            if (pipeline != null)
            {
                return;
            }
            pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
            {
                Debug.LogWarning("[GraphicsSettings] URP 에셋을 찾지 못해 품질 설정을 적용하지 않음");
                return;
            }
            if (originalSaved)
            {
                return;
            }
            originalSaved = true;
            baseShadowDistance = pipeline.shadowDistance;
#if UNITY_EDITOR
            originalPipeline = pipeline;
            originalRenderScale = pipeline.renderScale;
            originalMsaa = pipeline.msaaSampleCount;
            originalShadowResolution = pipeline.mainLightShadowmapResolution;
            Application.quitting += RestorePipeline;
#endif
        }

#if UNITY_EDITOR
        /// <summary>Play를 끝낼 때 URP 에셋을 원래 값으로 돌려 에셋 파일이 바뀌지 않게 한다.</summary>
        private static void RestorePipeline()
        {
            Application.quitting -= RestorePipeline;
            originalSaved = false;
            originalPipeline.renderScale = originalRenderScale;
            originalPipeline.msaaSampleCount = originalMsaa;
            originalPipeline.shadowDistance = baseShadowDistance;
            originalPipeline.mainLightShadowmapResolution = originalShadowResolution;
        }
#endif

        /// <summary>새 씬의 카메라·캔버스에 FXAA와 UI 크기를 다시 적용한다.</summary>
        /// <param name="scene">열린 씬</param>
        /// <param name="mode">여는 방식</param>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            List<CanvasScaler> destroyed = new List<CanvasScaler>();
            foreach (CanvasScaler scaler in baseResolutions.Keys)
            {
                if (scaler == null)
                {
                    destroyed.Add(scaler);
                }
            }
            foreach (CanvasScaler scaler in destroyed)
            {
                baseResolutions.Remove(scaler);
            }
            ApplyCameraAntiAliasing();
            ApplyUiScale();
        }
    }
}
