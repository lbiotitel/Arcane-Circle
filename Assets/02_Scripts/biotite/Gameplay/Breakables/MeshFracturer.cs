using System.Collections.Generic;
using UnityEngine;

namespace Breakables
{
    // OpenFracture의 MeshSlicer로 메시를 임의 평면으로 반복해 잘라 조각 메시를 만든다
    public static class MeshFracturer
    {
        public const int CRACK_SUBMESH = 2;   // 겉면을 한 번 더 그려 균열 재질을 입힐 서브메시

        private const float MIN_PIECE_RATIO = 0.02f;   // 원본 크기 대비 이보다 얇은 조각은 버린다 (볼록 콜라이더가 만들어지지 않음)

        // 조각 하나: 자기 중심이 원점인 메시와 원래 메시 안에서의 중심 위치
        public readonly struct Piece
        {
            public readonly Mesh Mesh;
            public readonly Vector3 Center;

            /// <summary>조각 메시와 중심 위치를 담는다.</summary>
            /// <param name="mesh">중심이 원점인 조각 메시</param>
            /// <param name="center">원래 메시 로컬 공간에서의 조각 중심</param>
            public Piece(Mesh mesh, Vector3 center)
            {
                Mesh = mesh;
                Center = center;
            }
        }

        /// <summary>메시를 count개쯤의 조각으로 자른다.</summary>
        /// <param name="source">자를 메시 (Read/Write 필요)</param>
        /// <param name="count">목표 조각 수</param>
        /// <returns>조각 목록 (너무 얇은 조각은 빠짐)</returns>
        public static Piece[] Fracture(Mesh source, int count)
        {
            Queue<FragmentData> queue = new Queue<FragmentData>();
            queue.Enqueue(CreateSourceData(source));
            while (queue.Count < count)
            {
                FragmentData data = queue.Dequeue();
                data.CalculateBounds();
                MeshSlicer.Slice(data, Random.onUnitSphere, data.Bounds.center, Vector2.one, Vector2.zero, out FragmentData top, out FragmentData bottom);
                queue.Enqueue(top);
                queue.Enqueue(bottom);
            }

            float minSize = source.bounds.size.magnitude * MIN_PIECE_RATIO;
            List<Piece> pieces = new List<Piece>(queue.Count);
            foreach (FragmentData data in queue)
            {
                if (data.triangleCount == 0) continue;
                Mesh mesh = data.ToMesh();
                Vector3 size = mesh.bounds.size;
                if (Mathf.Min(size.x, size.y, size.z) < minSize) continue;
                pieces.Add(new Piece(mesh, Recenter(mesh)));
            }
            return pieces.ToArray();
        }

        /// <summary>자르기용 데이터를 만든다. UV가 없는 메시는 0 UV를 채운 임시 복사본으로 만든다 (플러그인이 UV를 요구함).</summary>
        /// <param name="source">원본 메시</param>
        /// <returns>자르기용 데이터</returns>
        private static FragmentData CreateSourceData(Mesh source)
        {
            if (source.uv.Length == source.vertexCount) return new FragmentData(source);
            Mesh copy = Object.Instantiate(source);
            copy.uv = new Vector2[source.vertexCount];
            FragmentData data = new FragmentData(copy);
            Object.Destroy(copy);
            return data;
        }

        /// <summary>정점을 메시 중심 기준으로 옮기고 균열용 서브메시를 덧붙인다.</summary>
        /// <param name="mesh">ToMesh로 만든 조각 메시 (서브메시 0 겉면, 1 단면)</param>
        /// <returns>옮기기 전 중심 위치</returns>
        private static Vector3 Recenter(Mesh mesh)
        {
            Vector3 center = mesh.bounds.center;
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] -= center;
            }
            int[] surface = mesh.GetTriangles(0);
            int[] cut = mesh.GetTriangles(1);
            mesh.SetVertices(vertices);
            mesh.subMeshCount = CRACK_SUBMESH + 1;
            mesh.SetTriangles(surface, 0);
            mesh.SetTriangles(cut, 1);
            mesh.SetTriangles(surface, CRACK_SUBMESH);
            mesh.RecalculateBounds();
            return center;
        }
    }
}
