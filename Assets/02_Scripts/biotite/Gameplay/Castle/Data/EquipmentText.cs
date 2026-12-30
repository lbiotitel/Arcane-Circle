using System.Collections.Generic;
using System.Text;
using RunSystem;
using Stats;

namespace CastleSystem
{
    // 기물 스탯·종류·종족을 한글 문구로 바꾼다
    public static class EquipmentText
    {
        private static readonly Dictionary<EStatType, string> StatNames = new Dictionary<EStatType, string>
        {
            { EStatType.Attack, "공격력" },
            { EStatType.Damage, "피해" },
            { EStatType.AttackSpeed, "초당 공격" },
            { EStatType.CritChance, "크리티컬 확률" },
            { EStatType.CritDamage, "크리티컬 데미지" },
            { EStatType.MaxHp, "최대 체력" },
            { EStatType.HpRegen, "체력 재생" },
            { EStatType.MoveSpeed, "이동 속도" },
            { EStatType.AttackRange, "사거리" },
            { EStatType.KnockbackPower, "넉백 힘" },
            { EStatType.KnockbackResist, "넉백 저항" },
            { EStatType.Thorns, "가시" },
            { EStatType.BlastDamage, "폭발 피해" },
            { EStatType.Evasion, "회피" },
            { EStatType.ActionSpeed, "속도" },
            { EStatType.DamageDealt, "주는 피해" },
            { EStatType.WallDamage, "성벽에 주는 피해" },
            { EStatType.DamageTaken, "받는 피해" },
            { EStatType.RangedTaken, "받는 원거리 피해" },
            { EStatType.HealTaken, "받는 회복" },
            { EStatType.PoisonTaken, "받는 독 피해" },
            { EStatType.CritTaken, "노리는 포탑 크리티컬 확률" },
            { EStatType.DamageShare, "피해 나눠 받기" },
        };

        // "이름 값"으로 쓰면 뜻이 안 통하는 스탯의 문장 ({0}은 값, {1}은 %)
        private static readonly Dictionary<EStatType, string> StatSentences = new Dictionary<EStatType, string>
        {
            { EStatType.ShieldRate, "체력 {1:0.#}%의 보호막을 갖고 나온다" },
            { EStatType.Leech, "준 피해의 {1:0.#}%만큼 자기 체력 회복" },
            { EStatType.RegenRate, "1초마다 체력 {1:0.#}% 회복" },
            { EStatType.Guard, "옆의 우리 병사가 쓰러질 피해를 한 번 대신 받는다" },
            { EStatType.Frenzy, "잃은 체력만큼 공격이 빨라진다 (최대 +{1:0.#}%)" },
            { EStatType.SquadSize, "부대 {0:+0;-0}명" },
            { EStatType.SquadRate, "병사 수 {1:+0;-0}%" },
            { EStatType.DamageCap, "한 번에 받는 피해가 최대 {0:0.#}" },
            { EStatType.ChanceBonus, "확률 효과 확률 +{1:0.#}%" },
            { EStatType.CountCut, "N번마다 발동하는 능력의 N이 {0:0} 줄어든다 (최소 2)" },
            { EStatType.DeathDouble, "대결 {0:0}초가 지나면 우리 병사가 죽을 때 2명으로 센다" },
            { EStatType.DiceAdvantage, "우리 주사위는 2번 굴려 높은 쪽을 쓴다" },
            { EStatType.DiceReroll, "우리 주사위가 1이면 한 번 다시 굴린다" },
            { EStatType.ReflectChance, "맞을 때 {1:0.#}% 확률로 피해를 막고 공격자에게 돌려준다" },
            { EStatType.ShieldThorns, "자기 보호막이 있는 동안 가시 +{0:0.#}" },
            { EStatType.Piercing, "보호막을 무시하고, 넘친 피해가 뒤 기물로 이어진다" },
            { EStatType.HoldsFire, "공격하지 않는다" },
            { EStatType.BurnStacks, "우리가 거는 화상이 적마다 {0:0}번까지 겹친다" },
            { EStatType.HealPower, "회복량 +{1:0.#}%" },
            { EStatType.AbilityRepeat, "능력이 발동할 때마다 {0:0}번 더 발동한다" },
        };

        #region 이름

        /// <summary>성 기물 종류 한글 이름을 돌려준다.</summary>
        /// <param name="kind">기물 종류</param>
        /// <returns>이름</returns>
        public static string KindName(EPieceKind kind)
        {
            return kind switch
            {
                EPieceKind.Plank => "판자",
                EPieceKind.Turret => "포탑",
                EPieceKind.Armor => "장갑",
                EPieceKind.Engine => "엔진",
                EPieceKind.Support => "지원 장치",
                EPieceKind.Rune => "룬석",
                EPieceKind.Barracks => "막사",
                _ => "짐칸",
            };
        }

        /// <summary>기물 종류(타워·건물·유닛) 이름을 돌려준다.</summary>
        /// <param name="data">기물</param>
        /// <returns>기물 종류 이름</returns>
        public static string PieceTypeName(PieceData data)
        {
            if (data.IsTower) return "타워";
            return data.Kind == EPieceKind.Barracks ? "유닛" : "건물";
        }

        /// <summary>종족 이름을 돌려준다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>이름</returns>
        public static string FactionName(EFaction faction)
        {
            return faction switch
            {
                EFaction.Orc => "오크",
                EFaction.Elf => "엘프",
                EFaction.Demon => "데몬",
                EFaction.Dwarf => "드워프",
                EFaction.Human => "인간",
                EFaction.Pirate => "해적",
                EFaction.Undead => "언데드",
                _ => "공용",
            };
        }

        /// <summary>효과가 닿는 범위 이름을 돌려준다.</summary>
        /// <param name="area">범위</param>
        /// <returns>이름</returns>
        public static string AreaName(ENeighborArea area)
        {
            return area switch
            {
                ENeighborArea.All => "모든",
                ENeighborArea.OnTop => "위에 놓인",
                ENeighborArea.Enemies => "모든 적",
                _ => "★",
            };
        }

        /// <summary>태그 이름을 돌려준다.</summary>
        /// <param name="tag">태그</param>
        /// <returns>이름</returns>
        public static string TagName(EPieceTag tag)
        {
            return tag switch
            {
                EPieceTag.Summon => "소환",
                EPieceTag.Artillery => "포격",
                EPieceTag.Explosion => "폭발",
                EPieceTag.Defense => "방어",
                EPieceTag.Speed => "속도",
                _ => "강화",
            };
        }

        /// <summary>포탑은 때릴 수 있는 층, 막사는 병사가 지상인지 공중인지 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "대지 ", 나눌 것이 없으면 빈 글</returns>
        private static string RoleName(PieceData data)
        {
            return data switch
            {
                TurretPieceData { AttackLayer: EAttackLayer.Ground } => "대지 ",
                TurretPieceData { AttackLayer: EAttackLayer.Air } => "대공 ",
                TurretPieceData => "혼합 ",
                BarracksPieceData { UnitData: { Move: not EUnitMove.Ground } } => "공중 ",
                BarracksPieceData => "지상 ",
                _ => string.Empty,
            };
        }

        /// <summary>기물 종류 이름을 쓴다 (타워는 종족 이름을, 포탑은 때릴 수 있는 층을, 막사는 병사의 이동을 앞에 쓴다).</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "대지 포탑", "지상 막사", "오크 · 타워"</returns>
        public static string TypeName(PieceData data)
        {
            return data.IsTower ? $"{FactionName(data.Faction)} · 타워" : RoleName(data) + KindName(data.Kind);
        }

        /// <summary>종류 이름들을 가운뎃점으로 잇는다.</summary>
        /// <param name="kinds">종류 목록</param>
        /// <returns>예: "포탑·막사"</returns>
        public static string KindNames(IReadOnlyList<EPieceKind> kinds)
        {
            StringBuilder text = new StringBuilder();
            foreach (EPieceKind kind in kinds) text.Append(text.Length > 0 ? "·" : string.Empty).Append(KindName(kind));
            return text.ToString();
        }

        /// <summary>스탯 한글 이름을 돌려준다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>이름, 표에 없으면 enum 이름</returns>
        public static string StatName(EStatType type)
        {
            return StatNames.TryGetValue(type, out string name) ? name : type.ToString();
        }

        #endregion

        #region 설명 줄

        /// <summary>종류·태그 한 줄을 만든다 (타워만 종족 이름을 앞에 쓴다).</summary>
        /// <param name="data">기물</param>
        /// <returns>한 줄 문구</returns>
        public static string TypeLine(PieceData data)
        {
            StringBuilder text = new StringBuilder(TypeName(data));
            foreach (EPieceTag tag in data.Tags) text.Append($" #{TagName(tag)}");
            return text.ToString();
        }

        /// <summary>매 판 얻는 골드 한 줄을 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="scale">수치 배율</param>
        /// <returns>한 줄 문구</returns>
        public static string GoldLine(PieceData data, double scale)
        {
            return $"{(data.GoldEvery > 1 ? $"{data.GoldEvery}판마다" : "매 판")} 골드 +{data.RoundGold * scale:0}{(data.IsGoldOnWin ? " (이긴 대결만)" : string.Empty)}";
        }

        /// <summary>포탑 기물의 공격력·초당 공격·사거리를 한 줄로 만든다.</summary>
        /// <param name="piece">포탑 기물</param>
        /// <returns>예: "공격력 2 · 초당 1회 · 사거리 16m"</returns>
        private static string TurretLine(TurretPieceData piece)
        {
            StatBlock block = piece.TurretStats;
            return $"공격력 {block.GetBaseValue(EStatType.Attack):0.#} · 초당 {block.GetBaseValue(EStatType.AttackSpeed):0.#}회 · 사거리 {block.GetBaseValue(EStatType.AttackRange):0}m";
        }

        /// <summary>기물·설명 칸에 쓸 종류·스탯·이웃 보너스 여러 줄을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>설명 글</returns>
        public static string PartSummary(PieceData data)
        {
            StringBuilder text = new StringBuilder(TypeLine(data));
            switch (data.Kind)
            {
                case EPieceKind.Turret:
                    if (data is TurretPieceData turret) text.Append($"\n{TurretLine(turret)}");
                    break;
                case EPieceKind.Barracks:
                    if (data is BarracksPieceData barracks) text.Append($"\n대결 시작 시 병사 {barracks.SquadSize}명, {barracks.ReinforceGap:0.#}초마다 지원");
                    if (data is BarracksPieceData { UnitData: UnitData unitData }) foreach (StatModifier stat in unitData.StatModifiers) text.Append($"\n병사 {Line(stat)}");
                    break;
            }
            if (!data.IsPlank) text.Append($"\n성벽 체력 +{data.Hp:0}");
            foreach (StatModifier stat in data.Stats) text.Append($"\n{Line(stat)}");
            if (data.RoundGold > 0f) text.Append($"\n{GoldLine(data, 1d)}");
            foreach (PassiveAbility passive in data.AllPassives) foreach (PassiveEffect effect in passive.Effects) text.Append($"\n{passive.Header()}: {passive.Describe(effect, 1d)}");
            foreach (TriggerAbility ability in data.AllAbilities) text.Append($"\n{AbilityText.Line(ability, data)}");
            return text.ToString();
        }

        #endregion

        #region 스탯 한 줄

        /// <summary>스탯 한 줄을 "이름 값"으로 쓴다 (문장이 따로 있으면 그 문장).</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>문구</returns>
        public static string Line(StatModifier stat)
        {
            if (StatSentences.TryGetValue(stat.Type, out string sentence)) return string.Format(sentence, stat.Value, stat.Value * 100d);
            return $"{StatName(stat.Type)} {FormatValue(stat)}";
        }

        /// <summary>합산 방식에 맞게 값을 +n / +n% / ×n으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>표시 문자열</returns>
        public static string FormatValue(StatModifier stat)
        {
            return stat.ModType switch
            {
                EStatModType.Flat when stat.Type == EStatType.Evasion || stat.Type == EStatType.CritChance || stat.Type == EStatType.KnockbackResist => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                EStatModType.Flat => $"{stat.Value:+0.##;-0.##;0}",
                EStatModType.PercentAdd => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                _ => $"×{1d + stat.Value:0.##}",
            };
        }

        #endregion
    }
}
