using UnityEngine;

namespace Rank.UI
{
    // 티어의 이름과 색
    public static class RankStyle
    {
        private static readonly string[] Names = { "브론즈", "실버", "골드", "플래티넘", "다이아", "마스터", "그랜드마스터" };   // ERankTier 순서
        private static readonly Color[] Colors =   // ERankTier 순서
        {
            new Color(0.80f, 0.52f, 0.33f),
            new Color(0.74f, 0.79f, 0.86f),
            new Color(0.95f, 0.78f, 0.30f),
            new Color(0.40f, 0.84f, 0.74f),
            new Color(0.45f, 0.68f, 1.00f),
            new Color(1.00f, 0.42f, 0.42f),
            new Color(1.00f, 0.62f, 0.22f)
        };

        /// <summary>티어의 이름을 구한다.</summary>
        /// <param name="tier">티어</param>
        /// <returns>이름</returns>
        public static string NameOf(ERankTier tier)
        {
            return Names[(int)tier];
        }

        /// <summary>티어의 색을 구한다.</summary>
        /// <param name="tier">티어</param>
        /// <returns>색</returns>
        public static Color ColorOf(ERankTier tier)
        {
            return Colors[(int)tier];
        }

        /// <summary>티어 색을 입힌 이름을 만든다 (TMP 글 안에 넣는다).</summary>
        /// <param name="tier">티어</param>
        /// <returns>색 태그가 붙은 이름</returns>
        public static string Tag(ERankTier tier)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(tier))}>{NameOf(tier)}</color>";
        }
    }
}
