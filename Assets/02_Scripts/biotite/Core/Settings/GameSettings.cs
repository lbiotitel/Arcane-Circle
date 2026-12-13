using System;
using System.Collections.Generic;
using System.IO;
using AudioSystem;
using UnityEngine;

namespace SettingsSystem
{
    // 볼륨과 화면 설정을 settings.json에 저장하고 오디오·화면에 적용한다
    public class GameSettings
    {
        private const string FILE_NAME = "settings.json";

        // 파일에 저장하는 값 묶음, 화면 크기가 0이면 저장한 적 없음
        [Serializable]
        private class SettingsData
        {
            public float masterVolume = 1f;
            public float bgmVolume = 1f;
            public float sfxVolume = 1f;
            public int width;
            public int height;
            public FullScreenMode screenMode = FullScreenMode.FullScreenWindow;
        }

        private readonly AudioManager audio;
        private string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);
        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();

        public float MasterVolume { get; private set; }
        public float BgmVolume { get; private set; }
        public float SfxVolume { get; private set; }

        public Vector2Int Resolution { get; private set; }
        public FullScreenMode ScreenMode { get; private set; }
        public IReadOnlyList<Vector2Int> Resolutions => resolutions;   // 모니터가 지원하는 해상도 (주사율 중복 제외, 작은 것부터)

        /// <summary>볼륨을 적용할 오디오 매니저를 받아 만든다.</summary>
        /// <param name="audio">BGM·효과음 볼륨을 받을 오디오 매니저</param>
        public GameSettings(AudioManager audio)
        {
            this.audio = audio;
        }

        /// <summary>지원 해상도를 모으고 저장 파일(없거나 깨졌으면 기본값·지금 화면)을 읽어 적용한다.</summary>
        public void Load()
        {
            resolutions.Clear();
            foreach (UnityEngine.Resolution resolution in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(resolution.width, resolution.height);
                if (!resolutions.Contains(size)) resolutions.Add(size);
            }
            SettingsData data = ReadFile();
            SetMasterVolume(data.masterVolume);
            SetBgmVolume(data.bgmVolume);
            SetSfxVolume(data.sfxVolume);
            bool saved = data.width > 0 && data.height > 0;
            Resolution = saved ? new Vector2Int(data.width, data.height) : new Vector2Int(Screen.width, Screen.height);
            ScreenMode = saved ? data.screenMode : Screen.fullScreenMode;
            if (saved) ApplyScreen();   // 저장한 적이 있을 때만 화면을 바꾼다
        }

        /// <summary>지금 설정을 settings.json에 쓴다.</summary>
        public void Save()
        {
            SettingsData data = new SettingsData
            {
                masterVolume = MasterVolume,
                bgmVolume = BgmVolume,
                sfxVolume = SfxVolume,
                width = Resolution.x,
                height = Resolution.y,
                screenMode = ScreenMode
            };
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSettings] 설정 저장 실패: {e.Message}");
            }
        }

        /// <summary>전체 볼륨을 바꿔 바로 적용한다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
        }

        /// <summary>배경음 볼륨을 바꿔 바로 적용한다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetBgmVolume(float volume)
        {
            BgmVolume = Mathf.Clamp01(volume);
            audio.SetBgmVolume(BgmVolume);
        }

        /// <summary>효과음 볼륨을 바꿔 바로 적용한다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            audio.SetSfxVolume(SfxVolume);
        }

        /// <summary>해상도를 바꿔 바로 적용한다.</summary>
        /// <param name="resolution">가로×세로 (픽셀)</param>
        public void SetResolution(Vector2Int resolution)
        {
            Resolution = resolution;
            ApplyScreen();
        }

        /// <summary>화면 모드를 바꿔 바로 적용한다.</summary>
        /// <param name="mode">전체 화면·테두리 없는 창·창 모드</param>
        public void SetScreenMode(FullScreenMode mode)
        {
            ScreenMode = mode;
            ApplyScreen();
        }

        /// <summary>저장 파일을 읽는다. 없거나 읽지 못하면 기본값을 돌려준다.</summary>
        /// <returns>읽은 설정</returns>
        private SettingsData ReadFile()
        {
            if (!File.Exists(FilePath)) return new SettingsData();
            try
            {
                return JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath)) ?? new SettingsData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSettings] 설정 파일을 읽지 못해 기본값을 씀: {e.Message}");
                return new SettingsData();
            }
        }

        /// <summary>지금 해상도와 화면 모드를 화면에 적용한다.</summary>
        private void ApplyScreen()
        {
            Screen.SetResolution(Resolution.x, Resolution.y, ScreenMode);
        }
    }
}
