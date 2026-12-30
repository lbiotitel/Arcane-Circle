using UnityEngine;

namespace CastleSystem
{
    // 상태이상의 이름과 걸린 병사에 입힐 색 (데이터를 읽는다)
    public static class StatusStyle
    {
        /// <summary>상태이상의 이름을 데이터에서 읽는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>이름</returns>
        public static string GetName(EStatus status)
        {
            return StatusFactory.Get(status).DisplayName;
        }

        /// <summary>걸린 상태이상 중 색 순서가 가장 앞선 것의 색을 구한다.</summary>
        /// <param name="holder">상태이상 모음</param>
        /// <returns>색, 없으면 흰색</returns>
        public static Color GetColor(StatusHolder holder)
        {
            StatusData top = holder.FindTop();
            return top != null ? top.Color : Color.white;
        }

        /// <summary>상태이상의 색을 데이터에서 읽는다.</summary>
        /// <param name="status">상태이상 종류, 없으면 null</param>
        /// <returns>색, 없으면 흰색</returns>
        public static Color GetColor(EStatus? status)
        {
            return status.HasValue ? StatusFactory.Get(status.Value).Color : Color.white;
        }
    }
}
