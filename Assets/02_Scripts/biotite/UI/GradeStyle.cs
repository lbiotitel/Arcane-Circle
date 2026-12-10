using Items;
using UnityEngine;

namespace UISystem
{
    // 아이템 등급별 글자색과 표시 이름, 스킬창과 툴팁이 함께 쓴다
    public static class GradeStyle
    {
        /// <summary>등급별 글자색을 반환한다.</summary>
        /// <param name="grade">아이템 등급</param>
        /// <returns>글자색</returns>
        public static Color GetColor(EItemGrade grade)
        {
            switch (grade)
            {
                case EItemGrade.Rare:
                    return new Color(0.25f, 0.55f, 1f);     // 파란색
                case EItemGrade.Unique:
                    return new Color(1f, 0.4f, 0.75f);      // 핑크색
                case EItemGrade.Legend:
                    return new Color(1f, 0.6f, 0.1f);       // 주황색
                case EItemGrade.Mythic:
                    return new Color(0.95f, 0.15f, 0.15f);  // 빨간색
                case EItemGrade.LostMagic:
                    return new Color(0.1f, 0.85f, 0.9f);
                default:
                    return Color.white;                     // 노말: 흰색
            }
        }

        /// <summary>등급의 한글 이름을 반환한다.</summary>
        /// <param name="grade">아이템 등급</param>
        /// <returns>표시 이름</returns>
        public static string GetName(EItemGrade grade)
        {
            switch (grade)
            {
                case EItemGrade.Rare:
                    return "레어";
                case EItemGrade.Unique:
                    return "유니크";
                case EItemGrade.Legend:
                    return "레전드";
                case EItemGrade.Mythic:
                    return "신화";
                case EItemGrade.LostMagic:
                    return "로스트 매직";
                default:
                    return "노말";
            }
        }
    }
}
