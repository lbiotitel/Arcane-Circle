using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // 광선이 모형의 보이는 면에 닿는지 충돌체 없이 검사한다 (전투 판정과 섞이지 않는다)
    public static class ModelPicker
    {
        private static readonly Dictionary<Mesh, (Vector3[] vertices, int[] triangles)> shapes = new Dictionary<Mesh, (Vector3[] vertices, int[] triangles)>();   // 메시마다 한 번만 꺼내 둔 면
        private static readonly List<MeshFilter> filters = new List<MeshFilter>();   // 모형의 메시를 모으는 임시 목록

        /// <summary>광선이 모형에 처음 닿는 거리를 구한다 (숨긴 부위는 넘어간다).</summary>
        /// <param name="model">모형 루트</param>
        /// <param name="ray">월드 광선</param>
        /// <param name="distance">닿은 거리 (m)</param>
        /// <returns>닿았는지</returns>
        public static bool TryHit(Transform model, Ray ray, out float distance)
        {
            distance = float.PositiveInfinity;
            model.GetComponentsInChildren(false, filters);
            foreach (MeshFilter filter in filters)
            {
                Renderer renderer = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled) continue;
                if (!renderer.bounds.IntersectRay(ray, out float boxDistance) || boxDistance >= distance) continue;
                distance = Mathf.Min(distance, HitMesh(filter, ray));
            }
            return !float.IsPositiveInfinity(distance);
        }

        /// <summary>광선이 메시의 면에 처음 닿는 거리를 구한다.</summary>
        /// <param name="filter">메시</param>
        /// <param name="ray">월드 광선</param>
        /// <returns>거리 (m), 닿지 않으면 무한대</returns>
        private static float HitMesh(MeshFilter filter, Ray ray)
        {
            (Vector3[] vertices, int[] triangles) = GetShape(filter.sharedMesh);
            Vector3 origin = filter.transform.InverseTransformPoint(ray.origin);
            Vector3 direction = filter.transform.InverseTransformVector(ray.direction);   // 길이를 그대로 두어 거리가 월드 단위로 나온다
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < triangles.Length; i += 3)
                nearest = Mathf.Min(nearest, HitTriangle(origin, direction, vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]));
            return nearest;
        }

        /// <summary>메시의 꼭짓점과 삼각형을 꺼낸다 (처음 한 번만 복사한다).</summary>
        /// <param name="mesh">메시</param>
        /// <returns>꼭짓점과 삼각형</returns>
        private static (Vector3[] vertices, int[] triangles) GetShape(Mesh mesh)
        {
            if (!shapes.TryGetValue(mesh, out (Vector3[] vertices, int[] triangles) shape)) shapes[mesh] = shape = (mesh.vertices, mesh.triangles);
            return shape;
        }

        /// <summary>광선이 삼각형에 닿는 거리를 구한다.</summary>
        /// <param name="origin">시작점</param>
        /// <param name="direction">방향</param>
        /// <param name="a">첫 꼭짓점</param>
        /// <param name="b">둘째 꼭짓점</param>
        /// <param name="c">셋째 꼭짓점</param>
        /// <returns>방향 길이를 1로 본 거리, 닿지 않으면 무한대</returns>
        private static float HitTriangle(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 normal = Vector3.Cross(direction, ac);
            float determinant = Vector3.Dot(ab, normal);
            if (Mathf.Approximately(determinant, 0f)) return float.PositiveInfinity;   // 면과 나란하다
            Vector3 toOrigin = origin - a;
            float u = Vector3.Dot(toOrigin, normal) / determinant;
            Vector3 side = Vector3.Cross(toOrigin, ab);
            float v = Vector3.Dot(direction, side) / determinant;
            float distance = Vector3.Dot(ac, side) / determinant;
            return u >= 0f && v >= 0f && u + v <= 1f && distance >= 0f ? distance : float.PositiveInfinity;
        }
    }
}
