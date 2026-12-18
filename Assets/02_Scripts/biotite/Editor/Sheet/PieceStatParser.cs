using System.Globalization;
using System.Text.RegularExpressions;

namespace EditorTools.PieceSheet
{
    // 시트 '기본 수치' 글(예: "공격력 3, 초당 0.8회, 사거리 14m, 체력 20")을 수치로 읽는다
    public static class PieceStatParser
    {
        private const string NUMBER = @"(\d+(?:\.\d+)?)";

        private static readonly Regex attack = new Regex(@"공격력\s*" + NUMBER);
        private static readonly Regex attackSpeed = new Regex(@"초당\s*" + NUMBER + @"\s*회");
        private static readonly Regex range = new Regex(@"사거리\s*" + NUMBER + @"\s*m");

        private static readonly Regex squad = new Regex(NUMBER + @"\s*초마다\s*[^\d,(]*?(\d+)\s*명");
        private static readonly Regex unitScale = new Regex(@"크기\s*" + NUMBER + @"\s*배");

        private static readonly Regex hp = new Regex(@"체력\s*" + NUMBER + @"(?![\d.])(?!\s*배)");

        /// <summary>기본 수치 글을 읽는다.</summary>
        /// <param name="text">시트의 기본 수치 글</param>
        /// <returns>읽은 수치, 적히지 않은 값은 null</returns>
        public static PieceStats Parse(string text)
        {
            PieceStats stats = new PieceStats();
            if (string.IsNullOrEmpty(text)) return stats;
            stats.Attack = First(attack, text);
            stats.AttackSpeed = First(attackSpeed, text);
            stats.Range = First(range, text);
            Match squadMatch = squad.Match(text);
            if (squadMatch.Success)
            {
                stats.UnitCooldown = ToFloat(squadMatch.Groups[1].Value);
                stats.UnitSquad = int.Parse(squadMatch.Groups[2].Value, CultureInfo.InvariantCulture);
            }
            stats.UnitScale = First(unitScale, text);
            MatchCollection hpMatches = hp.Matches(text);
            if (hpMatches.Count > 0) stats.Hp = ToFloat(hpMatches[hpMatches.Count - 1].Groups[1].Value);
            return stats;
        }

        /// <summary>처음 맞는 수치를 읽는다.</summary>
        /// <param name="pattern">수치 하나를 잡는 패턴</param>
        /// <param name="text">읽을 글</param>
        /// <returns>수치, 없으면 null</returns>
        private static float? First(Regex pattern, string text)
        {
            Match match = pattern.Match(text);
            return match.Success ? ToFloat(match.Groups[1].Value) : (float?)null;
        }

        /// <summary>점 소수 글을 수로 바꾼다.</summary>
        /// <param name="value">수 글</param>
        /// <returns>수</returns>
        private static float ToFloat(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }
    }
}
