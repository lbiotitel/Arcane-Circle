using Skills;

namespace UISystem
{
    // 스킬 원소의 한글 표시 이름, 마법서 툴팁과 몬스터 도감이 함께 쓴다
    public static class ElementStyle
    {
        /// <summary>원소의 한글 이름을 반환한다.</summary>
        /// <param name="element">스킬 원소</param>
        /// <returns>표시 이름</returns>
        public static string GetName(EElementType element)
        {
            switch (element)
            {
                case EElementType.Water:
                    return "물";
                case EElementType.Fire:
                    return "불";
                case EElementType.Earth:
                    return "땅";
                case EElementType.Light:
                    return "빛";
                default:
                    return "어둠";
            }
        }
    }
}
