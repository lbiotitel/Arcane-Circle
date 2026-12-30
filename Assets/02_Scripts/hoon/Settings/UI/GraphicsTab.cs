using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 그래픽 탭: 기기 부하와 화면·품질 줄을 그리고 고른 값을 바로 그래픽 설정에 넣는다
    public class GraphicsTab : MonoBehaviour
    {
        private static readonly FullScreenMode[] SCREEN_MODES = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };   // 표시 모드 버튼 순서
        private static readonly int[] FRAME_LIMITS = { 30, 60, 120, 144, 0 };   // 0은 제한 없음
        private static readonly string[] FRAME_NAMES = { "30", "60", "120", "144", "제한 없음" };
        private static readonly string[] QUALITY_NAMES = { "사용자 설정", "낮음", "보통", "높음", "울트라" };   // EScreenQuality 순서
        private static readonly string[] ANTI_ALIASING_NAMES = { "끔", "FXAA", "MSAA 2x", "MSAA 4x" };
        private static readonly string[] SHADOW_NAMES = { "끔", "낮음", "보통", "높음" };
        private static readonly string[] EFFECT_NAMES = { "줄임", "보통", "전부" };

        [SerializeField] private LoadMeterView loadMeter;
        [SerializeField] private TMP_Dropdown quality;
        [SerializeField] private SegmentedControl screenMode;   // 전체 화면·테두리 없는 창·창 모드
        [SerializeField] private TMP_Dropdown resolution;
        [SerializeField] private SegmentedControl vSync;        // 끔·켬
        [SerializeField] private TMP_Dropdown frameLimit;       // 고르면 수직 동기화가 꺼진다
        [SerializeField] private Slider renderScale;            // 50~100 (%)
        [SerializeField] private TMP_Text renderScaleValue;
        [SerializeField] private TMP_Dropdown antiAliasing;
        [SerializeField] private TMP_Dropdown shadow;
        [SerializeField] private TMP_Dropdown effects;
        [SerializeField] private Slider uiScale;                // 80~120 (%), 끄는 동안은 숫자만 바꾸고 손을 떼면 적용
        [SerializeField] private SliderDrag uiScaleDrag;
        [SerializeField] private TMP_Text uiScaleValue;
        [SerializeField] private Button resetButton;

        private GraphicsSettings settings;   // 켜져 있는 동안 구독 중인 설정

        /// <summary>고정 목록과 해상도 목록을 채우고 위젯 이벤트를 연결한다.</summary>
        private void Awake()
        {
            List<string> resolutionNames = new List<string>();
            foreach (Vector2Int size in Managers.Settings.Graphics.Resolutions)
            {
                resolutionNames.Add($"{size.x} × {size.y}");
            }
            SetOptions(resolution, resolutionNames.ToArray());
            SetOptions(quality, QUALITY_NAMES);
            SetOptions(frameLimit, FRAME_NAMES);
            SetOptions(antiAliasing, ANTI_ALIASING_NAMES);
            SetOptions(shadow, SHADOW_NAMES);
            SetOptions(effects, EFFECT_NAMES);
            quality.onValueChanged.AddListener(HandleQualityChanged);
            screenMode.OnSelected += HandleScreenModeChanged;
            resolution.onValueChanged.AddListener(HandleResolutionChanged);
            vSync.OnSelected += HandleVSyncChanged;
            frameLimit.onValueChanged.AddListener(HandleFrameLimitChanged);
            renderScale.onValueChanged.AddListener(HandleRenderScaleChanged);
            antiAliasing.onValueChanged.AddListener(HandleAntiAliasingChanged);
            shadow.onValueChanged.AddListener(HandleShadowChanged);
            effects.onValueChanged.AddListener(HandleEffectsChanged);
            uiScale.onValueChanged.AddListener(HandleUiScaleChanged);
            uiScaleDrag.OnReleased += HandleUiScaleReleased;
            resetButton.onClick.AddListener(HandleResetClicked);
        }

        /// <summary>위젯 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            quality.onValueChanged.RemoveListener(HandleQualityChanged);
            screenMode.OnSelected -= HandleScreenModeChanged;
            resolution.onValueChanged.RemoveListener(HandleResolutionChanged);
            vSync.OnSelected -= HandleVSyncChanged;
            frameLimit.onValueChanged.RemoveListener(HandleFrameLimitChanged);
            renderScale.onValueChanged.RemoveListener(HandleRenderScaleChanged);
            antiAliasing.onValueChanged.RemoveListener(HandleAntiAliasingChanged);
            shadow.onValueChanged.RemoveListener(HandleShadowChanged);
            effects.onValueChanged.RemoveListener(HandleEffectsChanged);
            uiScale.onValueChanged.RemoveListener(HandleUiScaleChanged);
            uiScaleDrag.OnReleased -= HandleUiScaleReleased;
            resetButton.onClick.RemoveListener(HandleResetClicked);
        }

        /// <summary>설정이 바뀌면 다시 그리도록 구독하고 지금 값을 그린다.</summary>
        private void OnEnable()
        {
            settings = Managers.Settings.Graphics;
            settings.OnChanged += Refresh;
            Refresh();
        }

        /// <summary>설정 구독을 푼다.</summary>
        private void OnDisable()
        {
            settings.OnChanged -= Refresh;
        }

        /// <summary>지금 설정으로 모든 줄과 기기 부하를 알림 없이 그린다.</summary>
        public void Refresh()
        {
            resolution.SetValueWithoutNotify(Mathf.Max(0, IndexOf(settings.Resolutions, settings.Resolution)));
            quality.SetValueWithoutNotify((int)settings.Quality);
            screenMode.Select(System.Array.IndexOf(SCREEN_MODES, settings.ScreenMode));
            vSync.Select(settings.VSync ? 1 : 0);
            frameLimit.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(FRAME_LIMITS, settings.FrameLimit)));
            renderScale.SetValueWithoutNotify(Mathf.Round(settings.RenderScale * 100f));
            renderScaleValue.text = $"{Mathf.RoundToInt(settings.RenderScale * 100f)}%";
            antiAliasing.SetValueWithoutNotify((int)settings.AntiAliasing);
            shadow.SetValueWithoutNotify((int)settings.Shadow);
            effects.SetValueWithoutNotify((int)settings.Effects);
            uiScale.SetValueWithoutNotify(Mathf.Round(settings.UiScale * 100f));
            uiScaleValue.text = $"{Mathf.RoundToInt(settings.UiScale * 100f)}%";
            loadMeter.Set(settings.EstimateLoad());
        }

        /// <summary>고른 화면 품질을 적용한다.</summary>
        /// <param name="index">EScreenQuality 번호</param>
        private void HandleQualityChanged(int index)
        {
            settings.SetQuality((EScreenQuality)index);
        }

        /// <summary>고른 표시 모드를 적용한다.</summary>
        /// <param name="index">표시 모드 버튼 번호</param>
        private void HandleScreenModeChanged(int index)
        {
            settings.SetScreenMode(SCREEN_MODES[index]);
        }

        /// <summary>고른 해상도를 적용한다.</summary>
        /// <param name="index">해상도 목록 번호</param>
        private void HandleResolutionChanged(int index)
        {
            settings.SetResolution(settings.Resolutions[index]);
        }

        /// <summary>수직 동기화를 켜거나 끈다.</summary>
        /// <param name="index">0 끔, 1 켬</param>
        private void HandleVSyncChanged(int index)
        {
            settings.SetVSync(index == 1);
        }

        /// <summary>고른 최대 프레임을 적용한다.</summary>
        /// <param name="index">프레임 목록 번호</param>
        private void HandleFrameLimitChanged(int index)
        {
            settings.SetFrameLimit(FRAME_LIMITS[index]);
        }

        /// <summary>렌더 크기를 적용한다.</summary>
        /// <param name="value">렌더 크기 (%)</param>
        private void HandleRenderScaleChanged(float value)
        {
            settings.SetRenderScale(value / 100f);
        }

        /// <summary>고른 안티앨리어싱을 적용한다.</summary>
        /// <param name="index">EAntiAliasing 번호</param>
        private void HandleAntiAliasingChanged(int index)
        {
            settings.SetAntiAliasing((EAntiAliasing)index);
        }

        /// <summary>고른 그림자 품질을 적용한다.</summary>
        /// <param name="index">EShadowQuality 번호</param>
        private void HandleShadowChanged(int index)
        {
            settings.SetShadow((EShadowQuality)index);
        }

        /// <summary>고른 효과 양을 적용한다.</summary>
        /// <param name="index">EEffectAmount 번호</param>
        private void HandleEffectsChanged(int index)
        {
            settings.SetEffects((EEffectAmount)index);
        }

        /// <summary>UI 크기 숫자를 바꾸고, 끄는 중이 아니면(방향키 등) 바로 적용한다.</summary>
        /// <param name="value">UI 크기 (%)</param>
        private void HandleUiScaleChanged(float value)
        {
            uiScaleValue.text = $"{Mathf.RoundToInt(value)}%";
            if (!uiScaleDrag.IsHeld)
            {
                settings.SetUiScale(value / 100f);
            }
        }

        /// <summary>슬라이더에서 손을 떼면 UI 크기를 적용한다 (캔버스를 모두 다시 배치하니 한 번만).</summary>
        private void HandleUiScaleReleased()
        {
            settings.SetUiScale(uiScale.value / 100f);
        }

        /// <summary>그래픽 설정을 모두 기본값으로 되돌린다.</summary>
        private void HandleResetClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            settings.ResetToDefault();
        }

        /// <summary>드롭다운 목록을 이름들로 채운다.</summary>
        /// <param name="dropdown">채울 드롭다운</param>
        /// <param name="names">항목 이름</param>
        private static void SetOptions(TMP_Dropdown dropdown, string[] names)
        {
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(names));
        }

        /// <summary>목록에서 해상도의 번호를 찾는다.</summary>
        /// <param name="list">해상도 목록</param>
        /// <param name="size">찾을 해상도</param>
        /// <returns>번호, 없으면 -1</returns>
        private static int IndexOf(IReadOnlyList<Vector2Int> list, Vector2Int size)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == size)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
