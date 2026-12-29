using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EditorTools.Voxel
{
    // 복셀 격자에서 빈 칸과 맞닿은 면만 모아 팔레트 텍스처 UV를 단 메시를 만든다
    public static class VoxelMesher
    {
        private const int DOWN = 1;   // directions에서 아래쪽 번호
        private const int AXIS_COUNT = 3;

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
            return CreateMesh(vertices, normals, uvs, triangles, name);
        }

        /// <summary>격자를 가벼운 배경 메시로 만든다: 위에서 안 보이는 밑면은 빼고, 색이 같은 이웃 면은 하나로 합친다.</summary>
        /// <param name="grid">팔레트 색 번호 격자</param>
        /// <param name="palette">UV를 정할 팔레트 (색마다 음영 하나만 쓴다)</param>
        /// <param name="origin">메시 원점이 될 복셀 좌표</param>
        /// <param name="voxelSize">복셀 한 칸 크기 (m)</param>
        /// <param name="name">메시 이름</param>
        /// <returns>만든 메시</returns>
        public static Mesh BuildMerged(int[,,] grid, VoxelPalette palette, Vector3 origin, float voxelSize, string name)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            Vector3Int size = new Vector3Int(grid.GetLength(0), grid.GetLength(1), grid.GetLength(2));
            for (int d = 0; d < directions.Length; d++)
            {
                if (d == DOWN) continue;
                int depthAxis = directions[d].x != 0 ? 0 : directions[d].y != 0 ? 1 : 2;
                int widthAxis = (depthAxis + 1) % AXIS_COUNT;
                int heightAxis = (depthAxis + 2) % AXIS_COUNT;
                for (int depth = 0; depth < size[depthAxis]; depth++)
                {
                    int[,] faces = CollectFaces(grid, size, d, depthAxis, depth);
                    for (int h = 0; h < size[heightAxis]; h++)
                        for (int w = 0; w < size[widthAxis]; w++)
                        {
                            int color = faces[w, h];
                            if (color == VoxelModelFile.EMPTY) continue;
                            Vector2Int area = TakeRectangle(faces, w, h);
                            Vector3 min = Vector3.zero;
                            min[depthAxis] = depth;
                            min[widthAxis] = w;
                            min[heightAxis] = h;
                            Vector3 span = Vector3.one;
                            span[widthAxis] = area.x;
                            span[heightAxis] = area.y;
                            Vector2 uv = new Vector2((palette.PickPixel(color, 0, 0, 0) + 0.5f) / palette.PixelCount, 0.5f);
                            int start = vertices.Count;
                            foreach (Vector3 corner in corners[d])
                            {
                                vertices.Add((min + Vector3.Scale(corner, span) - origin) * voxelSize);
                                normals.Add(directions[d]);
                                uvs.Add(uv);
                            }
                            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                        }
                }
            }
            return CreateMesh(vertices, normals, uvs, triangles, name);
        }

        /// <summary>한 층에서 그 방향으로 드러난 면의 색을 모은다.</summary>
        /// <param name="grid">격자</param>
        /// <param name="size">격자 크기</param>
        /// <param name="direction">directions의 방향 번호</param>
        /// <param name="depthAxis">방향이 놓인 축</param>
        /// <param name="depth">그 축에서의 층</param>
        /// <returns>면마다의 색 번호, 가려진 면은 EMPTY</returns>
        private static int[,] CollectFaces(int[,,] grid, Vector3Int size, int direction, int depthAxis, int depth)
        {
            int widthAxis = (depthAxis + 1) % AXIS_COUNT;
            int heightAxis = (depthAxis + 2) % AXIS_COUNT;
            int[,] faces = new int[size[widthAxis], size[heightAxis]];
            Vector3Int cell = Vector3Int.zero;
            cell[depthAxis] = depth;
            for (int w = 0; w < size[widthAxis]; w++)
                for (int h = 0; h < size[heightAxis]; h++)
                {
                    cell[widthAxis] = w;
                    cell[heightAxis] = h;
                    faces[w, h] = IsSolid(grid, size, cell + directions[direction]) ? VoxelModelFile.EMPTY : grid[cell.x, cell.y, cell.z];
                }
            return faces;
        }

        /// <summary>시작 면에서 같은 색으로 넓힐 수 있는 가장 긴 직사각형을 떼어 낸다.</summary>
        /// <param name="faces">면마다의 색 번호, 떼어 낸 면은 EMPTY로 바뀐다</param>
        /// <param name="w">시작 가로 칸</param>
        /// <param name="h">시작 세로 칸</param>
        /// <returns>직사각형의 가로·세로 칸 수</returns>
        private static Vector2Int TakeRectangle(int[,] faces, int w, int h)
        {
            int color = faces[w, h];
            int width = 1;
            while (w + width < faces.GetLength(0) && faces[w + width, h] == color) width++;
            int height = 1;
            while (h + height < faces.GetLength(1) && IsRowOf(faces, w, h + height, width, color)) height++;
            for (int x = w; x < w + width; x++)
                for (int y = h; y < h + height; y++)
                    faces[x, y] = VoxelModelFile.EMPTY;
            return new Vector2Int(width, height);
        }

        /// <summary>한 줄이 모두 그 색인지 확인한다.</summary>
        /// <param name="faces">면마다의 색 번호</param>
        /// <param name="w">시작 가로 칸</param>
        /// <param name="h">볼 세로 칸</param>
        /// <param name="width">볼 칸 수</param>
        /// <param name="color">비교할 색 번호</param>
        /// <returns>모두 같은 색인지</returns>
        private static bool IsRowOf(int[,] faces, int w, int h, int width, int color)
        {
            for (int x = w; x < w + width; x++) if (faces[x, h] != color) return false;
            return true;
        }

        /// <summary>모은 면으로 메시를 만든다.</summary>
        /// <param name="vertices">정점</param>
        /// <param name="normals">정점마다의 방향</param>
        /// <param name="uvs">정점마다의 팔레트 자리</param>
        /// <param name="triangles">삼각형 정점 번호</param>
        /// <param name="name">메시 이름</param>
        /// <returns>만든 메시</returns>
        private static Mesh CreateMesh(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles, string name)
        {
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
