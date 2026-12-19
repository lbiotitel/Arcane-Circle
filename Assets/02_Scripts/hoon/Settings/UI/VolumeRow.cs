using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 소리 갈래 한 줄: 켜기 체크박스, 볼륨 슬라이더(0~1), 0~100 숫자
    public class VolumeRow : MonoBehaviour
    {
        [SerializeField] private ESoundChannel channel;
        [SerializeField] private Toggle toggle;
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text value;

        public ESoundChannel Channel => channel;

        public event Action<ESoundChannel, float> OnVolumeChanged;
        public event Action<ESoundChannel, bool> OnToggled;

        /// <summary>체크박스·슬라이더 이벤트를 연결한다.</summary>
        private void Awake()
        {
            slider.onValueChanged.AddListener(HandleSliderChanged);
            toggle.onValueChanged.AddListener(HandleToggleChanged);
        }

        /// <summary>체크박스·슬라이더 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            slider.onValueChanged.RemoveListener(HandleSliderChanged);
            toggle.onValueChanged.RemoveListener(HandleToggleChanged);
        }

        /// <summary>알림 없이 볼륨과 켜기 상태를 그린다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        /// <param name="on">켜져 있는지</param>
        public void Set(float volume, bool on)
        {
            slider.SetValueWithoutNotify(volume);
            toggle.SetIsOnWithoutNotify(on);
            value.text = ToPercent(volume);
        }

        /// <summary>숫자를 고치고 볼륨이 바뀌었다고 알린다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        private void HandleSliderChanged(float volume)
        {
            value.text = ToPercent(volume);
            OnVolumeChanged?.Invoke(channel, volume);
        }

        /// <summary>켜기 상태가 바뀌었다고 알린다.</summary>
        /// <param name="on">켜졌는지</param>
        private void HandleToggleChanged(bool on)
        {
            OnToggled?.Invoke(channel, on);
        }

        /// <summary>0~1 볼륨을 0~100 정수 문자열로 바꾼다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        /// <returns>표시 문자열</returns>
        private static string ToPercent(float volume)
        {
            return Mathf.RoundToInt(volume * 100f).ToString();
        }
    }
}
