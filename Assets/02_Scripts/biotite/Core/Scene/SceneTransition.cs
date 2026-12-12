using System.Collections.Generic;

namespace SceneSystem
{
    // 씬 전환 한 번에 할 일, 빌더가 RunAsync 때 만들어 컨트롤러에 넘긴다
    internal class SceneTransition
    {
        public bool UseOverlay { get; }
        public bool KeepActiveScene { get; }
        public IReadOnlyList<string> ResourcesToLoad { get; }
        public IReadOnlyList<string> ResourcesToRelease { get; }
        public IReadOnlyList<EScene> ScenesToLoad { get; }
        public IReadOnlyList<EScene> ScenesToUnload { get; }

        /// <summary>빌더가 모은 단계로 트랜지션을 만든다.</summary>
        /// <param name="useOverlay">전환 동안 오버레이를 표시할지</param>
        /// <param name="resourcesToLoad">로드할 리소스 라벨</param>
        /// <param name="resourcesToRelease">해제할 리소스 라벨</param>
        /// <param name="scenesToLoad">additive로 로드할 씬</param>
        /// <param name="scenesToUnload">언로드할 씬</param>
        /// <param name="keepActiveScene">씬을 로드해도 활성 씬을 그대로 둘지</param>
        internal SceneTransition(bool useOverlay, IReadOnlyList<string> resourcesToLoad, IReadOnlyList<string> resourcesToRelease,
            IReadOnlyList<EScene> scenesToLoad, IReadOnlyList<EScene> scenesToUnload, bool keepActiveScene)
        {
            UseOverlay = useOverlay;
            KeepActiveScene = keepActiveScene;
            ResourcesToLoad = resourcesToLoad;
            ResourcesToRelease = resourcesToRelease;
            ScenesToLoad = scenesToLoad;
            ScenesToUnload = scenesToUnload;
        }
    }
}
