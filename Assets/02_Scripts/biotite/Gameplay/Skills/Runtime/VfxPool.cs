using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Skills
{
    // 한 대결의 병사와 포탑이 함께 쓰는 이펙트 보관함: 프리팹과 크기가 같은 이펙트를 돌려쓴다
    public class VfxPool : IDisposable
    {
        private readonly Dictionary<(GameObject prefab, float scale), ObjectPool<GameObject>> pools = new Dictionary<(GameObject prefab, float scale), ObjectPool<GameObject>>();

        /// <summary>쉬는 이펙트를 프리팹의 처음 방향으로 켜서 꺼내고, 없으면 만든다.</summary>
        /// <param name="prefab">이펙트 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <returns>켜진 이펙트</returns>
        public GameObject Get(GameObject prefab, float scale)
        {
            if (!pools.TryGetValue((prefab, scale), out ObjectPool<GameObject> pool))
            {
                pool = CreatePool(prefab, scale);
                pools.Add((prefab, scale), pool);
            }
            return pool.Get();
        }

        /// <summary>다 쓴 이펙트를 꺼서 돌려받는다, 씬과 함께 이미 사라졌으면 건너뛰고 보관함을 비운 뒤면 없앤다.</summary>
        /// <param name="prefab">이펙트 프리팹</param>
        /// <param name="scale">꺼낼 때의 크기 배율</param>
        /// <param name="instance">돌려줄 이펙트</param>
        public void Release(GameObject prefab, float scale, GameObject instance)
        {
            if (instance == null) return;
            if (pools.TryGetValue((prefab, scale), out ObjectPool<GameObject> pool)) pool.Release(instance);
            else Object.Destroy(instance);
        }

        /// <summary>쉬고 있는 이펙트를 모두 없앤다.</summary>
        public void Dispose()
        {
            foreach (ObjectPool<GameObject> pool in pools.Values) pool.Dispose();
            pools.Clear();
        }

        /// <summary>프리팹과 크기 하나를 맡는 풀을 만든다.</summary>
        /// <param name="prefab">이펙트 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <returns>만든 풀</returns>
        private static ObjectPool<GameObject> CreatePool(GameObject prefab, float scale)
        {
            return new ObjectPool<GameObject>(
                () => SkillCaster.CreateVfx(prefab, scale),
                instance =>
                {
                    instance.transform.rotation = prefab.transform.rotation;
                    instance.SetActive(true);
                },
                instance => instance.SetActive(false),
                instance =>
                {
                    if (instance != null) Object.Destroy(instance);
                });
        }
    }
}
