using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EditorTools.Voxel
{
    // 복셀 격자에서 빈 칸과 맞닿은 면만 모아 팔레트 텍스처 UV를 단 메시를 만든다
    public static class VoxelMesher
    {
        private static readonly Vector3Int[] directions =
        {
            Vector3Int.up, Vector3Int.down, Vector3Int.right, Vector3Int.left, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
        };

        private static readonly Vector3[][] corners =   // 방향별 면 네 모서리, 밖에서 볼 때 시계 방향
        {
            new[] { new Vector3(0, 1, 0), new Vector3(0, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, 0) },
            new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 0, 1), new Vector3(0, 0, 1) },
            new[] { new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(1, 1, 1), new Vector3(1, 0, 1) },
            new[] { new Vector3(0, 0, 1), new Vector3(0, 1, 1), new Vector3(0, 1, 0), new Vector3(0, 0, 0) },
            new[] { new Vector3(1, 0, 1), new Vector3(1, 1, 1), new Vector3(0, 1, 1), new Vector3(0, 0, 1) },
            new[] { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0), new Vector3(1, 0, 0) },
        };

        /// <summary>격자를 메시로 만든다.</summary>
        /// <param name="grid">팔레트 색 번호 격자</param>
        /// <param name="palette">음영과 UV를 정할 팔레트</param>
        /// <param name="origin">메시 원점이 될 복셀 좌표</param>
        /// <param name="voxelSize">복셀 한 칸 크기 (m)</param>
        /// <param name="name">메시 이름</param>
        /// <returns>만든 메시</returns>
        public static Mesh Build(int[,,] grid, VoxelPalette palette, Vector3 origin, float voxelSize, string name)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            Vector3Int size = new Vector3Int(grid.GetLength(0), grid.GetLength(1), grid.GetLength(2));
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    for (int z = 0; z < size.z; z++)
                    {
                        int color = grid[x, y, z];
                        if (color == VoxelModelFile.EMPTY) continue;
                        Vector2 uv = new Vector2((palette.PickPixel(color, x, y, z) + 0.5f) / palette.PixelCount, 0.5f);
                        for (int d = 0; d < directions.Length; d++)
                        {
                            Vector3Int n = new Vector3Int(x, y, z) + directions[d];
                            if (IsSolid(grid, size, n)) continue;
                            int start = vertices.Count;
                            foreach (Vector3 corner in corners[d])
                            {
                                vertices.Add((new Vector3(x, y, z) + corner - origin) * voxelSize);
                                normals.Add(directions[d]);
                                uvs.Add(uv);
                            }
                            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                        }
                    }
            Mesh mesh = new Mesh { name = name };
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>칸이 격자 안에 있고 채워져 있는지 확인한다.</summary>
        /// <param name="grid">격자</param>
        /// <param name="size">격자 크기</param>
        /// <param name="cell">볼 칸</param>
        /// <returns>채워진 칸인지</returns>
        private static bool IsSolid(int[,,] grid, Vector3Int size, Vector3Int cell)
        {
            if (cell.x < 0 || cell.y < 0 || cell.z < 0 || cell.x >= size.x || cell.y >= size.y || cell.z >= size.z) return false;
            return grid[cell.x, cell.y, cell.z] != VoxelModelFile.EMPTY;
        }
    }
}
