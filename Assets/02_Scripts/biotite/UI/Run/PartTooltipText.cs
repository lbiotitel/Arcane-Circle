using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Stats;
using WagonSystem;

namespace UISystem
{
    // 기물 툴팁의 글을 구역별로 만든다: 기본 수치, 조건 소제목과 효과, 상태이상 설명 (수치는 강조색, 키워드는 아이콘, 그 레벨의 값)
    public static class PartTooltipText
    {
        private const string HEADER_FORMAT = "<align=center><color=#A8ADC4>{0}</color></align>";   // 조건 소제목
        private const string SECTION_GAP = "\n<size=40%>\n</size>";                                // 구역 사이 빈 줄
        private static readonly Regex numbers = new Regex(@"[+\-×]?\d+(?:\.\d+)?(?:%|배)?(?!칸)");   // "8칸" 같은 범위 이름은 뺀다

        /// <summary>공격·소환과 체력 같은 기본 수치를 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <returns>한두 줄 글</returns>
        public static string BaseStats(WagonPartData data, int level)
        {
            double scale = LevelScale(level);
            if (data.Kind == EWagonPartKind.Plank) return "마차 바닥을 넓힌다";
            string hp = $"{KeywordText.Icon("hp")} {data.Hp * scale:0}";
            if (data.Kind == EWagonPartKind.Barracks && data is BarracksPieceData barracks) return Highlight($"{barracks.UnitCooldown:0}초마다 병사 {barracks.SquadSize(level)}명\n{KeywordText.Icon("energy")} {barracks.EnergyCost:0.#}   {hp}");
            if (!(data is TurretPieceData turret)) return Highlight(hp);
            StatBlock block = turret.TurretStats;
            string energy = turret.EnergyCost > 0f ? $"{KeywordText.Icon("energy")} {turret.EnergyCost:0.#}   " : string.Empty;
            return Highlight($"{KeywordText.Icon("attack")} {block.GetBaseValue(EStatType.Attack) * scale:0.#}   {KeywordText.Icon("speed")} {block.GetBaseValue(EStatType.AttackSpeed):0.#}   {KeywordText.Icon("range")} {block.GetBaseValue(EStatType.AttackRange):0}m\n{energy}{hp}");
        }

        /// <summary>주는 스탯·골드·규칙·능력을 조건 소제목 아래 효과로 묶어 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <returns>여러 구역 글, 효과가 없으면 빈 글</returns>
        public static string Effects(WagonPartData data, int level)
        {
            double scale = LevelScale(level);
            List<(string header, List<string> lines)> sections = new List<(string header, List<string> lines)>();
            foreach (EquipmentStat stat in data.Stats) AddLine(sections, data.Kind == EWagonPartKind.Barracks ? "소환한 병사" : "마차 전체", StatLine(stat, scale));
            if (data.RoundGold > 0f) AddLine(sections, "매 판", $"골드 +{data.RoundGold * scale:0}{(data.GoldNeedsIntact ? " (부서지면 못 받음)" : string.Empty)}");
            foreach (PieceRule rule in data.Rules) AddLine(sections, rule.Header(), rule.Describe(scale));
            foreach (PieceAbility ability in data.Abilities) AddLine(sections, AbilityText.Condition(ability, level), AbilityText.ShortEffect(ability, level));
            StringBuilder text = new StringBuilder();
            foreach ((string header, List<string> lines) in sections)
            {
                if (text.Length > 0) text.Append(SECTION_GAP);
                text.AppendFormat(HEADER_FORMAT, Highlight(header));
                foreach (string line in lines) text.Append('\n').Append(Highlight(line));
            }
            return KeywordText.WithIcons(text.ToString());
        }

        /// <summary>능력이 거는 상태이상마다 설명 한 줄을 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <returns>예: "화상: 초당 피해 40%", 없으면 빈 글</returns>
        public static string Statuses(WagonPartData data, int level)
        {
            List<string> lines = new List<string>();
            foreach (PieceAbility ability in data.Abilities)
            {
                foreach (AbilityEffect effect in ability.Effects)
                {
                    if (!(effect is StatusEffect status)) continue;
                    string line = $"{status.Name}: {Highlight(status.Detail(LevelScale(level)))}";
                    if (!lines.Contains(line)) lines.Add(line);
                }
            }
            return string.Join("\n", lines);
        }

        /// <summary>같은 소제목이 있으면 그 밑에, 없으면 새 구역에 한 줄을 더한다.</summary>
        /// <param name="sections">구역 목록</param>
        /// <param name="header">소제목</param>
        /// <param name="line">효과 한 줄</param>
        private static void AddLine(List<(string header, List<string> lines)> sections, string header, string line)
        {
            int index = sections.FindIndex(section => section.header == header);
            if (index >= 0) sections[index].lines.Add(line);
            else sections.Add((header, new List<string> { line }));
        }

        /// <summary>스탯에 레벨 배율을 곱해 한 줄로 쓴다.</summary>
        /// <param name="stat">스탯</param>
        /// <param name="scale">레벨 배율</param>
        /// <returns>예: "공격력 +20%"</returns>
        private static string StatLine(EquipmentStat stat, double scale)
        {
            return EquipmentText.Line(new EquipmentStat(stat.Type, stat.ModType, stat.Value * scale));
        }

        /// <summary>글 속 수치를 강조색으로 감싼다.</summary>
        /// <param name="text">글</param>
        /// <returns>색 태그를 넣은 글</returns>
        private static string Highlight(string text)
        {
            return numbers.Replace(text, "<color=#FFD54A>$0</color>");
        }

        /// <summary>레벨마다 50%씩 커지는 배율을 구한다.</summary>
        /// <param name="level">레벨</param>
        /// <returns>배율</returns>
        private static double LevelScale(int level)
        {
            return 1d + 0.5d * (level - 1);
        }
    }
}
