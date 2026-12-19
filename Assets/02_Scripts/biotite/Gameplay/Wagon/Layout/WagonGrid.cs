using UnityEngine;

namespace WagonSystem
{
    // 격자 칸과 차체 로컬 위치를 서로 바꾸는 계산 (마부 자리가 원점, y가 작을수록 앞)
    public static class WagonGrid
    {
        public const float CELL_SIZE = 0.7f;   // 격자 한 칸의 3D 크기 (m)

        /// <summary>격자 칸(소수 가능)을 마부 자리 기준 차체 로컬 위치로 바꾼다 (y가 작을수록 앞).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="height">높이 (m)</param>
        /// <returns>차체 로컬 위치</returns>
        public static Vector3 CellToLocal(WagonLayout layout, Vector2 cell, float height)
        {
            return new Vector3((cell.x - layout.DriverCell.x) * CELL_SIZE, height, -(cell.y - layout.DriverCell.y) * CELL_SIZE);
        }

        /// <summary>광선이 바닥 평면에 닿는 격자 좌표를 구한다 (내림하면 칸 번호).</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="body">마차 차체</param>
        /// <param name="deckTop">바닥 윗면 높이 (m)</param>
        /// <param name="ray">화면에서 쏜 광선</param>
        /// <param name="point">격자 좌표 (소수)</param>
        /// <returns>격자 위인지</returns>
        public static bool TryGetCellPoint(WagonLayout layout, Transform body, float deckTop, Ray ray, out Vector2 point)
        {
            point = default;
            Plane deck = new Plane(body.up, body.TransformPoint(new Vector3(0f, deckTop, 0f)));
            if (!deck.Raycast(ray, out float enter)) return false;
            point = LocalToCell(layout, body.InverseTransformPoint(ray.GetPoint(enter))) + Vector2.one * 0.5f;
            return point.x >= 0f && point.y >= 0f && point.x < layout.GridSize.x && point.y < layout.GridSize.y;
        }

        /// <summary>차체 로컬 위치를 격자 칸(소수, 정수가 칸 가운데)으로 바꾼다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="local">차체 로컬 위치</param>
        /// <returns>격자 칸 (소수)</returns>
        private static Vector2 LocalToCell(WagonLayout layout, Vector3 local)
        {
            return new Vector2(local.x / CELL_SIZE + layout.DriverCell.x, -local.z / CELL_SIZE + layout.DriverCell.y);
        }
    }
}
