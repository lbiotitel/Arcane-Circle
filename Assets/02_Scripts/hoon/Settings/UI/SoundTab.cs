using UnityEngine;
using UnityEngine.UI;

namespace SettingsSystem.UI
{
    // 소리 탭: 갈래별 볼륨 줄과 백그라운드 소리를 그리고 고른 값을 바로 소리 설정에 넣는다
    public class SoundTab : MonoBehaviour
    {
        [SerializeField] private VolumeRow[] rows;               // 전체·배경음·효과음·인터페이스
        [SerializeField] private SegmentedControl background;    // 끔·켬
        [SerializeField] private Button resetButton;

        private SoundSettings Settings => Managers.Settings.Sound;

        /// <summary>위젯 이벤트를 연결한다.</summary>
        private void Awake()
        {
            foreach (VolumeRow row in rows)
            {
                row.OnVolumeChanged += HandleVolumeChanged;
                row.OnToggled += HandleToggled;
            }
            background.OnSelected += HandleBackgroundChanged;
            resetButton.onClick.AddListener(HandleResetClicked);
        }

        /// <summary>위젯 이벤트 연결을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (VolumeRow row in rows)
            {
                row.OnVolumeChanged -= HandleVolumeChanged;
                row.OnToggled -= HandleToggled;
            }
            background.OnSelected -= HandleBackgroundChanged;
            resetButton.onClick.RemoveListener(HandleResetClicked);
        }

        /// <summary>탭이 보일 때 지금 값을 그린다.</summary>
        private void OnEnable()
        {
            Refresh();
        }

        /// <summary>지금 설정으로 모든 줄을 알림 없이 그린다.</summary>
        public void Refresh()
        {
            foreach (VolumeRow row in rows)
            {
                row.Set(Settings.GetVolume(row.Channel), Settings.IsOn(row.Channel));
            }
            background.Select(Settings.PlayInBackground ? 1 : 0);
        }

        /// <summary>갈래의 볼륨을 적용한다.</summary>
        /// <param name="channel">소리 갈래</param>
        /// <param name="volume">볼륨 (0~1)</param>
        private void HandleVolumeChanged(ESoundChannel channel, float volume)
        {
            Settings.SetVolume(channel, volume);
        }

        /// <summary>갈래를 켜거나 끈다.</summary>
        /// <param name="channel">소리 갈래</param>
        /// <param name="on">켤지</param>
        private void HandleToggled(ESoundChannel channel, bool on)
        {
            Settings.SetOn(channel, on);
        }

        /// <summary>백그라운드 소리를 켜거나 끈다.</summary>
        /// <param name="index">0 끔, 1 켬</param>
        private void HandleBackgroundChanged(int index)
        {
            Settings.SetPlayInBackground(index == 1);
        }

        /// <summary>소리 설정을 기본값으로 되돌리고 다시 그린다.</summary>
        private void HandleResetClicked()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Settings.ResetToDefault();
            Refresh();
        }
    }
}
