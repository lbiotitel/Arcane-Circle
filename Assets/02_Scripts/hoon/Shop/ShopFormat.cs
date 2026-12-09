using Items;
using UISystem;
using UnityEngine;

namespace Shop
{
    // 상점 3D 텍스트와 연출에 쓰는 표시 형식
    public static class ShopFormat
    {
        private const float GRADE_WHITEN = 0.3f;   // UI용 등급 색을 어두운 3D 공간에서 보이게 흰색을 섞는 비율

        /// <summary>가격을 "1,234G" 형식으로 바꾼다.</summary>
        /// <param name="price">가격</param>
        /// <returns>표시할 문자열</returns>
        public static string Price(double price)
        {
            return $"{price:N0}G";
        }

        /// <summary>상점에서 쓸 등급 색을 반환한다. 노말은 흰색, 나머지는 등급 색을 밝게 한 색.</summary>
        /// <param name="grade">아이템 등급</param>
        /// <returns>글자와 연출 색</returns>
        public static Color GradeColor(EItemGrade grade)
        {
            if (grade == EItemGrade.Normal)
            {
                return Color.white;
            }
            return Color.Lerp(GradeStyle.GetColor(grade), Color.white, GRADE_WHITEN);
        }
    }
}
