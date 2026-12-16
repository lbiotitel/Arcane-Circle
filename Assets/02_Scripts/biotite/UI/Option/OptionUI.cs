using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 옵션 창, 해상도·화면 모드·볼륨을 고르면 바로 적용하고 닫을 때 저장한다
    public class OptionUI : UIBase
    {
        private static readonly FullScreenMode[] screenModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        private static readonly string[] screenModeNames = { "전체 화면", "테두리 없는 창", "창 모드" };

        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private TMP_Dropdown screenModeDropdown;

        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private TMP_Text bgmValue;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text sfxValue;

        [SerializeField] private Button closeButton;

        /// <summary>입력 이벤트를 연결한다.</summary>
        private void Awake()
        {
            resolutionDropdown.onValueChanged.AddListener(HandleResolutionChanged);
            screenModeDropdown.onValueChanged.AddListener(HandleScreenModeChanged);
            masterSlider.onValueChanged.AddListener(HandleMasterChanged);
            bgmSlider.onValueChanged.AddListener(HandleBgmChanged);
            sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
            closeButton.onClick.AddListener(CloseSelf);
        }

        /// <summary>입력 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            resolutionDropdown.onValueChanged.RemoveListener(HandleResolutionChanged);
            screenModeDropdown.onValueChanged.RemoveListener(HandleScreenModeChanged);
            masterSlider.onValueChanged.RemoveListener(HandleMasterChanged);
            bgmSlider.onValueChanged.RemoveListener(HandleBgmChanged);
            sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
            closeButton.onClick.RemoveListener(CloseSelf);
        }

        /// <summary>지금 설정으로 목록과 슬라이더를 채운다.</summary>
        protected override void OnOpen()
        {
            SettingsSystem.GameSettings settings = Managers.Settings;
            List<string> names = new List<string>();
            foreach (Vector2Int size in settings.Resolutions) names.Add($"{size.x} × {size.y}");
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(names);
            resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, IndexOf(settings.Resolutions, settings.Resolution)));
            screenModeDropdown.ClearOptions();
            screenModeDropdown.AddOptions(new List<string>(screenModeNames));
            screenModeDropdown.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(screenModes, settings.ScreenMode)));
            SetVolume(masterSlider, masterValue, settings.MasterVolume);
            SetVolume(bgmSlider, bgmValue, settings.BgmVolume);
            SetVolume(sfxSlider, sfxValue, settings.SfxVolume);
        }

        /// <summary>닫을 때 설정을 저장한다.</summary>
        protected override void OnClose()
        {
            Managers.Settings.Save();
        }

        /// <summary>고른 해상도를 적용한다.</summary>
        /// <param name="index">해상도 목록 번호</param>
        private void HandleResolutionChanged(int index)
        {
            Managers.Settings.SetResolution(Managers.Settings.Resolutions[index]);
        }

        /// <summary>고른 화면 모드를 적용한다.</summary>
        /// <param name="index">화면 모드 목록 번호</param>
        private void HandleScreenModeChanged(int index)
        {
            Managers.Settings.SetScreenMode(screenModes[index]);
        }

        /// <summary>전체 볼륨을 적용하고 숫자를 갱신한다.</summary>
        /// <param name="value">볼륨 (0~1)</param>
        private void HandleMasterChanged(float value)
        {
            Managers.Settings.SetMasterVolume(value);
            masterValue.text = ToPercent(value);
        }

        /// <summary>배경음 볼륨을 적용하고 숫자를 갱신한다.</summary>
        /// <param name="value">볼륨 (0~1)</param>
        private void HandleBgmChanged(float value)
        {
            Managers.Settings.SetBgmVolume(value);
            bgmValue.text = ToPercent(value);
        }

        /// <summary>효과음 볼륨을 적용하고 숫자를 갱신한다.</summary>
        /// <param name="value">볼륨 (0~1)</param>
        private void HandleSfxChanged(float value)
        {
            Managers.Settings.SetSfxVolume(value);
            sfxValue.text = ToPercent(value);
        }

        /// <summary>알림 없이 슬라이더와 숫자를 맞춘다.</summary>
        /// <param name="slider">볼륨 슬라이더</param>
        /// <param name="label">숫자 표시</param>
        /// <param name="value">볼륨 (0~1)</param>
        private static void SetVolume(Slider slider, TMP_Text label, float value)
        {
            slider.SetValueWithoutNotify(value);
            label.text = ToPercent(value);
        }

        /// <summary>0~1 볼륨을 0~100 정수 문자열로 바꾼다.</summary>
        /// <param name="value">볼륨 (0~1)</param>
        /// <returns>표시 문자열</returns>
        private static string ToPercent(float value)
        {
            return Mathf.RoundToInt(value * 100f).ToString();
        }

        /// <summary>목록에서 해상도의 번호를 찾는다.</summary>
        /// <param name="list">해상도 목록</param>
        /// <param name="size">찾을 해상도</param>
        /// <returns>번호, 없으면 -1</returns>
        private static int IndexOf(IReadOnlyList<Vector2Int> list, Vector2Int size)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == size) return i;
            return -1;
        }
    }
}
