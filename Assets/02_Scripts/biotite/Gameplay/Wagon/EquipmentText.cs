using System.Collections.Generic;
using RunSystem;
using Stats;

namespace WagonSystem
{
    // 카드 스탯·종류·종족을 한글 문구로 바꾼다
    public static class EquipmentText
    {
        private static readonly Dictionary<EStatType, string> StatNames = new Dictionary<EStatType, string>
        {
            { EStatType.Attack, "공격력" },
            { EStatType.Damage, "피해" },
            { EStatType.AttackSpeed, "공격 속도" },
            { EStatType.CooldownAcceleration, "평타당 스킬 충전" },
            { EStatType.CritChance, "크리티컬 확률" },
            { EStatType.CritDamage, "크리티컬 데미지" },
            { EStatType.MaxHp, "최대 체력" },
            { EStatType.HpRegen, "체력 재생" },
            { EStatType.MoveSpeed, "이동 속도" },
            { EStatType.BackpackSlots, "적재량" },
            { EStatType.AttackRange, "사거리" },
            { EStatType.KnockbackChance, "넉백 확률" },
        };

        /// <summary>스탯 한 줄을 "이름 값"으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>문구</returns>
        public static string Line(EquipmentStat stat)
        {
            return $"{StatName(stat.Type)} {FormatValue(stat)}";
        }

        /// <summary>마차 부품 종류 한글 이름을 돌려준다.</summary>
        /// <param name="kind">부품 종류</param>
        /// <returns>이름</returns>
        public static string KindName(EWagonPartKind kind)
        {
            return kind switch
            {
                EWagonPartKind.Plank => "판자",
                EWagonPartKind.Turret => "포탑",
                EWagonPartKind.Armor => "장갑",
                EWagonPartKind.Engine => "엔진",
                EWagonPartKind.Support => "지원 장치",
                EWagonPartKind.Rune => "룬석",
                EWagonPartKind.Castle => "성",
                EWagonPartKind.Barracks => "막사",
                _ => "짐칸",
            };
        }

        /// <summary>카드 종류(성·건물·유닛) 이름을 돌려준다.</summary>
        /// <param name="kind">부품 종류</param>
        /// <returns>카드 종류 이름</returns>
        public static string CardTypeName(EWagonPartKind kind)
        {
            return kind switch
            {
                EWagonPartKind.Castle => "성",
                EWagonPartKind.Barracks => "유닛",
                _ => "건물",
            };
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

        /// <summary>이웃 보너스 한 줄을 범위·대상·성장 여부까지 넣어 쓴다.</summary>
        /// <param name="bonus">이웃 보너스</param>
        /// <returns>예: "주변 8칸 포탑마다 공격력 +10% (판마다 누적)"</returns>
        public static string BonusLine(NeighborBonus bonus)
        {
            string growing = bonus.Growing ? " (판마다 누적)" : string.Empty;
            return $"{AreaName(bonus.Area)} {KindName(bonus.TargetKind)}마다 {Line(bonus.Stat)}{growing}";
        }

        /// <summary>효과가 닿는 범위 이름을 돌려준다.</summary>
        /// <param name="area">범위</param>
        /// <returns>이름</returns>
        public static string AreaName(ENeighborArea area)
        {
            return area switch
            {
                ENeighborArea.Around => "주변 8칸",
                ENeighborArea.Row => "같은 줄",
                ENeighborArea.Front => "앞쪽",
                ENeighborArea.All => "모든",
                _ => "맞닿은",
            };
        }

        /// <summary>태그 이름을 돌려준다.</summary>
        /// <param name="tag">태그</param>
        /// <returns>이름</returns>
        public static string TagName(ECardTag tag)
        {
            return tag switch
            {
                ECardTag.Summon => "소환",
                ECardTag.Artillery => "포격",
                ECardTag.Explosion => "폭발",
                ECardTag.Defense => "방어",
                ECardTag.Speed => "속도",
                _ => "강화",
            };
        }

        /// <summary>종류·태그 한 줄을 만든다 (성만 종족 이름을 앞에 쓴다).</summary>
        /// <param name="data">부품</param>
        /// <returns>한 줄 문구</returns>
        public static string TypeLine(WagonPartData data)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder(data.Kind == EWagonPartKind.Castle ? $"{FactionName(data.Faction)} · {KindName(data.Kind)}" : KindName(data.Kind));
            foreach (ECardTag tag in data.Tags) text.Append($" #{TagName(tag)}");
            return text.ToString();
        }

        /// <summary>매 판 얻는 골드 한 줄을 쓴다.</summary>
        /// <param name="data">부품</param>
        /// <param name="scale">레벨 배율</param>
        /// <returns>한 줄 문구</returns>
        public static string GoldLine(WagonPartData data, double scale)
        {
            return $"매 판 골드 +{data.RoundGold * scale:0}{(data.GoldNeedsIntact ? " (부서지면 못 받음)" : string.Empty)}";
        }

        /// <summary>종류 이름들을 가운뎃점으로 잇는다.</summary>
        /// <param name="kinds">종류 목록</param>
        /// <returns>예: "포탑·막사"</returns>
        public static string KindNames(System.Collections.Generic.IReadOnlyList<EWagonPartKind> kinds)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            foreach (EWagonPartKind kind in kinds) text.Append(text.Length > 0 ? "·" : string.Empty).Append(KindName(kind));
            return text.ToString();
        }

        /// <summary>포탑 카드의 공격력·공속·사거리를 한 줄로 만든다.</summary>
        /// <param name="card">포탑·성 카드</param>
        /// <returns>예: "공격력 2 · 공속 1/초 · 사거리 16m"</returns>
        private static string TurretLine(TurretCardData card)
        {
            StatBlock block = card.TurretStats;
            return $"공격력 {block.GetBaseValue(EStatType.Attack):0.#} · 공속 {block.GetBaseValue(EStatType.AttackSpeed):0.#}/초 · 사거리 {block.GetBaseValue(EStatType.AttackRange):0}m";
        }

        /// <summary>부품 카드·설명 칸에 쓸 종류·스탯·이웃 보너스 여러 줄을 만든다.</summary>
        /// <param name="data">부품</param>
        /// <returns>설명 글</returns>
        public static string PartSummary(WagonPartData data)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder(TypeLine(data));
            switch (data.Kind)
            {
                case EWagonPartKind.Turret:
                    if (data is TurretCardData turret) text.Append($"\n{TurretLine(turret)}");
                    break;
                case EWagonPartKind.Castle:
                    text.Append("\n마차에 하나만");
                    if (data is TurretCardData castle) text.Append($"\n{TurretLine(castle)}");
                    break;
                case EWagonPartKind.Barracks:
                    if (data is BarracksCardData barracks) text.Append($"\n{barracks.UnitCooldown:0}초마다 병사 {barracks.SquadSize(1)}명 ({barracks.UnitLifetime:0}초간 싸움)");
                    break;
            }
            if (data.Kind != EWagonPartKind.Plank) text.Append($"\n부품 체력 {data.Hp:0}");
            foreach (EquipmentStat stat in data.Stats) text.Append($"\n{Line(stat)}");
            if (data.RoundGold > 0f) text.Append($"\n{GoldLine(data, 1d)}");
            foreach (NeighborBonus bonus in data.NeighborBonuses) text.Append($"\n{BonusLine(bonus)}");
            foreach (CardAbility ability in data.Abilities) text.Append($"\n{AbilityText.Line(ability, 1)}");
            return text.ToString();
        }

        /// <summary>스탯 한글 이름을 돌려준다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>이름, 표에 없으면 enum 이름</returns>
        private static string StatName(EStatType type)
        {
            return StatNames.TryGetValue(type, out string name) ? name : type.ToString();
        }

        /// <summary>합산 방식에 맞게 값을 +n / +n% / ×n으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>표시 문자열</returns>
        private static string FormatValue(EquipmentStat stat)
        {
            return stat.ModType switch
            {
                EStatModType.Flat when stat.Type == EStatType.CritChance || stat.Type == EStatType.KnockbackChance => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                EStatModType.Flat => $"{stat.Value:+0.##;-0.##;0}",
                EStatModType.PercentAdd => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                _ => $"×{1d + stat.Value:0.##}",
            };
        }
    }
}
