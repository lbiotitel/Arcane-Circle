using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

namespace SceneSystem
{
    // SceneController.NewTransition()으로 받아 단계를 쌓고 RunAsync로 실행하는 빌더, 같은 단계를 여러 번 부르면 누적된다
    public class SceneTransitionBuilder
    {
        private readonly SceneController owner;
        private readonly List<string> resourcesToLoad = new List<string>();
        private readonly List<string> resourcesToRelease = new List<string>();
        private readonly List<EScene> scenesToLoad = new List<EScene>();
        private readonly List<EScene> scenesToUnload = new List<EScene>();
        private bool useOverlay;
        private bool keepActiveScene;

        /// <summary>트랜지션을 실행할 컨트롤러를 받아 생성한다.</summary>
        /// <param name="owner">RunAsync 때 트랜지션을 실행할 컨트롤러</param>
        internal SceneTransitionBuilder(SceneController owner)
        {
            this.owner = owner;
        }

        /// <summary>전환 동안 오버레이를 표시한다.</summary>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder WithOverlay()
        {
            useOverlay = true;
            return this;
        }

        /// <summary>씬을 로드해도 활성 씬을 바꾸지 않는다 (위에 올리는 씬용).</summary>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder KeepActiveScene()
        {
            keepActiveScene = true;
            return this;
        }

        /// <summary>전환 중에 로드할 리소스 라벨을 추가한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder LoadResources(string label)
        {
            resourcesToLoad.Add(ValidateLabel(label));
            return this;
        }

        /// <summary>전환 중에 해제할 리소스 라벨을 추가한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder ReleaseResources(string label)
        {
            resourcesToRelease.Add(ValidateLabel(label));
            return this;
        }

        /// <summary>additive로 로드할 씬을 추가한다. 마지막으로 추가한 씬이 활성 씬이 된다.</summary>
        /// <param name="scene">로드할 씬</param>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder LoadScene(EScene scene)
        {
            scenesToLoad.Add(ValidateScene(scene));
            return this;
        }

        /// <summary>언로드할 씬을 추가한다.</summary>
        /// <param name="scene">언로드할 씬</param>
        /// <returns>이 빌더</returns>
        public SceneTransitionBuilder UnloadScene(EScene scene)
        {
            scenesToUnload.Add(ValidateScene(scene));
            return this;
        }

        /// <summary>지금까지 쌓은 단계로 트랜지션을 실행한다.</summary>
        /// <returns>트랜지션이 끝날 때 완료되는 작업</returns>
        public UniTask RunAsync()
        {
            return owner.TransitionAsync(Build());
        }

        /// <summary>지금까지 쌓은 단계를 복사해 트랜지션을 만든다.</summary>
        /// <returns>바뀌지 않는 트랜지션</returns>
        private SceneTransition Build()
        {
            return new SceneTransition(useOverlay, resourcesToLoad.ToArray(), resourcesToRelease.ToArray(),
                scenesToLoad.ToArray(), scenesToUnload.ToArray(), keepActiveScene);
        }

        /// <summary>라벨이 비어 있지 않은지 검사한다.</summary>
        /// <param name="label">검사할 라벨</param>
        /// <returns>검사한 라벨</returns>
        private static string ValidateLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("[SceneTransitionBuilder] Label is empty.", nameof(label));
            }
            return label;
        }

        /// <summary>씬이 None이 아닌지 검사한다.</summary>
        /// <param name="scene">검사할 씬</param>
        /// <returns>검사한 씬</returns>
        private static EScene ValidateScene(EScene scene)
        {
            if (scene == EScene.None)
            {
                throw new ArgumentException("[SceneTransitionBuilder] Scene is None.", nameof(scene));
            }
            return scene;
        }
    }
}
