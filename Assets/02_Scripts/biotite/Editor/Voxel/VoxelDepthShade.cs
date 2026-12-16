using UnityEngine;

namespace EditorTools.Voxel
{
    // 찍은 기물 그림에 모형의 깊이로 앞뒤 경계선·그림자·바깥 테두리를 그려 넣는다 (직교 카메라 전용)
    public static class VoxelDepthShade
    {
        private const int LINE_WIDTH = 3;             // 경계선과 테두리 굵기 (픽셀)
        private const float LINE_SHADE = 0.4f;        // 경계선 밝기 배율

        private const int SHADOW_LENGTH = 16;         // 그림자가 뻗는 길이 (픽셀)
        private const float SHADOW_SHADE = 0.5f;      // 가장 짙은 그림자에서 줄어드는 밝기
        private static readonly Vector2 shadowSource = new Vector2(-0.45f, 0.9f);   // 빛을 가리는 쪽 (왼쪽 위)

        private const float DEPTH_GAP = 0.1f;         // 앞뒤가 다르다고 보는 깊이 차이 (m)
        private static readonly Color32 outlineColor = new Color32(22, 20, 30, 255);

        /// <summary>그림에 경계선·그림자·테두리를 그려 넣는다.</summary>
        /// <param name="pixels">찍은 그림 (왼쪽 아래부터), 바로 고친다</param>
        /// <param name="size">그림 크기 (픽셀)</param>
        /// <param name="model">찍은 모형</param>
        /// <param name="camera">찍은 카메라</param>
        public static void Apply(Color32[] pixels, Vector2Int size, GameObject model, Camera camera)
        {
            float[] depth = ReadDepth(size, model, camera);
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    int index = y * size.x + x;
                    bool empty = float.IsPositiveInfinity(depth[index]);
                    if (HasNearer(depth, size, x, y)) pixels[index] = empty ? outlineColor : Darken(pixels[index], LINE_SHADE);
                    else if (!empty) pixels[index] = Darken(pixels[index], 1f - SHADOW_SHADE * ShadowAt(depth, size, x, y));
                }
            }
        }

        /// <summary>선 굵기 안에 이 픽셀보다 앞에 있는 면이 있는지 확인한다.</summary>
        /// <param name="depth">픽셀마다의 깊이</param>
        /// <param name="size">그림 크기</param>
        /// <param name="x">가로 자리</param>
        /// <param name="y">세로 자리</param>
        /// <returns>있는지</returns>
        private static bool HasNearer(float[] depth, Vector2Int size, int x, int y)
        {
            float limit = depth[y * size.x + x] - DEPTH_GAP;
            for (int dy = -LINE_WIDTH; dy <= LINE_WIDTH; dy++)
            {
                for (int dx = -LINE_WIDTH; dx <= LINE_WIDTH; dx++)
                {
                    if (dx * dx + dy * dy > LINE_WIDTH * LINE_WIDTH) continue;
                    if (DepthAt(depth, size, x + dx, y + dy) < limit) return true;
                }
            }
            return false;
        }

        /// <summary>빛 쪽으로 가며 앞을 가리는 면을 찾아 그림자 짙기를 구한다 (가까울수록 짙다).</summary>
        /// <param name="depth">픽셀마다의 깊이</param>
        /// <param name="size">그림 크기</param>
        /// <param name="x">가로 자리</param>
        /// <param name="y">세로 자리</param>
        /// <returns>짙기 (0~1)</returns>
        private static float ShadowAt(float[] depth, Vector2Int size, int x, int y)
        {
            float limit = depth[y * size.x + x] - DEPTH_GAP;
            for (int i = 1; i <= SHADOW_LENGTH; i++)
            {
                if (DepthAt(depth, size, x + Mathf.RoundToInt(shadowSource.x * i), y + Mathf.RoundToInt(shadowSource.y * i)) < limit) return 1f - (i - 1f) / SHADOW_LENGTH;
            }
            return 0f;
        }

        /// <summary>그 자리의 깊이를 읽는다.</summary>
        /// <param name="depth">픽셀마다의 깊이</param>
        /// <param name="size">그림 크기</param>
        /// <param name="x">가로 자리</param>
        /// <param name="y">세로 자리</param>
        /// <returns>깊이, 그림 밖이면 무한대</returns>
        private static float DepthAt(float[] depth, Vector2Int size, int x, int y)
        {
            return x < 0 || y < 0 || x >= size.x || y >= size.y ? float.PositiveInfinity : depth[y * size.x + x];
        }

        /// <summary>색을 어둡게 한다 (투명도는 그대로).</summary>
        /// <param name="color">색</param>
        /// <param name="scale">밝기 배율</param>
        /// <returns>어두운 색</returns>
        private static Color32 Darken(Color32 color, float scale)
        {
            return new Color32((byte)(color.r * scale), (byte)(color.g * scale), (byte)(color.b * scale), color.a);
        }

        /// <summary>모형의 삼각형을 카메라 화면에 펼쳐 픽셀마다 가장 가까운 깊이를 구한다.</summary>
        /// <param name="size">그림 크기</param>
        /// <param name="model">모형</param>
        /// <param name="camera">카메라</param>
        /// <returns>픽셀마다의 깊이, 빈 곳은 무한대</returns>
        private static float[] ReadDepth(Vector2Int size, GameObject model, Camera camera)
        {
            float[] depth = new float[size.x * size.y];
            System.Array.Fill(depth, float.PositiveInfinity);
            Quaternion toCamera = Quaternion.Inverse(camera.transform.rotation);
            Vector2 half = new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize);
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] points = filter.sharedMesh.vertices;
                int[] triangles = filter.sharedMesh.triangles;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 point = toCamera * (filter.transform.TransformPoint(points[i]) - camera.transform.position);
                    points[i] = new Vector3((point.x / half.x + 1f) * 0.5f * size.x - 0.5f, (point.y / half.y + 1f) * 0.5f * size.y - 0.5f, point.z);
                }
                for (int i = 0; i < triangles.Length; i += 3) FillTriangle(depth, size, points[triangles[i]], points[triangles[i + 1]], points[triangles[i + 2]]);
            }
            return depth;
        }

        /// <summary>삼각형이 덮는 픽셀에 더 가까운 깊이를 적는다.</summary>
        /// <param name="depth">픽셀마다의 깊이</param>
        /// <param name="size">그림 크기</param>
        /// <param name="a">첫 꼭짓점 (픽셀, 깊이)</param>
        /// <param name="b">둘째 꼭짓점</param>
        /// <param name="c">셋째 꼭짓점</param>
        private static void FillTriangle(float[] depth, Vector2Int size, Vector3 a, Vector3 b, Vector3 c)
        {
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 0.0001f) return;   // 옆에서 봐서 선으로 보이는 면
            int minX = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x)));
            int maxX = Mathf.Min(size.x - 1, Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x)));
            int minY = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.y, b.y, c.y)));
            int maxY = Mathf.Min(size.y - 1, Mathf.FloorToInt(Mathf.Max(a.y, b.y, c.y)));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float toB = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) / area;
                    float toC = ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) / area;
                    if (toB < -0.001f || toC < -0.001f || toB + toC > 1.001f) continue;
                    int index = y * size.x + x;
                    depth[index] = Mathf.Min(depth[index], a.z + (b.z - a.z) * toB + (c.z - a.z) * toC);
                }
            }
        }
    }
}
