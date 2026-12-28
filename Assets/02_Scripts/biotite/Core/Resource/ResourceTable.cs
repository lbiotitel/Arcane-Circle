using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Object = UnityEngine.Object;

namespace ResourceSystem
{
    // 라벨로 로드한 에셋을 타입별 딕셔너리에 보관하고 주소로 나눠준다
    public class ResourceTable
    {
        private readonly IResourceLoader loader;
        private readonly Dictionary<Type, Dictionary<string, Object>> assets = new Dictionary<Type, Dictionary<string, Object>>();
        // 같은 (타입, 주소)를 등록한 라벨 수, 0이 되면 테이블에서 뺀다
        private readonly Dictionary<(Type type, string address), int> ownerCounts = new Dictionary<(Type type, string address), int>();
        private readonly Dictionary<string, IReadOnlyList<(string address, Object asset)>> labels = new Dictionary<string, IReadOnlyList<(string address, Object asset)>>();
        // 로드 중인 라벨, 같은 라벨 요청은 완료 신호만 기다린다
        private readonly Dictionary<string, UniTaskCompletionSource> loading = new Dictionary<string, UniTaskCompletionSource>();

        #region 올리고 내리기

        /// <summary>에셋을 실제로 로드·해제할 로더를 받아 생성한다.</summary>
        /// <param name="loader">라벨 단위 에셋 로더</param>
        public ResourceTable(IResourceLoader loader)
        {
            this.loader = loader;
        }

        /// <summary>라벨의 에셋을 전부 로드해 타입별로 등록한다. 이미 있거나 로드 중이면 다시 로드하지 않는다.</summary>
        /// <param name="label">Addressables 라벨</param>
        public async UniTask LoadAsync(string label)
        {
            if (labels.ContainsKey(label))
            {
                return;
            }
            if (loading.TryGetValue(label, out UniTaskCompletionSource inFlight))
            {
                await inFlight.Task;
                if (!labels.ContainsKey(label))
                {
                    throw new InvalidOperationException($"[ResourceTable] Failed to load label '{label}'.");
                }
                return;
            }

            UniTaskCompletionSource signal = new UniTaskCompletionSource();
            loading.Add(label, signal);
            try
            {
                Register(label, await loader.LoadAsync(label));
            }
            finally
            {
                loading.Remove(label);
                signal.TrySetResult();
            }
        }

        /// <summary>라벨이 등록한 항목을 빼고 로더에 해제를 요청한다. 다른 라벨도 등록한 항목은 남긴다.</summary>
        /// <param name="label">Addressables 라벨</param>
        public void Unload(string label)
        {
            if (!labels.Remove(label, out IReadOnlyList<(string address, Object asset)> loaded))
            {
                return;
            }
            foreach ((string address, Object asset) in loaded)
            {
                if (asset != null)
                {
                    RemoveOwner(asset.GetType(), address);
                }
            }
            loader.Release(label);
        }

        /// <summary>로드된 모든 라벨을 해제하고 테이블을 비운다.</summary>
        public void Clear()
        {
            foreach (string label in labels.Keys)
            {
                loader.Release(label);
            }
            labels.Clear();
            assets.Clear();
            ownerCounts.Clear();
        }

        #endregion

        #region 꺼내기

        /// <summary>등록된 에셋을 꺼낸다. 없거나 타입이 다르면 KeyNotFoundException을 던진다.</summary>
        /// <param name="address">에셋 주소</param>
        /// <returns>등록된 에셋</returns>
        public T Get<T>(string address) where T : Object
        {
            if (TryGet(address, out T asset))
            {
                return asset;
            }
            throw new KeyNotFoundException($"[ResourceTable] '{address}' is not loaded as {typeof(T).Name}.");
        }

        /// <summary>등록된 에셋을 꺼내 본다. 타입은 정확히 일치해야 한다.</summary>
        /// <param name="address">에셋 주소</param>
        /// <param name="asset">꺼낸 에셋, 실패하면 null</param>
        /// <returns>지정 타입으로 등록돼 있는지</returns>
        public bool TryGet<T>(string address, out T asset) where T : Object
        {
            asset = null;
            if (assets.TryGetValue(typeof(T), out Dictionary<string, Object> byAddress)
                && byAddress.TryGetValue(address, out Object found))
            {
                asset = found as T;
            }
            return asset != null;
        }

        /// <summary>T이거나 T의 하위 타입으로 등록된 에셋을 모두 모은다.</summary>
        /// <returns>찾은 에셋 목록</returns>
        public List<T> GetAll<T>() where T : Object
        {
            List<T> result = new List<T>();
            foreach (KeyValuePair<Type, Dictionary<string, Object>> pair in assets)
            {
                if (!typeof(T).IsAssignableFrom(pair.Key))
                {
                    continue;
                }
                foreach (Object asset in pair.Value.Values)
                {
                    result.Add((T)asset);
                }
            }
            return result;
        }

        #endregion

        #region 주인 세기

        /// <summary>로드 결과를 타입별 딕셔너리에 넣고 라벨 소유 수를 올린다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <param name="loaded">(주소, 에셋) 목록</param>
        private void Register(string label, IReadOnlyList<(string address, Object asset)> loaded)
        {
            labels.Add(label, loaded);
            foreach ((string address, Object asset) in loaded)
            {
                if (asset == null)
                {
                    continue;
                }
                Type type = asset.GetType();
                if (!assets.TryGetValue(type, out Dictionary<string, Object> byAddress))
                {
                    byAddress = new Dictionary<string, Object>();
                    assets.Add(type, byAddress);
                }
                byAddress[address] = asset;
                ownerCounts.TryGetValue((type, address), out int count);
                ownerCounts[(type, address)] = count + 1;
            }
        }

        /// <summary>(타입, 주소)의 라벨 소유 수를 내리고 0이 되면 테이블에서 뺀다.</summary>
        /// <param name="type">에셋 타입</param>
        /// <param name="address">에셋 주소</param>
        private void RemoveOwner(Type type, string address)
        {
            if (!ownerCounts.TryGetValue((type, address), out int count))
            {
                return;
            }
            if (count > 1)
            {
                ownerCounts[(type, address)] = count - 1;
                return;
            }
            ownerCounts.Remove((type, address));
            if (assets.TryGetValue(type, out Dictionary<string, Object> byAddress))
            {
                byAddress.Remove(address);
            }
        }

        #endregion
    }
}
