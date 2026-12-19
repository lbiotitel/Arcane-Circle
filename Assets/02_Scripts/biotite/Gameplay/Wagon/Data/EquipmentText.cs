using System.Collections.Generic;
using RunSystem;
using Stats;

namespace WagonSystem
{
    // 기물 스탯·종류·종족을 한글 문구로 바꾼다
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
            { EStatType.KnockbackResist, "넉백 저항" },
            { EStatType.MaxEnergy, "최대 행동력" },
            { EStatType.EnergyRegen, "초당 행동력 회복" },
            { EStatType.EnergyCost, "행동력 소모" },
            { EStatType.Thorns, "가시" },
            { EStatType.BlastDamage, "폭발 피해" },
            { EStatType.Evasion, "회피" },
            { EStatType.ActionSpeed, "속도" },
            { EStatType.DamageDealt, "주는 피해" },
            { EStatType.DamageTaken, "받는 피해" },
            { EStatType.HealTaken, "받는 회복" },
            { EStatType.PoisonTaken, "받는 독 피해" },
            { EStatType.CritTaken, "노리는 포탑 크리티컬 확률" },
            { EStatType.DamageShare, "피해 나눠 받기" },
        };

        /// <summary>스탯 한 줄을 "이름 값"으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>문구</returns>
        public static string Line(StatModifier stat)
        {
            return $"{StatName(stat.Type)} {FormatValue(stat)}";
        }

        /// <summary>마차 기물 종류 한글 이름을 돌려준다.</summary>
        /// <param name="kind">기물 종류</param>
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
                EWagonPartKind.Barracks => "막사",
                _ => "짐칸",
            };
        }

        /// <summary>기물 종류(타워·건물·유닛) 이름을 돌려준다.</summary>
        /// <param name="data">기물</param>
        /// <returns>기물 종류 이름</returns>
        public static string PieceTypeName(WagonPartData data)
        {
            if (data.IsTower) return "타워";
            return data.Kind == EWagonPartKind.Barracks ? "유닛" : "건물";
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
                ENeighborArea.Around => "주변 8칸",
                ENeighborArea.Row => "같은 줄",
                ENeighborArea.Front => "앞쪽",
                ENeighborArea.All => "모든",
                ENeighborArea.OnTop => "위에 놓인",
                _ => "맞닿은",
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

        /// <summary>포탑은 노리는 상대, 막사는 병사가 지상인지 공중인지 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "공성 ", 나눌 것이 없으면 빈 글</returns>
        private static string RoleName(WagonPartData data)
        {
            return data switch
            {
                TurretPieceData { Role: ETurretRole.Siege } => "공성 ",
                TurretPieceData { Role: ETurretRole.AntiUnit } => "대인 ",
                BarracksPieceData { UnitMove: EUnitMove.Ground } => "지상 ",
                BarracksPieceData => "공중 ",
                _ => string.Empty,
            };
        }

        /// <summary>기물 종류 이름을 쓴다 (타워는 종족 이름을, 포탑·막사는 역할을 앞에 쓴다).</summary>
        /// <param name="data">기물</param>
        /// <returns>예: "공성 포탑", "지상 막사", "오크 · 타워"</returns>
        public static string TypeName(WagonPartData data)
        {
            return data.IsTower ? $"{FactionName(data.Faction)} · 타워" : RoleName(data) + KindName(data.Kind);
        }

        /// <summary>종류·태그 한 줄을 만든다 (타워만 종족 이름을 앞에 쓴다).</summary>
        /// <param name="data">기물</param>
        /// <returns>한 줄 문구</returns>
        public static string TypeLine(WagonPartData data)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder(TypeName(data));
            foreach (EPieceTag tag in data.Tags) text.Append($" #{TagName(tag)}");
            return text.ToString();
        }

        /// <summary>매 판 얻는 골드 한 줄을 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="scale">수치 배율</param>
        /// <returns>한 줄 문구</returns>
        public static string GoldLine(WagonPartData data, double scale)
        {
            return $"{(data.GoldEvery > 1 ? $"{data.GoldEvery}판마다" : "매 판")} 골드 +{data.RoundGold * scale:0}{(data.GoldNeedsIntact ? " (부서지면 못 받음)" : string.Empty)}";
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

        /// <summary>포탑 기물의 공격력·공속·사거리를 한 줄로 만든다.</summary>
        /// <param name="piece">포탑 기물</param>
        /// <returns>예: "공격력 2 · 공속 1/초 · 사거리 16m"</returns>
        private static string TurretLine(TurretPieceData piece)
        {
            StatBlock block = piece.TurretStats;
            return $"공격력 {block.GetBaseValue(EStatType.Attack):0.#} · 공속 {block.GetBaseValue(EStatType.AttackSpeed):0.#}/초 · 사거리 {block.GetBaseValue(EStatType.AttackRange):0}m";
        }

        /// <summary>기물·설명 칸에 쓸 종류·스탯·이웃 보너스 여러 줄을 만든다.</summary>
        /// <param name="data">기물</param>
        /// <returns>설명 글</returns>
        public static string PartSummary(WagonPartData data)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder(TypeLine(data));
            switch (data.Kind)
            {
                case EWagonPartKind.Turret:
                    if (data is TurretPieceData turret) text.Append($"\n{TurretLine(turret)}");
                    break;
                case EWagonPartKind.Barracks:
                    if (data is BarracksPieceData barracks && barracks.CallsSquads) text.Append($"\n{barracks.UnitCooldown:0}초마다 병사 {barracks.SquadSize}명 ({barracks.UnitLifetime:0}초간 싸움)");
                    break;
            }
            if (data.Kind != EWagonPartKind.Plank) text.Append($"\n기물 체력 {data.Hp:0}");
            foreach (StatModifier stat in data.Stats) text.Append($"\n{Line(stat)}");
            if (data.RoundGold > 0f) text.Append($"\n{GoldLine(data, 1d)}");
            foreach (PieceRule rule in data.Rules) foreach (PieceEffect effect in rule.Effects) text.Append($"\n{rule.Header()}: {rule.Describe(effect, 1d)}");
            foreach (PieceAbility ability in data.Abilities) if (!ability.IsAction) text.Append($"\n{AbilityText.Line(ability, data)}");
            return text.ToString();
        }

        /// <summary>스탯 한글 이름을 돌려준다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>이름, 표에 없으면 enum 이름</returns>
        public static string StatName(EStatType type)
        {
            return StatNames.TryGetValue(type, out string name) ? name : type.ToString();
        }

        /// <summary>합산 방식에 맞게 값을 +n / +n% / ×n으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>표시 문자열</returns>
        private static string FormatValue(StatModifier stat)
        {
            return stat.ModType switch
            {
                EStatModType.Flat when stat.Type == EStatType.Evasion || stat.Type == EStatType.CritChance || stat.Type == EStatType.KnockbackChance || stat.Type == EStatType.KnockbackResist => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                EStatModType.Flat => $"{stat.Value:+0.##;-0.##;0}",
                EStatModType.PercentAdd => $"{stat.Value * 100d:+0.#;-0.#;0}%",
                _ => $"×{1d + stat.Value:0.##}",
            };
        }
    }
}
