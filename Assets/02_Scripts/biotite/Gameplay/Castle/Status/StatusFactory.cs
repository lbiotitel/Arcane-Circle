using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;

namespace CastleSystem
{
    // 상태이상 데이터를 어드레서블에서 한 번 올려 종류와 묶어 두고, 걸린 상태이상을 만들어 준다 (게임이 끝날 때까지 내리지 않는다)
    public static class StatusFactory
    {
        private static Dictionary<EStatus, StatusData> datas = new Dictionary<EStatus, StatusData>();

        /// <summary>상태이상 데이터를 모두 불러와 채운다, 첫 씬 전에 한 번 부른다.</summary>
        /// <returns>작업</returns>
        public static async UniTask LoadAsync()
        {
            Init(await Addressables.LoadAssetsAsync<StatusData>(Defines.Resource.Label.STATUS, null).ToUniTask());
        }

        /// <summary>데이터를 종류와 묶는다, 겹치거나 빠진 종류가 있으면 예외를 던지고 전의 것을 그대로 둔다.</summary>
        /// <param name="loaded">상태이상 데이터 전부</param>
        public static void Init(IEnumerable<StatusData> loaded)
        {
            Dictionary<EStatus, StatusData> next = new Dictionary<EStatus, StatusData>();
            foreach (StatusData data in loaded)
                if (!next.TryAdd(data.Type, data)) throw new InvalidOperationException($"[StatusFactory] {data.Type} 데이터가 겹친다: {next[data.Type].name}, {data.name}");
            foreach (EStatus status in Enum.GetValues(typeof(EStatus)))
                if (!next.ContainsKey(status)) throw new InvalidOperationException($"[StatusFactory] {status} 데이터가 없다.");
            datas = next;
        }

        /// <summary>그 종류의 걸린 상태이상을 빈 상태로 새로 만든다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>새 인스턴스</returns>
        public static StatusInstance Create(EStatus status)
        {
            return new StatusInstance(Get(status));
        }

        /// <summary>그 종류의 데이터를 찾는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>모두가 함께 쓰는 데이터</returns>
        public static StatusData Get(EStatus status)
        {
            if (datas.TryGetValue(status, out StatusData data)) return data;
            throw new KeyNotFoundException($"[StatusFactory] {status} 데이터가 없다. LoadAsync를 먼저 불러야 한다.");
        }
    }
}
