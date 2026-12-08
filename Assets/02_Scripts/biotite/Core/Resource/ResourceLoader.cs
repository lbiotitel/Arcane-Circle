using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

namespace ResourceSystem
{
    // Addressables 라벨마다 핸들 하나를 관리한다, 라벨은 한 번만 로드하고 Release 한 번에 해제
    public class ResourceLoader : IResourceLoader
    {
        private readonly Dictionary<string, LabelEntry> labels = new Dictionary<string, LabelEntry>();

        /// <summary>라벨에 속한 에셋을 핸들 하나로 전부 로드한다. 이미 있거나 로드 중이면 그 결과를 공유한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <returns>(주소, 에셋) 목록, Sprite 텍스처는 Texture2D와 Sprite가 같은 주소로 함께 나온다</returns>
        public async UniTask<IReadOnlyList<(string address, Object asset)>> LoadAsync(string label)
        {
            if (labels.TryGetValue(label, out LabelEntry entry))
            {
                await entry.loaded.Task;
                if (entry.assets == null)
                {
                    throw new InvalidOperationException($"[ResourceLoader] Failed to load label '{label}'.");
                }
                return entry.assets;
            }

            entry = new LabelEntry();
            labels.Add(label, entry);
            try
            {
                entry.assets = await LoadLabel(label, entry);
                return entry.assets;
            }
            catch
            {
                RemoveFailed(label, entry);
                throw;
            }
            finally
            {
                entry.loaded.TrySetResult();
            }
        }

        /// <summary>라벨의 핸들을 해제한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        public void Release(string label)
        {
            if (!labels.Remove(label, out LabelEntry entry))
            {
                Logger.LogWarning($"[ResourceLoader] Label '{label}' is not loaded.");
                return;
            }
            ReleaseHandle(entry);
        }

        /// <summary>로드된 모든 라벨의 핸들을 해제한다.</summary>
        public void ReleaseAll()
        {
            foreach (LabelEntry entry in labels.Values)
            {
                ReleaseHandle(entry);
            }
            labels.Clear();
        }

        /// <summary>라벨이 로드를 마친 상태인지 검사한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <returns>로드 완료됐는지</returns>
        public bool IsLoaded(string label)
        {
            return labels.TryGetValue(label, out LabelEntry entry) && entry.assets != null;
        }

        /// <summary>라벨의 위치를 조회한 뒤 에셋을 한 핸들로 로드해 주소와 짝지어 반환한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <param name="entry">핸들을 저장할 항목</param>
        /// <returns>(주소, 에셋) 목록, 라벨에 에셋이 없으면 경고를 남기고 빈 목록</returns>
        private static async UniTask<IReadOnlyList<(string address, Object asset)>> LoadLabel(string label, LabelEntry entry)
        {
            AsyncOperationHandle<IList<IResourceLocation>> locationHandle = Addressables.LoadResourceLocationsAsync(label);
            try
            {
                IList<IResourceLocation> locations = await locationHandle.ToUniTask();
                if (locations == null || locations.Count == 0)
                {
                    Logger.LogWarning($"[ResourceLoader] No assets for label '{label}'.");
                    return Array.Empty<(string address, Object asset)>();
                }

                entry.handle = Addressables.LoadAssetsAsync<Object>(locations, null);
                IList<Object> loaded = await entry.handle.ToUniTask();

                List<(string address, Object asset)> result = new List<(string address, Object asset)>(locations.Count);
                for (int i = 0; i < locations.Count; i++)
                {
                    result.Add((locations[i].PrimaryKey, loaded[i]));
                }
                return result;
            }
            finally
            {
                Addressables.Release(locationHandle);
            }
        }

        /// <summary>로드에 실패한 항목을 한 번만 제거하고 핸들을 해제한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <param name="entry">실패한 항목</param>
        private void RemoveFailed(string label, LabelEntry entry)
        {
            if (labels.TryGetValue(label, out LabelEntry current) && current == entry)
            {
                labels.Remove(label);
            }
            ReleaseHandle(entry);
        }

        /// <summary>항목의 핸들이 유효하면 해제한다.</summary>
        /// <param name="entry">해제할 항목</param>
        private static void ReleaseHandle(LabelEntry entry)
        {
            if (entry.handle.IsValid())
            {
                Addressables.Release(entry.handle);
            }
        }

        // 라벨 하나의 핸들, 로드 결과, 완료 신호
        private class LabelEntry
        {
            public readonly UniTaskCompletionSource loaded = new UniTaskCompletionSource();
            public AsyncOperationHandle<IList<Object>> handle;
            public IReadOnlyList<(string address, Object asset)> assets;
        }
    }
}
