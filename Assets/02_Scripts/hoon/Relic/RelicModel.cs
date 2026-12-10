using UnityEngine;

namespace Relics
{
    // 유물 모델을 만들어 정해진 크기로 맞추고 가운데에 놓는다 (진열장·미리보기 공용)
    public static class RelicModel
    {
        /// <summary>프리팹을 부모 아래 만들고 물리를 떼어 가장 긴 변이 size가 되게 맞춘 뒤 부모 위치에 가운데를 맞춘다.</summary>
        /// <param name="prefab">유물 모델 프리팹</param>
        /// <param name="parent">놓을 위치</param>
        /// <param name="size">가장 긴 변의 길이 (m)</param>
        /// <returns>만든 모델, 프리팹이 없으면 null</returns>
        public static GameObject Spawn(GameObject prefab, Transform parent, float size)
        {
            if (prefab == null)
            {
                return null;
            }
            GameObject model = Object.Instantiate(prefab, parent);
            model.transform.localPosition = Vector3.zero;
            foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>())
            {
                Object.Destroy(body);
            }
            foreach (Collider collider in model.GetComponentsInChildren<Collider>())
            {
                Object.Destroy(collider);
            }
            Bounds bounds = GetBounds(model);
            float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (longest > 0f)
            {
                model.transform.localScale *= size / longest;
            }
            model.transform.position += parent.position - GetBounds(model).center;
            return model;
        }

        /// <summary>모델의 모든 렌더러를 감싸는 월드 경계를 구한다.</summary>
        /// <param name="model">대상 모델</param>
        /// <returns>합친 경계, 렌더러가 없으면 위치만 가진 경계</returns>
        private static Bounds GetBounds(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(model.transform.position, Vector3.zero);
            }
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }
    }
}
