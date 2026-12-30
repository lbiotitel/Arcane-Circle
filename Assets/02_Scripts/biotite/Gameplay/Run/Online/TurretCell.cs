using CastleSystem;
using UnityEngine;

namespace OnlineSystem
{
    // 포탑이 놓인 칸을 번호 하나로 바꾼다, 보내는 쪽과 받는 쪽이 같은 포탑을 찾는 데 쓴다
    public static class TurretCell
    {
        private const int ROW = 256;   // 한 줄로 셀 칸 수, 격자보다 넉넉하다

        /// <summary>기물이 놓인 칸의 번호를 구한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>번호</returns>
        public static ushort ToNumber(PlacedPart part)
        {
            Vector2Int cell = part.Position + part.Cells[0];
            return (ushort)(cell.y * ROW + cell.x);
        }

        /// <summary>그 번호의 칸에 놓인 포탑을 찾는다.</summary>
        /// <param name="castleController">성</param>
        /// <param name="number">번호</param>
        /// <returns>포탑, 없으면 null</returns>
        public static Turret Find(CastleController castleController, ushort number)
        {
            PlacedPart part = castleController.Layout.Board.GetPartAt(new Vector2Int(number % ROW, number / ROW));
            PartBody body = part != null ? castleController.FindBody(part) : null;
            return body != null ? body.PartAction as Turret : null;
        }
    }
}
