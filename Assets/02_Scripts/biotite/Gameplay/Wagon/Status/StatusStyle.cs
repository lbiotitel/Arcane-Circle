using UnityEngine;

namespace WagonSystem
{
    // 상태이상의 이름과 걸린 대상에 입힐 색 (데이터를 읽는다)
    public static class StatusStyle
    {
        private static readonly Color shieldColor = new Color(0.65f, 0.85f, 1f);

        /// <summary>상태이상의 이름을 데이터에서 읽는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>이름</returns>
        public static string GetName(EStatus status)
        {
            return StatusTable.Default.Get(status).DisplayName;
        }

        /// <summary>기물에 입힐 색을 구한다 (상태이상이 없고 보호막·무적이면 보호막 색).</summary>
        /// <param name="part">기물</param>
        /// <returns>색</returns>
        public static Color GetColor(RunnerPart part)
        {
            Color color = GetColor(part.Status);
            return color == Color.white && (part.Shield > 0d || part.IsInvincible) ? shieldColor : color;
        }

        /// <summary>걸린 상태이상 중 색 순서가 가장 앞선 것의 색을 구한다.</summary>
        /// <param name="holder">상태이상 모음</param>
        /// <returns>색, 없으면 흰색</returns>
        public static Color GetColor(StatusHolder holder)
        {
            StatusData top = holder.FindTop();
            return top != null ? top.Color : Color.white;
        }
    }
}
