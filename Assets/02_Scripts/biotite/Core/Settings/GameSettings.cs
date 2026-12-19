using System;
using System.IO;
using AudioSystem;
using UnityEngine;

namespace SettingsSystem
{
    // 그래픽·소리 설정을 settings.json에 저장하고 읽는다 (값과 적용은 GraphicsSettings·SoundSettings가 맡는다)
    public class GameSettings
    {
        private const string FILE_NAME = "settings.json";

        // 파일에 저장하는 값 묶음
        [Serializable]
        private class SettingsData
        {
            public GraphicsSettings.GraphicsData graphics = new GraphicsSettings.GraphicsData();
            public SoundSettings.SoundData sound = new SoundSettings.SoundData();
        }

        private string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

        public GraphicsSettings Graphics { get; }
        public SoundSettings Sound { get; }

        /// <summary>볼륨을 적용할 오디오 매니저를 받아 그래픽·소리 설정을 만들고, 게임이 꺼질 때 저장하도록 구독한다.</summary>
        /// <param name="audio">배경음·효과음·인터페이스 볼륨을 받을 오디오 매니저</param>
        public GameSettings(AudioManager audio)
        {
            Graphics = new GraphicsSettings();
            Sound = new SoundSettings(audio);
            Application.quitting += Save;   // 옵션 창을 연 채로 꺼도 바꾼 값이 남게
        }

        /// <summary>저장 파일(없거나 깨졌으면 기본값)을 읽어 적용한다.</summary>
        public void Load()
        {
            SettingsData data = ReadFile();
            Graphics.Load(data.graphics ?? new GraphicsSettings.GraphicsData());
            Sound.Load(data.sound ?? new SoundSettings.SoundData());
        }

        /// <summary>지금 설정을 settings.json에 쓴다.</summary>
        public void Save()
        {
            SettingsData data = new SettingsData
            {
                graphics = Graphics.ToData(),
                sound = Sound.ToData()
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
    }
}
