using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Stats;
using CastleSystem;

namespace UISystem
{
    // 기물 툴팁의 글을 구역별로 만든다: 조건마다 효과, 능력치, 받는 효과, 병사, 아이콘 설명 (수치는 강조색, 키워드는 아이콘)
    public static class PartTooltipText
    {
        private const string NO_ICON = "<space=1.5em>";   // 아이콘 없는 능력치 이름을 다른 줄과 맞추는 빈칸
        private const string NUMBER_COLOR = "#FFD54A";    // 수치 강조색
        private const string CHANGED_COLOR = "#5CE08A";   // 배율로 달라진 수치 색
        private const string SKILL_CONDITION_COLOR = "#F2C240";   // 스킬 조건 색
        private const int FIGHT_BRIEF_ROWS = 2;           // 공격 줄 중 평소에 보일 줄 수 (공격력·초당 공격)
        private const string ALWAYS = "항상";            // 조건 없이 켜져 있는 패시브의 머리글
        private const string HERE = "이곳 ";             // 병사 툴팁에서는 빼는 막사 쪽 표현
        private static readonly Regex numbers = new Regex(@"[+\-×]?\d+(?:\.\d+)?(?:%|배)?(?!칸)");   // "8칸" 같은 범위 이름은 뺀다

        #region 툴팁 칸 만들기

        /// <summary>놓지 않은 기물(상점·창고·도감)의 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(PieceData data)
        {
            List<TooltipBlock> blocks = Effects(data);
            if (!data.IsPlank) AddStats(blocks, BaseStats(data));
            if (data is BarracksPieceData barracks && PreviewStats(data) is StatContainer unit) AddUnit(blocks, barracks.UnitData, unit, data, null, null);
            AddFusions(blocks, data);
            AddKeywords(blocks, data);
            return blocks;
        }

        /// <summary>놓인 기물의 구역을 만든다 (능력치는 강화와 이웃 보너스를 더한 지금 값).</summary>
        /// <param name="layout">기물이 놓인 성 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <returns>위에서부터 보일 구역</returns>
        public static List<TooltipBlock> Blocks(CastleLayout layout, PlacedPart part, StatContainer combat)
        {
            EffectAccount account = layout.EffectBank.Of(part);
            List<TooltipBlock> blocks = Effects(part.Data, account, layout.Board);
            if (!part.Data.IsPlank) AddStats(blocks, CombatStats(account, combat));
            if (account.UnitData != null && combat != null) AddUnit(blocks, account.UnitData, combat, part.Data, account, layout.Board);
            string received = Received(layout, part);
            if (received.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Received, "받는 효과", received, briefRows: 0));
            AddFusions(blocks, part.Data);
            AddKeywords(blocks, part.Data, account.Power);
            return blocks;
        }

        /// <summary>등급과 종류를 한 줄로 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "레어 · 포탑", 타워는 "오크 · 타워"</returns>
        public static string SubLine(PieceData data)
        {
            return data.IsTower ? EquipmentText.TypeName(data) : $"{GradeStyle.GetName(data.Grade)} · {EquipmentText.TypeName(data)}";
        }

        /// <summary>기물이 주는 스탯·골드·패시브·능력을 조건마다 한 구역으로 묶는다 (놓인 기물이면 배율·개수·누적을 계산한 지금 값).</summary>
        /// <param name="data">기물</param>
        /// <param name="account">놓인 기물의 효과 통장, 놓기 전이면 null</param>
        /// <param name="board">기물이 놓인 바닥판, 놓기 전이면 null</param>
        /// <returns>조건이 제목인 구역들</returns>
        public static List<TooltipBlock> Effects(PieceData data, EffectAccount account = null, CastleBoard board = null)
        {
            double power = account?.Power ?? 1d;
            List<(string header, List<string> lines)> groups = new List<(string header, List<string> lines)>();
            if (data.IsPlank) AddLine(groups, string.Empty, "성 바닥을 넓힌다");
            foreach (StatModifier stat in data.Stats) AddLine(groups, "성 전체", Compare(scale => EquipmentText.Line(new StatModifier(stat.Type, stat.ModType, stat.Value * scale)), power));
            if (data.RoundGold > 0f) AddLine(groups, "매 판", Highlight($"골드 +{data.RoundGold:0}"));
            AddAbilities(groups, data.Passives, data.Abilities, data, account, board);
            if (!data.IsPlank && groups.Count == 0 && !data.AllPassives.Any() && !data.AllAbilities.Any() && !string.IsNullOrEmpty(data.Description)) AddLine(groups, "효과", Highlight(data.Description));   // 능력을 짜기 전엔 시트 효과 글
            List<TooltipBlock> blocks = new List<TooltipBlock>();
            foreach ((string header, List<string> lines) in groups) blocks.Add(new TooltipBlock(ETooltipBlock.Effect, KeywordText.WithIcons(header), KeywordText.WithIcons(string.Join("\n", lines))));
            return blocks;
        }

        /// <summary>병사의 능력치와 스킬, 스킬에 나온 낱말의 설명 구역을 더한다.</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="unitData">병사</param>
        /// <param name="stats">병사 스탯</param>
        /// <param name="data">병사를 내보내는 기물</param>
        /// <param name="account">놓인 기물의 효과 통장, 놓기 전이면 null</param>
        /// <param name="board">기물이 놓인 바닥판, 놓기 전이면 null</param>
        private static void AddUnit(List<TooltipBlock> blocks, UnitData unitData, StatContainer stats, PieceData data, EffectAccount account, CastleBoard board)
        {
            blocks.Add(UnitStats(unitData, stats));
            string skills = Skills(unitData, data, account, board);
            if (skills.Length == 0) return;
            blocks.Add(new TooltipBlock(ETooltipBlock.Skill, "스킬", skills));
            string keywords = KeywordText.Explain(skills, Statuses(unitData.Abilities, account?.Power ?? 1d));
            if (keywords.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Skill, string.Empty, keywords, briefRows: 0));
        }

        /// <summary>병사가 가진 스킬을 조건과 하는 일로 쓴다 (늘 켜진 스킬은 조건을 빼고 쓴다).</summary>
        /// <param name="unitData">병사</param>
        /// <param name="data">병사를 내보내는 기물</param>
        /// <param name="account">놓인 기물의 효과 통장, 놓기 전이면 null</param>
        /// <param name="board">기물이 놓인 바닥판, 놓기 전이면 null</param>
        /// <returns>예: "첫 공격 피해 +100%", 스킬이 없으면 빈 글</returns>
        public static string Skills(UnitData unitData, PieceData data, EffectAccount account = null, CastleBoard board = null)
        {
            List<(string header, List<string> lines)> groups = new List<(string header, List<string> lines)>();
            foreach (StatModifier stat in unitData.StatModifiers) AddLine(groups, ALWAYS, Highlight(EquipmentText.Line(stat)));   // 병사가 타고난 값에는 배율이 붙지 않는다
            AddAbilities(groups, unitData.Passives, unitData.Abilities, data, account, board);
            List<string> texts = new List<string>();
            foreach ((string header, List<string> lines) in groups)
            {
                if (header != ALWAYS) texts.Add($"<color={SKILL_CONDITION_COLOR}>{header.Replace(HERE, string.Empty)}</color>");
                texts.AddRange(lines);
            }
            return KeywordText.WithIcons(string.Join("\n", texts));
        }

        /// <summary>패시브와 능력을 조건마다 묶어 더한다.</summary>
        /// <param name="groups">조건 묶음 목록</param>
        /// <param name="passives">패시브</param>
        /// <param name="abilities">능력</param>
        /// <param name="data">패시브와 능력을 쓰는 기물</param>
        /// <param name="account">놓인 기물의 효과 통장, 놓기 전이면 null</param>
        /// <param name="board">기물이 놓인 바닥판, 놓기 전이면 null</param>
        private static void AddAbilities(List<(string header, List<string> lines)> groups, IReadOnlyList<PassiveAbility> passives, IReadOnlyList<TriggerAbility> abilities, PieceData data, EffectAccount account, CastleBoard board)
        {
            double power = account?.Power ?? 1d;
            foreach (PassiveAbility passive in passives) foreach (PassiveEffect effect in passive.Effects) AddLine(groups, passive.Header(), Compare(scale => board != null ? passive.DescribeNow(effect, scale, board, account.Part) : passive.Describe(effect, scale), power));
            foreach (TriggerAbility ability in abilities) AddLine(groups, AbilityText.Condition(ability, account), Compare(scale => AbilityText.ShortEffect(ability, data, scale, account?.Part), power));
        }

        /// <summary>효과에 나온 아이콘·상태이상·낱말의 설명 구역을 더한다 (병사 쪽은 따로 설명한다).</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="data">기물</param>
        /// <param name="power">수치 배율</param>
        private static void AddKeywords(List<TooltipBlock> blocks, PieceData data, double power = 1d)
        {
            string shown = string.Empty;
            foreach (TooltipBlock block in blocks) if (block.Kind == ETooltipBlock.Effect || block.Kind == ETooltipBlock.Received) shown += $"{block.Title}\n{block.Body}\n";
            string text = KeywordText.Explain(shown, Statuses(data.Abilities, power));
            if (text.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Keyword, string.Empty, text, briefRows: 0));
        }

        #endregion

        #region 합체 정보

        /// <summary>이 기물로 하는 합체와 이 기물을 만드는 법 구역을 더한다.</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="data">기물</param>
        private static void AddFusions(List<TooltipBlock> blocks, PieceData data)
        {
            FusionTable table = Load<FusionTable>(Defines.Resource.Data.FUSION_TABLE);
            if (table == null) return;
            string fusions = Fusions(data, table.Recipes);
            string sources = Sources(data, table.Recipes);
            if (fusions.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Fusion, "합체", fusions, briefRows: 0));
            if (sources.Length > 0) blocks.Add(new TooltipBlock(ETooltipBlock.Fusion, "만드는 법", sources, briefRows: 0));
        }

        /// <summary>이 기물이 재료인 조합을 남은 재료와 결과로 한 줄씩 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <returns>예: "+ 군마 마구간 → 철갑 기병대", 없으면 빈 글</returns>
        public static string Fusions(PieceData data, IReadOnlyList<FusionRecipe> recipes)
        {
            List<string> lines = new List<string>();
            foreach (FusionRecipe recipe in recipes)
            {
                List<PieceData> others = new List<PieceData>(recipe.Materials);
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
        public static string Sources(PieceData data, IReadOnlyList<FusionRecipe> recipes)
        {
            List<string> lines = new List<string>();
            foreach (FusionRecipe recipe in recipes) if (recipe.Result == data) lines.Add(JoinNames(recipe.Materials));
            return string.Join("\n", lines);
        }

        /// <summary>기물 이름을 +로 잇는다.</summary>
        /// <param name="pieces">기물들</param>
        /// <returns>이은 글</returns>
        private static string JoinNames(IReadOnlyList<PieceData> pieces)
        {
            List<string> names = new List<string>();
            foreach (PieceData piece in pieces) names.Add(piece.DisplayName);
            return string.Join(" + ", names);
        }

        #endregion

        #region 스탯 칸

        /// <summary>적을 능력치가 있을 때만 구역을 더한다 (지원 장치처럼 수치가 없는 기물은 뺀다).</summary>
        /// <param name="blocks">지금까지 만든 구역</param>
        /// <param name="stats">능력치 구역</param>
        private static void AddStats(List<TooltipBlock> blocks, TooltipBlock stats)
        {
            if (stats.Body.Length > 0) blocks.Add(stats);
        }

        /// <summary>공격·소환 같은 기본 수치 구역을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>이름과 값 구역</returns>
        public static TooltipBlock BaseStats(PieceData data)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            int briefRows = StatRows(names, values, new EffectAccount(new PlacedPart(data, UnityEngine.Vector2Int.zero, 0)), PreviewStats(data));
            return new TooltipBlock(ETooltipBlock.Stat, "능력치", names.ToString(), values.ToString(), briefRows: briefRows);
        }

        /// <summary>놓기 전 기물의 기본 전투 스탯을 만든다 (포탑은 포탑 스탯, 막사는 병사 스탯 시트의 병사 하나).</summary>
        /// <param name="data">기물</param>
        /// <returns>기본 스탯, 싸우지 않는 기물이면 null</returns>
        private static StatContainer PreviewStats(PieceData data)
        {
            StatBlock defaults = Load<DefaultStats>(Defines.Resource.Data.DEFAULT_STATS)?.Stats;
            if (data is TurretPieceData turret) return turret.TurretStats.CreateStats(defaults);
            if (!(data is BarracksPieceData { UnitData: UnitData unitData })) return null;
            StatContainer unit = unitData.Stats.CreateStats(defaults);
            foreach (StatModifier stat in unitData.StatModifiers) unit.AddModifier(stat, data);
            return unit;
        }

        /// <summary>놓인 기물의 지금 능력치 구역을 만든다.</summary>
        /// <param name="account">놓인 기물의 효과 통장</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <returns>이름과 값 구역</returns>
        private static TooltipBlock CombatStats(EffectAccount account, StatContainer combat)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            bool hasWallHp = account.MaxHp > 0d;
            if (hasWallHp) AddRow(names, values, "hp", "성벽 체력", $"+{account.MaxHp:0.#}");
            int briefRows = StatRows(names, values, account, combat) + (hasWallHp ? 1 : 0);
            if (account.Thorns > 0d) AddRow(names, values, "thorns", "가시", $"{account.Thorns:0.#}");
            if (account.Evasion > 0d) AddRow(names, values, string.Empty, "회피", $"{account.Evasion * 100d:0.#}%");
            return new TooltipBlock(ETooltipBlock.Stat, "능력치", names.ToString(), values.ToString(), briefRows: briefRows);
        }

        /// <summary>막사가 부르는 병사 하나의 능력치 구역을 만든다.</summary>
        /// <param name="data">병사 데이터</param>
        /// <param name="stats">병사 스탯</param>
        /// <returns>병사 그림이 붙은 이름과 값 구역</returns>
        private static TooltipBlock UnitStats(UnitData data, StatContainer stats)
        {
            StringBuilder names = new StringBuilder();
            StringBuilder values = new StringBuilder();
            AddRow(names, values, "hp", "체력", $"{stats.GetValue(EStatType.MaxHp):0.#}");
            FightRows(names, values, stats, stats.GetValue(EStatType.AttackSpeed), data.AttackLayer);
            double resist = stats.GetValue(EStatType.KnockbackResist);
            if (resist > 0d) AddRow(names, values, "knockback", "넉백 저항", $"{resist * 100d:0.#}%");
            return new TooltipBlock(ETooltipBlock.Unit, "병사", names.ToString(), values.ToString(), data.Icon, FIGHT_BRIEF_ROWS + 1);   // 체력까지
        }

        /// <summary>상점과 설치 툴팁이 함께 쓰는 기물의 소환·공격 줄을 더한다.</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="account">기물의 효과 통장, 놓기 전이면 빈 통장</param>
        /// <param name="stats">전투 스탯, 싸우지 않는 기물이면 null</param>
        /// <returns>더한 줄 중 평소에 보일 줄 수</returns>
        private static int StatRows(StringBuilder names, StringBuilder values, EffectAccount account, StatContainer stats)
        {
            if (account.UnitPiece != null) AddSquad(names, values, account);
            int squadRows = account.UnitPiece != null ? 1 : 0;   // 병사 수만, 지원군 줄은 뺀다
            if (stats == null || !(account.Part.Data is TurretPieceData turret)) return squadRows;
            FightRows(names, values, stats, stats.GetValue(EStatType.AttackSpeed) * account.Speed, turret.AttackLayer);
            return FIGHT_BRIEF_ROWS;
        }

        /// <summary>포탑과 병사가 함께 쓰는 공격 줄을 평소에 보일 것부터 더한다 (피해 배율은 1배가 아닐 때만 쓴다).</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="stats">전투 스탯</param>
        /// <param name="attackRate">속도까지 곱한 초당 공격 횟수</param>
        /// <param name="layer">때릴 수 있는 층</param>
        private static void FightRows(StringBuilder names, StringBuilder values, StatContainer stats, double attackRate, EAttackLayer layer)
        {
            AddRow(names, values, "attack", "공격력", $"{stats.GetValue(EStatType.Attack):0.##}");
            AddRow(names, values, "speed", "초당 공격", $"{attackRate:0.##}회");
            AddRow(names, values, string.Empty, "공격 대상", layer switch { EAttackLayer.Ground => "지상", EAttackLayer.Air => "공중", _ => "지상·공중" });
            double damage = stats.GetValue(EStatType.Damage);
            if (stats.Contains(EStatType.Damage) && Math.Abs(damage - 1d) > 0.001d) AddRow(names, values, "damage", "피해 배율", $"×{damage:0.##}");
            AddRow(names, values, "range", "사거리", $"{stats.GetValue(EStatType.AttackRange):0.#}m");
            AddRow(names, values, "crit", "치명타", $"{stats.GetValue(EStatType.CritChance) * 100d:0.#}% ×{stats.GetValue(EStatType.CritDamage):0.##}");
            double knockback = stats.GetValue(EStatType.KnockbackPower);
            if (knockback > 0d) AddRow(names, values, "knockback", "넉백", $"{knockback:0.##}m");
        }

        /// <summary>막사가 내보낼 병사 수와 지원군 줄을 더한다 (받은 인원과 속도까지 반영한다).</summary>
        /// <param name="names">이름 글</param>
        /// <param name="values">값 글</param>
        /// <param name="account">막사의 효과 통장</param>
        private static void AddSquad(StringBuilder names, StringBuilder values, EffectAccount account)
        {
            BarracksPieceData barracks = account.UnitPiece;
            int squad = Barracks.CountSquad(barracks, account);
            AddRow(names, values, "squad", "병사", $"{squad}명");
            float gap = Barracks.GetReinforceGap(barracks, account);
            if (gap > 0f) AddRow(names, values, string.Empty, "지원군", Reinforcement(gap, squad));
        }

        /// <summary>지원군이 나오는 규칙을 쓴다 (혼자 나오는 병사는 쓰러진 뒤 간격이 두 번 차야 다시 나온다).</summary>
        /// <param name="gap">간격 (초)</param>
        /// <param name="squad">부대 인원</param>
        /// <returns>예: "12초마다 빈자리의 절반"</returns>
        public static string Reinforcement(float gap, int squad)
        {
            return squad == 1 ? $"쓰러지면 {gap:0.#}~{gap * 2f:0.#}초 뒤 다시" : $"{gap:0.#}초마다 빈자리의 절반";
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
        /// <param name="abilities">기물이나 병사의 능력</param>
        /// <param name="power">수치 배율</param>
        /// <returns>예: "화상: 1초마다 최대 체력의 3%", 없으면 빈 글</returns>
        public static string Statuses(IReadOnlyList<TriggerAbility> abilities, double power = 1d)
        {
            List<string> lines = new List<string>();
            foreach (TriggerAbility ability in abilities)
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
        /// <param name="layout">성 조립 모델</param>
        /// <param name="part">받는 기물</param>
        /// <returns>예: "탄약고: 공격력 +20%", 없으면 빈 글</returns>
        private static string Received(CastleLayout layout, PlacedPart part)
        {
            StringBuilder text = new StringBuilder();
            foreach ((PlacedPart giver, PassiveAbility passive, CastleBoard home) in layout.EffectBank.PassivesOn(layout.Board, part))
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
                if (giver == part) continue;
                foreach (TriggerAbility ability in giver.Data.AllAbilities)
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
        private static bool Receives(CastleBoard board, PlacedPart giver, PlacedPart part, TriggerAbility ability)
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
