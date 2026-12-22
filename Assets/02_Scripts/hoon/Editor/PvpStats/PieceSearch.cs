using System;

namespace PvpStats
{
    // 기물 검색: 이름·id에 검색어가 들어 있는지 본다 (대소문자 무시, 초성 ㄱㅂㄹ도 그 글자의 첫소리로 맞춘다)
    public static class PieceSearch
    {
        private const char SYLLABLE_FIRST = '가';
        private const char SYLLABLE_LAST = '힣';
        private const int SYLLABLES_PER_INITIAL = 21 * 28;   // 첫소리 하나에 딸린 글자 수 (가운뎃소리 21 × 끝소리 28)
        private const string INITIALS = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

        /// <summary>검색어가 이름이나 id에 들어 있는지 본다 (빈 검색어는 모두 맞음).</summary>
        /// <param name="query">검색어</param>
        /// <param name="name">기물 이름</param>
        /// <param name="id">기물 id</param>
        /// <returns>맞는지</returns>
        public static bool Matches(string query, string name, string id)
        {
            string trimmed = query == null ? "" : query.Trim();
            if (trimmed == "")
            {
                return true;
            }
            return Contains(name ?? "", trimmed) || (id ?? "").IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>글 안 어딘가에서 검색어 글자가 차례로 맞는지 본다.</summary>
        /// <param name="text">찾을 글</param>
        /// <param name="query">검색어</param>
        /// <returns>들어 있는지</returns>
        private static bool Contains(string text, string query)
        {
            for (int start = 0; start + query.Length <= text.Length; start++)
            {
                int i = 0;
                while (i < query.Length && Same(query[i], text[start + i]))
                {
                    i++;
                }
                if (i == query.Length)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>검색어 글자 하나가 글의 글자 하나와 맞는지 본다 (초성이면 그 글자의 첫소리와 비교).</summary>
        /// <param name="query">검색어 글자</param>
        /// <param name="text">글의 글자</param>
        /// <returns>맞는지</returns>
        private static bool Same(char query, char text)
        {
            if (char.ToLowerInvariant(query) == char.ToLowerInvariant(text))
            {
                return true;
            }
            return INITIALS.IndexOf(query) >= 0 && Initial(text) == query;
        }

        /// <summary>한글 글자의 첫소리를 준다.</summary>
        /// <param name="letter">글자</param>
        /// <returns>첫소리, 한글 글자가 아니면 그 글자 그대로</returns>
        private static char Initial(char letter)
        {
            if (letter < SYLLABLE_FIRST || letter > SYLLABLE_LAST)
            {
                return letter;
            }
            return INITIALS[(letter - SYLLABLE_FIRST) / SYLLABLES_PER_INITIAL];
        }
    }
}
