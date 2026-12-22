using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PvpStats
{
    // 기물 표를 구글 시트에 붙일 글로 바꾼다 (붙이면 칸이 바로 나뉘도록 탭으로 나눈다)
    public static class StatsCsv
    {
        private const char SEPARATOR = '\t';

        /// <summary>기물 통계를 머리글이 있는 표 글로 바꾼다.</summary>
        /// <param name="stats">보여 주는 순서의 기물 통계</param>
        /// <param name="nameOf">id → 이름</param>
        /// <param name="factionOf">id → 종족 이름</param>
        /// <param name="gradeOf">id → 등급 이름</param>
        /// <returns>표 글</returns>
        public static string ToCsv(IReadOnlyList<PieceStat> stats, Func<string, string> nameOf, Func<string, string> factionOf, Func<string, string> gradeOf)
        {
            StringBuilder text = new StringBuilder();
            Line(text, "id", "이름", "종족", "등급", "선택률", "승률", "승률 차", "오차", "피해 비중", "표본");
            foreach (PieceStat stat in stats)
            {
                Line(text, stat.Id, Clean(nameOf(stat.Id)), factionOf(stat.Id), gradeOf(stat.Id), Number(stat.PickRate), Number(stat.WinRate),
                    Number(stat.Lift), Number(stat.Margin), Number(stat.DamageShare), stat.Picks.ToString(CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }

        /// <summary>칸들을 한 줄로 이어 붙인다.</summary>
        /// <param name="text">쌓을 곳</param>
        /// <param name="cells">칸 글</param>
        private static void Line(StringBuilder text, params string[] cells)
        {
            text.Append(string.Join(SEPARATOR.ToString(), cells)).Append('\n');
        }

        /// <summary>0~1 값을 시트가 숫자로 읽는 소수 글로 바꾼다.</summary>
        /// <param name="value">값</param>
        /// <returns>"0.5523"</returns>
        private static string Number(float value)
        {
            return value.ToString("0.0000", CultureInfo.InvariantCulture);
        }

        /// <summary>칸을 깨뜨리는 탭·줄바꿈을 빈칸으로 바꾼다.</summary>
        /// <param name="value">글</param>
        /// <returns>고친 글</returns>
        private static string Clean(string value)
        {
            return (value ?? "").Replace(SEPARATOR, ' ').Replace('\n', ' ');
        }
    }
}
