using UnityEngine;

namespace CastleSystem
{
    // 격자 칸과 성 로컬 위치를 서로 바꾸는 계산 (땅 한가운데가 원점, y가 작을수록 앞)
    public static class CastleGrid
    {
        public const float MODEL_SIZE = 0.7f;                  // 한 칸짜리 모형의 크기 (m)
        private const float CELL_GAP = MODEL_SIZE / 6f;        // 칸 사이 틈 (복셀 2개)
        public const float CELL_SIZE = MODEL_SIZE + CELL_GAP;  // 격자 칸과 칸 사이 거리 (m)

        public const float GROUND_TOP = 0.015f;   // 배경 바닥과 겹쳐 깜빡이지 않게 띄운 성 땅의 윗면 높이 (m)

        /// <summary>격자 칸(소수 가능)을 성 가운데 기준 로컬 위치로 바꾼다 (y가 작을수록 앞).</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="height">높이 (m)</param>
        /// <returns>성 로컬 위치</returns>
        public static Vector3 CellToLocal(CastleLayout layout, Vector2 cell, float height)
        {
            return CellToLocal(layout.Board.LandCenter, cell, height);
        }

        /// <summary>격자 칸(소수 가능)을 정한 칸이 원점인 로컬 위치로 바꾼다.</summary>
        /// <param name="origin">원점이 될 칸</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="height">높이 (m)</param>
        /// <returns>로컬 위치</returns>
        public static Vector3 CellToLocal(Vector2 origin, Vector2 cell, float height)
        {
            return new Vector3((cell.x - origin.x) * CELL_SIZE, height, -(cell.y - origin.y) * CELL_SIZE);
        }

        /// <summary>광선이 바닥 평면에 닿는 격자 좌표를 구한다 (내림하면 칸 번호).</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="body">성 차체</param>
        /// <param name="ray">화면에서 쏜 광선</param>
        /// <param name="point">격자 좌표 (소수)</param>
        /// <returns>격자 위인지</returns>
        public static bool TryGetCellPoint(CastleLayout layout, Transform body, Ray ray, out Vector2 point)
        {
            point = default;
            Plane deck = new Plane(body.up, body.TransformPoint(new Vector3(0f, GROUND_TOP, 0f)));
            if (!deck.Raycast(ray, out float enter)) return false;
            point = LocalToCell(layout, body.InverseTransformPoint(ray.GetPoint(enter))) + Vector2.one * 0.5f;
            return point.x >= 0f && point.y >= 0f && point.x < layout.GridSize.x && point.y < layout.GridSize.y;
        }

        /// <summary>차체 로컬 위치를 격자 칸(소수, 정수가 칸 가운데)으로 바꾼다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="local">차체 로컬 위치</param>
        /// <returns>격자 칸 (소수)</returns>
        private static Vector2 LocalToCell(CastleLayout layout, Vector3 local)
        {
            return new Vector2(local.x / CELL_SIZE + layout.Board.LandCenter.x, -local.z / CELL_SIZE + layout.Board.LandCenter.y);
        }
    }
}
