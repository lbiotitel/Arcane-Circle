using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SceneSystem
{
    // Unity SceneManager로 씬을 다루는 실제 로더, 씬 이름은 EScene 이름을 쓴다
    public class SceneLoader : ISceneLoader
    {
        /// <summary>씬을 additive로 로드한다.</summary>
        /// <param name="scene">로드할 씬</param>
        public async UniTask LoadAdditiveAsync(EScene scene)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(scene.ToString(), LoadSceneMode.Additive);
            if (operation == null)
            {
                throw new InvalidOperationException($"[SceneLoader] Failed to load scene '{scene}'. Check the Build Profile scene list.");
            }
            await operation.ToUniTask();
        }

        /// <summary>씬을 언로드한다.</summary>
        /// <param name="scene">언로드할 씬</param>
        public async UniTask UnloadAsync(EScene scene)
        {
            AsyncOperation operation = SceneManager.UnloadSceneAsync(scene.ToString());
            if (operation == null)
            {
                throw new InvalidOperationException($"[SceneLoader] Failed to unload scene '{scene}'. It may not be loaded.");
            }
            await operation.ToUniTask();
        }

        /// <summary>로드된 씬을 활성 씬으로 지정한다.</summary>
        /// <param name="scene">활성화할 씬</param>
        public void SetActive(EScene scene)
        {
            Scene target = SceneManager.GetSceneByName(scene.ToString());
            if (!target.IsValid() || !target.isLoaded)
            {
                throw new InvalidOperationException($"[SceneLoader] Scene '{scene}' is not loaded.");
            }
            SceneManager.SetActiveScene(target);
        }
    }
}
