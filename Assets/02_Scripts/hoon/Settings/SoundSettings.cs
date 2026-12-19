using System;
using AudioSystem;
using UnityEngine;

namespace SettingsSystem
{
    // 갈래별 볼륨·켜기와 백그라운드 소리 설정을 들고 오디오에 적용한다
    public class SoundSettings
    {
        private const int CHANNEL_COUNT = 4;   // ESoundChannel 수

        // 파일에 저장하는 값 묶음, 배열은 ESoundChannel 순서
        [Serializable]
        public class SoundData
        {
            public float[] volumes = { 1f, 1f, 1f, 1f };
            public bool[] ons = { true, true, true, true };
            public bool playInBackground;
        }

        private readonly AudioManager audio;
        private readonly float[] volumes = new float[CHANNEL_COUNT];
        private readonly bool[] ons = new bool[CHANNEL_COUNT];

        public bool PlayInBackground { get; private set; }

        /// <summary>볼륨을 적용할 오디오 매니저를 받고 창 포커스 변화를 구독한다.</summary>
        /// <param name="audio">배경음·효과음·인터페이스 볼륨을 받을 오디오 매니저</param>
        public SoundSettings(AudioManager audio)
        {
            this.audio = audio;
            Application.focusChanged += HandleFocusChanged;
        }

        /// <summary>저장한 값을 적용한다 (길이가 맞지 않는 배열은 기본값으로 둔다).</summary>
        /// <param name="data">저장한 값</param>
        public void Load(SoundData data)
        {
            SoundData defaults = new SoundData();
            float[] savedVolumes = data.volumes != null && data.volumes.Length == CHANNEL_COUNT ? data.volumes : defaults.volumes;
            bool[] savedOns = data.ons != null && data.ons.Length == CHANNEL_COUNT ? data.ons : defaults.ons;
            for (int i = 0; i < CHANNEL_COUNT; i++)
            {
                volumes[i] = Mathf.Clamp01(savedVolumes[i]);
                ons[i] = savedOns[i];
                Apply((ESoundChannel)i);
            }
            SetPlayInBackground(data.playInBackground);
        }

        /// <summary>지금 값을 저장용 묶음으로 만든다.</summary>
        /// <returns>저장할 값</returns>
        public SoundData ToData()
        {
            return new SoundData
            {
                volumes = (float[])volumes.Clone(),
                ons = (bool[])ons.Clone(),
                playInBackground = PlayInBackground
            };
        }

        /// <summary>갈래의 볼륨을 돌려준다 (꺼져 있어도 기억한 값).</summary>
        /// <param name="channel">소리 갈래</param>
        /// <returns>볼륨 (0~1)</returns>
        public float GetVolume(ESoundChannel channel)
        {
            return volumes[(int)channel];
        }

        /// <summary>갈래가 켜져 있는지 돌려준다.</summary>
        /// <param name="channel">소리 갈래</param>
        /// <returns>켜져 있는지</returns>
        public bool IsOn(ESoundChannel channel)
        {
            return ons[(int)channel];
        }

        /// <summary>갈래의 볼륨을 바꿔 바로 적용한다.</summary>
        /// <param name="channel">소리 갈래</param>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetVolume(ESoundChannel channel, float volume)
        {
            volumes[(int)channel] = Mathf.Clamp01(volume);
            Apply(channel);
        }

        /// <summary>갈래를 켜거나 꺼서 바로 적용한다 (끄면 볼륨 값은 기억한 채 소리만 0).</summary>
        /// <param name="channel">소리 갈래</param>
        /// <param name="on">켤지</param>
        public void SetOn(ESoundChannel channel, bool on)
        {
            ons[(int)channel] = on;
            Apply(channel);
        }

        /// <summary>창이 뒤로 가도 게임과 소리를 계속할지 정한다.</summary>
        /// <param name="on">계속할지</param>
        public void SetPlayInBackground(bool on)
        {
            PlayInBackground = on;
            Application.runInBackground = on;
        }

        /// <summary>모든 갈래를 켜고 볼륨 100, 백그라운드 소리 끔으로 되돌린다.</summary>
        public void ResetToDefault()
        {
            Load(new SoundData());
        }

        /// <summary>갈래의 실제 볼륨(꺼져 있으면 0)을 오디오에 적용한다.</summary>
        /// <param name="channel">소리 갈래</param>
        private void Apply(ESoundChannel channel)
        {
            float volume = ons[(int)channel] ? volumes[(int)channel] : 0f;
            switch (channel)
            {
                case ESoundChannel.Master:
                    AudioListener.volume = volume;
                    break;
                case ESoundChannel.Bgm:
                    audio.SetBgmVolume(volume);
                    break;
                case ESoundChannel.Sfx:
                    audio.SetSfxVolume(volume);
                    break;
                case ESoundChannel.Ui:
                    audio.SetUiVolume(volume);
                    break;
            }
        }

        /// <summary>백그라운드 소리를 끈 상태면 창이 뒤로 갈 때 모든 소리를 멈추고 돌아오면 다시 낸다.</summary>
        /// <param name="focused">창이 앞에 있는지</param>
        private void HandleFocusChanged(bool focused)
        {
            AudioListener.pause = !focused && !PlayInBackground;
        }
    }
}
