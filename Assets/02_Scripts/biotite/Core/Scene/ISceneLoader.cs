using Cysharp.Threading.Tasks;

namespace SceneSystem
{
    // 씬 로드·언로드·활성화를 맡는 로더, SceneController가 의존한다
    public interface ISceneLoader
    {
        /// <summary>씬을 additive로 로드한다.</summary>
        /// <param name="scene">로드할 씬</param>
        public UniTask LoadAdditiveAsync(EScene scene);

        /// <summary>씬을 언로드한다.</summary>
        /// <param name="scene">언로드할 씬</param>
        public UniTask UnloadAsync(EScene scene);

        /// <summary>씬을 활성 씬으로 지정한다.</summary>
        /// <param name="scene">활성화할 씬</param>
        public void SetActive(EScene scene);

        /// <summary>아무도 쓰지 않는 에셋을 메모리에서 비운다.</summary>
        public UniTask UnloadUnusedAsync();
    }
}
