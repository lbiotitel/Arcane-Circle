using System;
using Cysharp.Threading.Tasks;
using ResourceSystem;

namespace SceneSystem
{
    // NewTransition()으로 만든 씬 전환을 정해진 순서로 실행한다, 한 번에 하나의 트랜지션만 진행
    public class SceneController
    {
        private readonly ResourceTable resources;
        private readonly ISceneLoader sceneLoader;
        private ITransitionOverlay overlay;

        public bool IsTransitioning { get; private set; }

        /// <summary>리소스 테이블과 씬 로더를 받아 생성한다.</summary>
        /// <param name="resources">라벨 로드·해제에 쓸 리소스 테이블</param>
        /// <param name="sceneLoader">씬 로드·언로드에 쓸 로더</param>
        public SceneController(ResourceTable resources, ISceneLoader sceneLoader)
        {
            this.resources = resources;
            this.sceneLoader = sceneLoader;
        }

        /// <summary>WithOverlay 트랜지션에서 쓸 오버레이를 등록한다.</summary>
        /// <param name="overlay">로딩 오버레이, null이면 등록 해제</param>
        public void SetOverlay(ITransitionOverlay overlay)
        {
            this.overlay = overlay;
        }

        /// <summary>새 트랜지션 빌더를 만든다. 단계를 이어 붙인 뒤 RunAsync로 실행한다.</summary>
        /// <returns>이 컨트롤러에서 실행되는 빈 빌더</returns>
        public SceneTransitionBuilder NewTransition()
        {
            return new SceneTransitionBuilder(this);
        }

        /// <summary>오버레이 표시 → 씬 언로드 → 리소스 해제 → 안 쓰는 에셋 비우기(내린 씬이 있으면) → 리소스 로드 → 씬 로드 → 활성 씬(유지를 고르지 않았으면) → 오버레이 숨김 순으로 실행한다.</summary>
        /// <param name="transition">실행할 트랜지션</param>
        internal async UniTask TransitionAsync(SceneTransition transition)
        {
            if (transition == null)
            {
                throw new ArgumentNullException(nameof(transition));
            }
            if (IsTransitioning)
            {
                throw new InvalidOperationException("[SceneController] Another transition is running.");
            }
            if (transition.UseOverlay && overlay == null)
            {
                throw new InvalidOperationException("[SceneController] Overlay requested but none is set.");
            }

            IsTransitioning = true;
            bool overlayShown = false;
            try
            {
                if (transition.UseOverlay)
                {
                    await overlay.ShowAsync();
                    overlayShown = true;
                }
                foreach (EScene scene in transition.ScenesToUnload)
                {
                    await sceneLoader.UnloadAsync(scene);
                }
                foreach (string label in transition.ResourcesToRelease)
                {
                    resources.Unload(label);
                }
                if (transition.ScenesToUnload.Count > 0) await sceneLoader.UnloadUnusedAsync();
                foreach (string label in transition.ResourcesToLoad)
                {
                    await resources.LoadAsync(label);
                }
                foreach (EScene scene in transition.ScenesToLoad)
                {
                    await sceneLoader.LoadAdditiveAsync(scene);
                }
                if (transition.ScenesToLoad.Count > 0 && !transition.KeepActiveScene)
                {
                    sceneLoader.SetActive(transition.ScenesToLoad[transition.ScenesToLoad.Count - 1]);
                }
            }
            finally
            {
                if (overlayShown)
                {
                    await overlay.HideAsync();
                }
                IsTransitioning = false;
            }
        }
    }
}
