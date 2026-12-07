using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Object = UnityEngine.Object;

namespace ResourceSystem
{
    // 라벨 단위로 에셋을 로드·해제하는 로더, ResourceTable이 의존한다
    public interface IResourceLoader
    {
        /// <summary>라벨에 속한 에셋을 전부 로드한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        /// <returns>(주소, 에셋) 목록, 같은 주소가 타입별로 여러 번 나올 수 있다</returns>
        public UniTask<IReadOnlyList<(string address, Object asset)>> LoadAsync(string label);

        /// <summary>라벨로 로드한 에셋을 해제한다.</summary>
        /// <param name="label">Addressables 라벨</param>
        public void Release(string label);
    }
}
