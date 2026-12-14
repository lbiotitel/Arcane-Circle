using RunSystem;
using UnityEngine;

namespace UISystem
{
    // 종족별 바탕색, 카드 틀과 종족 선택 창이 함께 쓴다
    public static class FactionStyle
    {
        /// <summary>종족의 바탕색을 반환한다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>바탕색</returns>
        public static Color GetColor(EFaction faction)
        {
            switch (faction)
            {
                case EFaction.Orc:
                    return new Color(0.5f, 0.7f, 0.29f);     // 풀색
                case EFaction.Elf:
                    return new Color(0.37f, 0.83f, 0.63f);   // 옥색
                case EFaction.Demon:
                    return new Color(0.88f, 0.33f, 0.24f);   // 붉은색
                case EFaction.Dwarf:
                    return new Color(0.83f, 0.6f, 0.29f);    // 황동색
                case EFaction.Human:
                    return new Color(0.36f, 0.55f, 0.94f);   // 파란색
                case EFaction.Pirate:
                    return new Color(0.25f, 0.71f, 0.78f);   // 청록색
                case EFaction.Undead:
                    return new Color(0.65f, 0.55f, 0.85f);   // 보라색
                default:
                    return new Color(0.62f, 0.5f, 0.36f);    // 공용: 갈색
            }
        }
    }
}
