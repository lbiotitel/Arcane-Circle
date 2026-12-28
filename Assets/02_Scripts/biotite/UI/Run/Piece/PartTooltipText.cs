using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Stats;
using WagonSystem;

namespace UISystem
{
    // 기물 툴팁의 글을 구역별로 만든다: 조건마다 효과, 능력치, 받는 효과, 병사, 아이콘 설명 (수치는 강조색, 키워드는 아이콘)
    public static class PartTooltipText
    {
        private const string NO_ICON = "<space=1.5em>";   // 아이콘 없는 능력치 이름을 다른 줄과 맞추는 빈칸
        private const string NUMBER_COLOR = "#FFD54A";    // 수치 강조색
        private const string CHANGED_COLOR = "#5CE08A";   // 배율로 달라진 수치 색
        private static readonly Regex numbers = new Regex(@"[+\-×]?\d+(?:\.\d+)?(?:%|배)?(?!칸)");   // "8칸" 같은 범위 이름은 뺀다

        #region 툴팁 칸 만들기

        /// <summary>놓지 않은 기물(상점·창고·도감)의 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(WagonPartData data)
        {
            List<TooltipBlock> blocks = Effects(data);
            if (!data.IsPlank) blocks.Add(BaseStats(data));
            if (data is BarracksPieceData barracks && PreviewStats(data) is StatContainer unit) blocks.Add(UnitStats(barracks, unit));
            AddKeywords(blocks, data);
            return blocks;
        }

        /// <summary>놓인 기물의 구역을 만든다 (능력치는 강화와 이웃 보너스를 더한 지금 값).</summary>
        /// <param name="layout">기물이 놓인 마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <param name="energyRegen">요새의 초당 행동력 회복</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(WagonLayout layout, PlacedPart part, StatContainer combat, double energyRegen)
        {
            EffectAccount account = layout.EffectBank.Of(part);
            List<TooltipBlock> blocks = Effects(part.Data, account, layout.Board);
            if (!part.Data.IsPlank) blocks.Add(CombatStats(account, combat, energyRegen));
            if (account.UnitPiece != null && combat != null) blocks.Add(UnitStats(account.UnitPiece, combat));
            string received = Received(layout, part);
            if (received.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Received, "받는 효과", received));
            AddKeywords(blocks, part.Data, account.Power);
            return blocks;
        }

        /// <summary>등급과 종류를 한 줄로 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "레어 · 포탑", 타워는 "오크 · 타워"</returns>
        public static string SubLine(WagonPartData data)
        {
            return data.IsTower ? EquipmentText.TypeName(data) : $"{GradeStyle.GetName(data.Grade)} · {EquipmentText.TypeName(data)}";
        }

        /// <summary>주는 스탯·골드·패시브·능력을 조건마다 한 구역으로 묶는다 (놓인 기물이면 배율·개수·누적을 계산한 지금 값).</summary>
        /// <param name="data">기물</param>
        /// <param name="account">놓인 기물의 효과 통장, 놓기 전이면 null</param>
        /// <param name="board">기물이 놓인 바닥판, 놓기 전이면 null</param>
        /// <returns>조건이 제목인 구역들</returns>
        public static List<TooltipBlock> Effects(WagonPartData data, EffectAccount account = null, WagonBoard board = null)
        {
            double power = account?.Power ?? 1d;
            List<(string header, List<string> lines)> groups = new List<(string header, List<string> lines)>();
            if (data.IsPlank) AddLine(groups, string.Empty, "마차 바닥을 넓힌다");
            foreach (StatModifier stat in data.Stats)
            {
                if (data.Kind == EWagonPartKind.Barracks) AddLine(groups, "소환한 병사", Highlight(EquipmentText.Line(stat)));   // 병사가 타고난 값에는 배율이 붙지 않는다
                else AddLine(groups, "마차 전체", Compare(scale => EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale)), power));
            }
            if (data.RoundGold > 0f) AddLine(groups, "매 판", Highlight($"골드 +{data.RoundGold:0}{(data.IsGoldIntactOnly ? " (부서지면 못 받음)" : string.Empty)}"));
            foreach (PassiveAbility passive in data.Passives) foreach (PassiveEffect effect in passive.Effects) AddLine(groups, passive.Header(), Compare(scale => board != null ? passive.DescribeNow(effect, scale, board, account.Part) : passive.Describe(effect, scale), power));
            foreach (TriggerAbility ability in data.Abilities) if (!ability.IsAction) AddLine(groups, AbilityText.Condition(ability, account), Compare(scale => AbilityText.ShortEffect(ability, data, scale), power));
            if (!data.IsPlank && groups.Count == 0 && !string.IsNullOrEmpty(data.Description)) AddLine(groups, "효과", Highlight(data.Description));   // 능력을 짜기 전엔 시트 효과 글
            List<TooltipBlock> blocks = new List<TooltipBlock>();
            foreach ((string header, List<string> lines) in groups) blocks.Add(new TooltipBlock(ETooltipBlock.Effect, KeywordText.WithIcons(header), KeywordText.WithIcons(string.Join("\n", lines))));
            return blocks;
        }

        /// <summary>효과에 나온 아이콘·상태이상·낱말의 설명 구역을 더한다.</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="data">기물</param>
        /// <param name="power">수치 배율</param>
        private static void AddKeywords(List<TooltipBlock> blocks, WagonPartData data, double power = 1d)
        {
            string shown = string.Empty;
            foreach (TooltipBlock block in blocks) if (block.Kind != ETooltipBlock.Stat && block.Kind != ETooltipBlock.Unit) shown += $"{block.Title}\n{block.Body}\n";
            string text = KeywordText.Explain(shown, Statuses(data, power));
            if (text.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Keyword, string.Empty, text));
        }

        #endregion

        #region 합체 정보

        /// <summary>이 기물이 재료인 조합을 남은 재료와 결과로 한 줄씩 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <returns>예: "+ 군마 마구간 → 철갑 기병대", 없으면 빈 글</returns>
        public static string Fusions(WagonPartData data, IReadOnlyList<FusionRecipe> recipes)
        {
            List<string> lines = new List<string>();
            foreach (FusionRecipe recipe in recipes)
            {
                List<WagonPartData> others = new List<WagonPartData>(recipe.Materials);
                if (!others.Remove(data)) continue;
                string color = UnityEngine.ColorUtility.ToHtmlStringRGB(GradeStyle.GetColor(recipe.Result.Grade));
                lines.Add($"+ {JoinNames(others)} → <color=#{color}>{recipe.Result.DisplayName}</color>");
            }
            return string.Join("\n", lines);
        }

        /// <summary>이 기물이 결과인 조합의 재료를 한 줄씩 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <returns>예: "종자 막사 + 방패 정비공", 없으면 빈 글</returns>
        public static string Sources(WagonPartData data, IReadOnlyList<FusionRecipe> recipes)
        {
            List<string> lines = new List<string>();
            foreach (FusionRecipe recipe in recipes) if (recipe.Result == data) lines.Add(JoinNames(recipe.Materials));
            return string.Join("\n", lines);
        }

        /// <summary>기물 이름을 +로 잇는다.</summary>
        /// <param name="pieces">기물들</param>
        /// <returns>이은 글</returns>
        private static string JoinNames(IReadOnlyList<WagonPartData> pieces)
        {
            List<string> names = new List<string>();
            foreach (WagonPartData piece in pieces) names.Add(piece.DisplayName);
            return string.Join(" + ", names);
        }

        #endregion

        #region 스탯 칸

        /// <summary>공격·소환과 체력 같은 기본 수치 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>이름과 값 구역</returns>
        public static TooltipBlock BaseStats(WagonPartData data)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            StatRows(names, values, new EffectAccount(new PlacedPart(data, UnityEngine.Vector2Int.zero, 0)), PreviewStats(data), null);
            AddRow(names, values, "hp", "체력", $"{data.Hp:0}");
            return new TooltipBlock(ETooltipBlock.Stat, "능력치", names.ToString(), values.ToString());
        }

        /// <summary>놓기 전 기물의 기본 전투 스탯을 만든다 (포탑은 포탑 스탯, 막사는 병사 스탯 시트의 병사 하나).</summary>
        /// <param name="data">기물</param>
        /// <returns>기본 스탯, 싸우지 않는 기물이면 null</returns>
        private static StatContainer PreviewStats(WagonPartData data)
        {
            StatBlock defaults = Load<DefaultStats>(Defines.Resource.Data.DEFAULT_STATS)?.Stats;
            if (data is TurretPieceData turret) return turret.TurretStats.CreateStats(defaults);
            if (data.Kind != EWagonPartKind.Barracks || !(data is BarracksPieceData barracks) || !barracks.IsCallingSquads) return null;
            StatContainer unit = barracks.UnitStats.CreateStats(defaults);
            foreach (StatModifier stat in barracks.Stats) unit.AddModifier(stat, data);
            return unit;
        }

        /// <summary>놓인 기물의 지금 능력치 구역을 만든다.</summary>
        /// <param name="account">놓인 기물의 효과 통장</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <param name="energyRegen">요새의 초당 행동력 회복</param>
        /// <returns>이름과 값 구역</returns>
        private static TooltipBlock CombatStats(EffectAccount account, StatContainer combat, double energyRegen)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            StatRows(names, values, account, combat, energyRegen);
            AddRow(names, values, "hp", "체력", $"{account.MaxHp:0.#}");
            if (account.Thorns > 0d) AddRow(names, values, "thorns", "가시", $"{account.Thorns:0.#}");
            if (account.Evasion > 0d) AddRow(names, values, string.Empty, "회피", $"{account.Evasion * 100d:0.#}%");
            return new TooltipBlock(ETooltipBlock.Stat, "능력치", names.ToString(), values.ToString());
        }

        /// <summary>막사가 부르는 병사 하나의 능력치 구역을 만든다.</summary>
        /// <param name="barracks">병사를 가진 막사 기물</param>
        /// <param name="stats">병사 스탯</param>
        /// <returns>병사 그림이 붙은 이름과 값 구역</returns>
        private static TooltipBlock UnitStats(BarracksPieceData barracks, StatContainer stats)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            AddRow(names, values, "hp", "체력", $"{stats.GetValue(EStatType.MaxHp):0.#}");
            FightRows(names, values, stats, stats.GetValue(EStatType.AttackSpeed));
            double resist = stats.GetValue(EStatType.KnockbackResist);
            if (resist > 0d) AddRow(names, values, "knockback", "넉백 저항", $"{resist * 100d:0.#}%");
            return new TooltipBlock(ETooltipBlock.Unit, "병사", names.ToString(), values.ToString(), barracks.UnitIcon);
        }

        /// <summary>상점과 설치 툴팁이 함께 쓰는 기물의 소환·공격 줄을 더한다.</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="account">기물의 효과 통장, 놓기 전이면 빈 통장</param>
        /// <param name="stats">전투 스탯, 싸우지 않는 기물이면 null</param>
        /// <param name="energyRegen">요새의 초당 행동력 회복, 놓기 전이면 null</param>
        private static void StatRows(StringBuilder names, StringBuilder values, EffectAccount account, StatContainer stats, double? energyRegen)
        {
            if (account.UnitPiece is { IsCallingSquads: true }) AddSquad(names, values, account);
            if (stats == null) return;
            TurretPieceData turret = account.Part.Data as TurretPieceData;
            if (turret != null && turret.EnergyCost > 0f) AddRow(names, values, "energy", "행동력 소모", $"{turret.EnergyCost * (energyRegen.HasValue ? stats.GetValue(EStatType.EnergyCost) : 1d):0.##}");
            if (turret != null) FightRows(names, values, stats, stats.GetValue(EStatType.AttackSpeed) * account.Speed);
            if (energyRegen.HasValue && (turret is { EnergyCost: > 0f } || account.UnitPiece is { IsCallingSquads: true })) AddRow(names, values, "energy", "행동력 회복", $"{energyRegen.Value:0.##}/초");
        }

        /// <summary>포탑과 병사가 함께 쓰는 공격 줄을 더한다 (피해 배율은 1배가 아닐 때만 쓴다).</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="stats">전투 스탯</param>
        /// <param name="attackRate">속도까지 곱한 초당 공격 횟수</param>
        private static void FightRows(StringBuilder names, StringBuilder values, StatContainer stats, double attackRate)
        {
            AddRow(names, values, "attack", "공격력", $"{stats.GetValue(EStatType.Attack):0.##}");
            double damage = stats.GetValue(EStatType.Damage);
            if (stats.Contains(EStatType.Damage) && Math.Abs(damage - 1d) > 0.001d) AddRow(names, values, "damage", "피해 배율", $"×{damage:0.##}");
            AddRow(names, values, "speed", "초당 공격", $"{attackRate:0.##}회");
            AddRow(names, values, "range", "사거리", $"{stats.GetValue(EStatType.AttackRange):0.#}m");
            AddRow(names, values, "crit", "치명타", $"{stats.GetValue(EStatType.CritChance) * 100d:0.#}% ×{stats.GetValue(EStatType.CritDamage):0.##}");
            AddRow(names, values, "knockback", "넉백 확률", $"{stats.GetValue(EStatType.KnockbackChance) * 100d:0.#}%");
        }

        /// <summary>막사의 병사 수·소환 간격·행동력 줄을 더한다 (받은 인원과 속도까지 반영한다).</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="account">막사의 효과 통장</param>
        private static void AddSquad(StringBuilder names, StringBuilder values, EffectAccount account)
        {
            BarracksPieceData barracks = account.UnitPiece;
            AddRow(names, values, "squad", "병사", $"{Math.Max(1, barracks.SquadSize + (int)account.Get(EStatType.SquadSize))}명");
            AddRow(names, values, "cooldown", "소환 간격", $"{barracks.Action.EveryFor(account) / account.Speed:0.#}초");
            AddRow(names, values, "energy", "행동력 소모", $"{barracks.EnergyCost:0.#}");
        }

        /// <summary>플레이 중이면 불러 둔 에셋을 꺼낸다 (에디터 테스트에서는 null).</summary>
        /// <param name="address">에셋 주소</param>
        /// <returns>에셋, 없으면 null</returns>
        private static T Load<T>(string address) where T : UnityEngine.Object
        {
            return UnityEngine.Application.isPlaying && Managers.Resource.TryGet(address, out T asset) ? asset : null;
        }

        #endregion

        #region 상태이상과 받은 효과

        /// <summary>능력이 거는 상태이상마다 설명 한 줄을 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="power">수치 배율</param>
        /// <returns>예: "화상: 초당 피해 40%", 없으면 빈 글</returns>
        public static string Statuses(WagonPartData data, double power = 1d)
        {
            List<string> lines = new List<string>();
            foreach (TriggerAbility ability in data.Abilities)
            {
                foreach (TriggerEffect effect in ability.Effects)
                {
                    if (!(effect is InflictStatusEffect status)) continue;
                    string line = $"{status.Name}: {Compare(status.Detail, power)}";
                    if (!lines.Contains(line)) lines.Add(line);
                }
            }
            return string.Join("\n", lines);
        }

        /// <summary>다른 기물이 이 기물에 주는 효과를 준 기물마다 한 줄씩 쓴다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="part">받는 기물</param>
        /// <returns>예: "탄약고: 공격력 +20%", 없으면 빈 글</returns>
        private static string Received(WagonLayout layout, PlacedPart part)
        {
            StringBuilder text = new StringBuilder();
            foreach ((PlacedPart giver, PassiveAbility passive, WagonBoard home) in layout.EffectBank.PassivesOn(layout.Board, part))
            foreach (PassiveEffect effect in passive.Effects)
            {
                if (giver == part || home != layout.Board) continue;   // 자기 효과와 상대가 건 효과는 빼고 이웃이 준 것만
                string line = passive.Describe(effect, layout.EffectBank.Of(giver).Power);
                if (effect is StatPassiveEffect stat)
                {
                    if (!layout.EffectBank.Of(part).TryGetStat(stat, giver, out StatModifier given)) continue;
                    line = stat.Line(given);
                }
                text.Append(text.Length > 0 ? "\n" : string.Empty).Append($"{giver.Data.DisplayName}: {KeywordText.WithIcons(line)}");
            }
            if (part.Data.IsPlank) return text.ToString();
            foreach (PlacedPart giver in layout.Placed)
            {
                if (giver == part || giver.PartDuelState.IsBroken) continue;
                foreach (TriggerAbility ability in giver.Data.Abilities)
                {
                    if (!Receives(layout.Board, giver, part, ability)) continue;
                    string line = AbilityText.ReceivedLine(ability, layout.EffectBank.Of(giver));
                    if (line.Length > 0) text.Append(text.Length > 0 ? "\n" : string.Empty).Append($"{giver.Data.DisplayName}: {KeywordText.WithIcons(line)}");
                }
            }
            return text.ToString();
        }

        /// <summary>다른 기물의 능력이 이 기물에 걸리는지 확인한다 (그 기물 대상이면 발동 범위로 본다).</summary>
        /// <param name="board">두 기물이 놓인 바닥판</param>
        /// <param name="giver">능력을 가진 기물</param>
        /// <param name="part">받는 기물</param>
        /// <param name="ability">능력</param>
        /// <returns>걸리는지</returns>
        private static bool Receives(WagonBoard board, PlacedPart giver, PlacedPart part, TriggerAbility ability)
        {
            if (AbilityText.TargetsTriggerPart(ability))
                return ability.TriggerSide == ETriggerSide.Ours && ability.TriggerArea != ENeighborArea.Self
                    && PartFilter.Matches(part.Data, ability.TriggerKinds, ability.TriggerTags) && board.IsInArea(giver, part, ability.TriggerArea);
            return ability.TargetArea != ENeighborArea.Self && PartFilter.Matches(part.Data, ability.TargetKinds, ability.TargetTags) && board.IsInArea(giver, part, ability.TargetArea);
        }

        #endregion

        #region 줄 쓰기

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
            return numbers.Replace(text, $"<color={NUMBER_COLOR}>$0</color>");
        }

        /// <summary>배율을 넣어 쓴 글에서 원래와 달라진 수치는 초록색, 나머지는 강조색으로 감싼다.</summary>
        /// <param name="write">배율을 받아 글을 쓰는 함수</param>
        /// <param name="power">수치 배율</param>
        /// <returns>색 태그를 넣은 글</returns>
        private static string Compare(Func<double, string> write, double power)
        {
            string text = write(power);
            if (power == 1d) return Highlight(text);
            MatchCollection before = numbers.Matches(write(1d));
            int index = 0;
            return numbers.Replace(text, match =>
            {
                bool isChanged = index < before.Count && before[index].Value != match.Value;
                index++;
                return $"<color={(isChanged ? CHANGED_COLOR : NUMBER_COLOR)}>{match.Value}</color>";
            });
        }

        #endregion
    }
}
