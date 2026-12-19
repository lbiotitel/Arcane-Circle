using System.Collections.Generic;
using ResourceSystem;
using UnityEngine;

namespace AudioSystem
{
    // 키(Addressables 주소)로 클립을 꺼내 BGM은 반복 재생하고 효과음은 여러 소스에서 랜덤 피치로 겹쳐 재생한다 (같은 클립은 간격·동시 수 제한)
    public class AudioManager
    {
        private const string ROOT_NAME = "Audio";

        private const int SFX_VOICE_COUNT = 8;        // 동시에 낼 수 있는 효과음 수
        private const float SFX_PITCH_MIN = 0.92f;    // 효과음 랜덤 피치 범위
        private const float SFX_PITCH_MAX = 1.08f;
        private const int SFX_SAME_CLIP_LIMIT = 2;            // 같은 효과음을 동시에 낼 수 있는 수
        private const float SFX_SAME_CLIP_INTERVAL = 0.05f;   // 같은 효과음을 다시 낼 수 있는 최소 간격 (초)

        private readonly ResourceTable resource;
        private AudioSource bgmSource;
        private AudioSource uiSource;   // 버튼 등 인터페이스 소리

        private AudioSource[] sfxSources;
        private int nextSfx;   // 다음에 살펴볼 효과음 소스 순번
        private readonly Dictionary<AudioClip, float> lastSfxStart = new Dictionary<AudioClip, float>();   // 클립별 마지막 재생 시작 시각

        /// <summary>클립을 꺼낼 리소스 테이블을 받아 만든다.</summary>
        /// <param name="resource">오디오 클립이 등록된 리소스 테이블</param>
        public AudioManager(ResourceTable resource)
        {
            this.resource = resource;
        }

        /// <summary>부모 아래에 오디오 오브젝트를 만들고 BGM 소스 하나와 효과음 소스 여러 개를 붙인다.</summary>
        /// <param name="parent">오디오 오브젝트를 둘 부모</param>
        public void Init(Transform parent)
        {
            GameObject root = new GameObject(ROOT_NAME);
            root.transform.SetParent(parent, false);
            bgmSource = root.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            uiSource = root.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            sfxSources = new AudioSource[SFX_VOICE_COUNT];
            for (int i = 0; i < SFX_VOICE_COUNT; i++)
            {
                sfxSources[i] = root.AddComponent<AudioSource>();
                sfxSources[i].playOnAwake = false;
            }
        }

        /// <summary>BGM을 반복 재생한다. 같은 클립이 재생 중이면 처음부터 다시 틀지 않는다.</summary>
        /// <param name="key">BGM 클립 주소</param>
        public void PlayBgm(string key)
        {
            if (!TryGetClip(key, out AudioClip clip))
            {
                return;
            }
            if (bgmSource.clip == clip && bgmSource.isPlaying)
            {
                return;
            }
            bgmSource.clip = clip;
            bgmSource.Play();
        }

        /// <summary>BGM을 멈춘다.</summary>
        public void StopBgm()
        {
            bgmSource.Stop();
        }

        /// <summary>배경음 볼륨을 바꾼다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetBgmVolume(float volume)
        {
            bgmSource.volume = volume;
        }

        /// <summary>모든 효과음 소스의 볼륨을 바꾼다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetSfxVolume(float volume)
        {
            foreach (AudioSource source in sfxSources) source.volume = volume;
        }

        /// <summary>인터페이스 소리 볼륨을 바꾼다.</summary>
        /// <param name="volume">볼륨 (0~1)</param>
        public void SetUiVolume(float volume)
        {
            uiSource.volume = volume;
        }

        /// <summary>인터페이스 소리를 한 번 재생한다 (겹쳐 낼 수 있다).</summary>
        /// <param name="key">소리 클립 주소</param>
        public void PlayUi(string key)
        {
            if (!TryGetClip(key, out AudioClip clip)) return;
            uiSource.PlayOneShot(clip);
        }

        /// <summary>효과음을 쉬는 소스에서 랜덤 피치로 한 번 재생한다. 같은 클립은 최소 간격 안이거나 동시 재생 한도면 건너뛴다.</summary>
        /// <param name="key">효과음 클립 주소</param>
        public void PlaySfx(string key)
        {
            if (!TryGetClip(key, out AudioClip clip)) return;
            float now = Time.unscaledTime;
            if (lastSfxStart.TryGetValue(clip, out float last) && now - last < SFX_SAME_CLIP_INTERVAL) return;
            if (CountPlaying(clip) >= SFX_SAME_CLIP_LIMIT) return;
            AudioSource source = GetFreeSfxSource();
            source.pitch = Random.Range(SFX_PITCH_MIN, SFX_PITCH_MAX);
            source.clip = clip;
            source.Play();
            lastSfxStart[clip] = now;
        }

        /// <summary>같은 클립을 재생 중인 효과음 소스 수를 센다.</summary>
        /// <param name="clip">셀 클립</param>
        /// <returns>재생 중인 소스 수</returns>
        private int CountPlaying(AudioClip clip)
        {
            int count = 0;
            foreach (AudioSource source in sfxSources)
                if (source.isPlaying && source.clip == clip) count++;
            return count;
        }

        /// <summary>nextSfx부터 돌며 쉬는 효과음 소스를 찾는다. 모두 바쁘면 가장 먼저 시작한 소스를 쓴다.</summary>
        /// <returns>재생에 쓸 소스</returns>
        private AudioSource GetFreeSfxSource()
        {
            for (int i = 0; i < SFX_VOICE_COUNT; i++)
            {
                int index = (nextSfx + i) % SFX_VOICE_COUNT;
                if (sfxSources[index].isPlaying) continue;
                nextSfx = (index + 1) % SFX_VOICE_COUNT;
                return sfxSources[index];
            }
            AudioSource oldest = sfxSources[nextSfx];
            nextSfx = (nextSfx + 1) % SFX_VOICE_COUNT;
            return oldest;
        }

        /// <summary>리소스 테이블에서 클립을 꺼낸다. 없으면 경고를 남긴다.</summary>
        /// <param name="key">클립 주소</param>
        /// <param name="clip">꺼낸 클립, 없으면 null</param>
        /// <returns>꺼냈는지</returns>
        private bool TryGetClip(string key, out AudioClip clip)
        {
            if (resource.TryGet(key, out clip))
            {
                return true;
            }
            Logger.LogWarning($"[AudioManager] '{key}' is not loaded as AudioClip.");
            return false;
        }
    }
}
