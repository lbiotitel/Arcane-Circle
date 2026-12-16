using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Stats;
using WagonSystem;

namespace UISystem
{
    // 기물 툴팁의 글을 구역별로 만든다: 조건마다 효과, 능력치, 받는 효과, 아이콘 설명 (수치는 강조색, 키워드는 아이콘, 그 레벨의 값)
    public static class PartTooltipText
    {
        private const string NO_ICON = "<space=1.5em>";   // 아이콘 없는 능력치 이름을 다른 줄과 맞추는 빈칸
        private static readonly Regex numbers = new Regex(@"[+\-×]?\d+(?:\.\d+)?(?:%|배)?(?!칸)");   // "8칸" 같은 범위 이름은 뺀다

        /// <summary>놓지 않은 기물(상점·창고·도감)의 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(WagonPartData data, int level)
        {
            List<TooltipBlock> blocks = Effects(data, level);
            if (data.Kind != EWagonPartKind.Plank) blocks.Add(BaseStats(data, level));
            AddKeywords(blocks, data, level);
            return blocks;
        }

        /// <summary>놓인 기물의 구역을 만든다 (능력치는 강화와 이웃 보너스를 더한 지금 값).</summary>
        /// <param name="layout">기물이 놓인 마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(WagonLayout layout, PlacedPart part, StatContainer combat)
        {
            List<TooltipBlock> blocks = Effects(part.Data, part.EffectiveLevel, part.Power / part.LevelScale);
            if (part.Data.Kind != EWagonPartKind.Plank) blocks.Add(CombatStats(part, combat));
            string received = Received(layout, part);
            if (received.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Received, "받는 효과", received));
            AddKeywords(blocks, part.Data, part.EffectiveLevel);
            return blocks;
        }

        /// <summary>등급과 종류를 한 줄로 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "레어 · 포탑", 타워는 "오크 · 타워"</returns>
        public static string SubLine(WagonPartData data)
        {
            return data.IsTower ? EquipmentText.TypeName(data) : $"{GradeStyle.GetName(data.Grade)} · {EquipmentText.TypeName(data)}";
        }

        /// <summary>주는 스탯·골드·규칙·능력을 조건마다 한 구역으로 묶는다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <param name="power">스탯과 규칙 수치에 더 곱할 배율</param>
        /// <returns>조건이 제목인 구역들</returns>
        public static List<TooltipBlock> Effects(WagonPartData data, int level, double power = 1d)
        {
            double scale = LevelScale(level);
            List<(string header, List<string> lines)> groups = new List<(string header, List<string> lines)>();
            if (data.Kind == EWagonPartKind.Plank) AddLine(groups, string.Empty, "마차 바닥을 넓힌다");
            foreach (EquipmentStat stat in data.Stats) AddLine(groups, data.Kind == EWagonPartKind.Barracks ? "소환한 병사" : "마차 전체", EquipmentText.Line(new EquipmentStat(stat.Type, stat.ModType, stat.Value * scale * power)));
            if (data.RoundGold > 0f) AddLine(groups, "매 판", $"골드 +{data.RoundGold * scale:0}{(data.GoldNeedsIntact ? " (부서지면 못 받음)" : string.Empty)}");
            foreach (PieceRule rule in data.Rules) AddLine(groups, rule.Header(), rule.Describe(scale * power));
            foreach (PieceAbility ability in data.Abilities) AddLine(groups, AbilityText.Condition(ability, level), AbilityText.ShortEffect(ability, level));
            List<TooltipBlock> blocks = new List<TooltipBlock>();
            foreach ((string header, List<string> lines) in groups) blocks.Add(new TooltipBlock(ETooltipBlock.Effect, KeywordText.WithIcons(header), KeywordText.WithIcons(Highlight(string.Join("\n", lines)))));
            return blocks;
        }

        /// <summary>공격·소환과 체력 같은 기본 수치 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <returns>이름과 값 구역</returns>
        public static TooltipBlock BaseStats(WagonPartData data, int level)
        {
            double scale = LevelScale(level);
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            if (data.Kind == EWagonPartKind.Barracks && data is BarracksPieceData barracks) AddSquad(names, values, barracks, level);
            else if (data is TurretPieceData turret)
            {
                StatBlock block = turret.TurretStats;
                AddRow(names, values, "attack", "공격력", $"{block.GetBaseValue(EStatType.Attack) * scale:0.#}");
                AddRow(names, values, "speed", "공격 속도", $"{block.GetBaseValue(EStatType.AttackSpeed):0.#}/초");
                AddRow(names, values, "range", "사거리", $"{block.GetBaseValue(EStatType.AttackRange):0}m");
                if (turret.EnergyCost > 0f) AddRow(names, values, "energy", "행동력 소모", $"{turret.EnergyCost:0.#}");
            }
            AddRow(names, values, "hp", "체력", $"{data.Hp * scale:0}");
            return StatBlockOf(names, values);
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

        /// <summary>놓인 기물의 지금 능력치 구역을 만든다 (기본값 그대로인 피해 배율·치명타·넉백은 뺀다).</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <returns>이름과 값 구역</returns>
        private static TooltipBlock CombatStats(PlacedPart part, StatContainer combat)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            if (combat != null)
            {
                BarracksPieceData barracks = part.Data as BarracksPieceData;
                if (barracks != null) AddSquad(names, values, barracks, part.EffectiveLevel);
                AddRow(names, values, "attack", "공격력", $"{combat.GetValue(EStatType.Attack):0.##}");
                double damage = combat.GetValue(EStatType.Damage);
                if (Math.Abs(damage - 1d) > 0.001d) AddRow(names, values, "damage", "피해 배율", $"×{damage:0.##}");
                AddRow(names, values, "speed", "공격 속도", $"{combat.GetValue(EStatType.AttackSpeed):0.##}/초");
                AddRow(names, values, "range", "사거리", $"{(barracks != null ? barracks.UnitRange : combat.GetValue(EStatType.AttackRange)):0.#}m");
                double crit = combat.GetValue(EStatType.CritChance);
                if (crit > 0d) AddRow(names, values, "crit", "치명타", $"{crit * 100d:0.#}% ×{combat.GetValue(EStatType.CritDamage):0.##}");
                double knockback = combat.GetValue(EStatType.KnockbackChance);
                if (knockback > 0d) AddRow(names, values, string.Empty, "넉백 확률", $"{knockback * 100d:0.#}%");
                if (part.Data is TurretPieceData turret && turret.EnergyCost > 0f) AddRow(names, values, "energy", "행동력 소모", $"{turret.EnergyCost * combat.GetValue(EStatType.EnergyCost):0.##}");
            }
            AddRow(names, values, "hp", "체력", $"{part.MaxHp:0.#}");
            if (part.Thorns > 0d) AddRow(names, values, "thorns", "가시", $"{part.Thorns:0.#}");
            return StatBlockOf(names, values);
        }

        /// <summary>다른 기물이 이 기물에 주는 효과를 준 기물마다 한 줄씩 쓴다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">받는 기물</param>
        /// <returns>예: "탄약고: 공격력 +20%", 없으면 빈 글</returns>
        private static string Received(WagonLayout layout, PlacedPart part)
        {
            List<(PlacedPart giver, PieceRule rule)> received = new List<(PlacedPart giver, PieceRule rule)>();
            layout.GetReceivedRules(part, received);
            StringBuilder text = new StringBuilder();
            foreach ((PlacedPart giver, PieceRule rule) in received)
            {
                string line = rule.Describe(giver.Power);
                if (rule is StatRule stat)
                {
                    EquipmentStat given = stat.Evaluate(layout, giver);
                    if (given.Value == 0d) continue;
                    line = EquipmentText.Line(given);
                }
                text.Append(text.Length > 0 ? "\n" : string.Empty).Append($"{giver.Data.DisplayName}: {KeywordText.WithIcons(line)}");
            }
            return text.ToString();
        }

        /// <summary>효과에 나왔지만 능력치에 이름이 없는 아이콘의 설명 구역을 더한다.</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        private static void AddKeywords(List<TooltipBlock> blocks, WagonPartData data, int level)
        {
            string shown = string.Empty;
            string named = string.Empty;
            foreach (TooltipBlock block in blocks)
            {
                if (block.Kind == ETooltipBlock.Stat) named += block.Body;
                else shown += block.Title + block.Body;
            }
            string text = KeywordText.Explain(shown, named, Statuses(data, level));
            if (text.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Keyword, string.Empty, text));
        }

        /// <summary>막사의 병사 수·소환 간격·행동력 줄을 더한다.</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="barracks">막사</param>
        /// <param name="level">레벨</param>
        private static void AddSquad(StringBuilder names, StringBuilder values, BarracksPieceData barracks, int level)
        {
            AddRow(names, values, string.Empty, "병사", $"{barracks.SquadSize(level)}명");
            AddRow(names, values, string.Empty, "소환 간격", $"{barracks.UnitCooldown:0.#}초");
            AddRow(names, values, "energy", "행동력 소모", $"{barracks.EnergyCost:0.#}");
        }

        /// <summary>이름과 값 한 줄을 더한다.</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="icon">아이콘 이름, 없으면 빈 글</param>
        /// <param name="name">능력치 이름</param>
        /// <param name="value">값</param>
        private static void AddRow(StringBuilder names, StringBuilder values, string icon, string name, string value)
        {
            if (names.Length > 0)
            {
                names.Append('\n');
                values.Append('\n');
            }
            names.Append(icon.Length > 0 ? KeywordText.Icon(icon) + " " : NO_ICON).Append(name);
            values.Append(value);
        }

        /// <summary>모은 이름과 값으로 능력치 구역을 만든다.</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <returns>능력치 구역</returns>
        private static TooltipBlock StatBlockOf(StringBuilder names, StringBuilder values)
        {
            return new TooltipBlock(ETooltipBlock.Stat, "능력치", names.ToString(), values.ToString());
        }

        /// <summary>같은 조건이 있으면 그 밑에, 없으면 새 묶음에 한 줄을 더한다.</summary>
        /// <param name="groups">조건 묶음 목록</param>
        /// <param name="header">조건</param>
        /// <param name="line">효과 한 줄</param>
        private static void AddLine(List<(string header, List<string> lines)> groups, string header, string line)
        {
            int index = groups.FindIndex(group => group.header == header);
            if (index >= 0) groups[index].lines.Add(line);
            else groups.Add((header, new List<string> { line }));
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
