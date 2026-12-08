using ResourceSystem;
using UnityEngine;

namespace AudioSystem
{
    // 키(Addressables 주소)로 클립을 꺼내 BGM은 반복 재생하고 효과음은 겹쳐 재생한다
    public class AudioManager
    {
        private const string ROOT_NAME = "Audio";

        private readonly ResourceTable resource;
        private AudioSource bgmSource;
        private AudioSource sfxSource;

        /// <summary>클립을 꺼낼 리소스 테이블을 받아 만든다.</summary>
        /// <param name="resource">오디오 클립이 등록된 리소스 테이블</param>
        public AudioManager(ResourceTable resource)
        {
            this.resource = resource;
        }

        /// <summary>부모 아래에 오디오 오브젝트를 만들고 BGM·효과음 AudioSource를 붙인다.</summary>
        /// <param name="parent">오디오 오브젝트를 둘 부모</param>
        public void Init(Transform parent)
        {
            GameObject root = new GameObject(ROOT_NAME);
            root.transform.SetParent(parent, false);
            bgmSource = root.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            sfxSource = root.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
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

        /// <summary>효과음을 한 번 재생한다. 여러 효과음이 겹쳐 재생될 수 있다.</summary>
        /// <param name="key">효과음 클립 주소</param>
        public void PlaySfx(string key)
        {
            if (TryGetClip(key, out AudioClip clip))
            {
                sfxSource.PlayOneShot(clip);
            }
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
