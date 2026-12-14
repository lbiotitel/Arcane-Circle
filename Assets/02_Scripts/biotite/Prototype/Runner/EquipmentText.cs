using System;
using System.Collections.Generic;
using System.Linq;
using Stats;

namespace Prototype.Runner
{
    // 장비 칸·스탯을 한글 문구로 바꾼다
    public static class EquipmentText
    {
        private const string UP_COLOR = "#5CD65C";     // 오르는 스탯
        private const string DOWN_COLOR = "#E05050";   // 내리는 스탯
        private const string SAME_COLOR = "#999999";   // 그대로인 스탯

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
        };

        /// <summary>장비 스탯을 한 줄씩 쓴다.</summary>
        /// <param name="data">장비</param>
        /// <returns>스탯 줄들</returns>
        public static string Stats(EquipmentData data)
        {
            return string.Join("\n", data.Stats.Select(s => $"{StatName(s.Type)} {FormatValue(s)}"));
        }

        /// <summary>새 장비 스탯마다 지금 장비 대비 증감을 붙이고, 지금 장비에만 있는 스탯은 감소로 쓴다.</summary>
        /// <param name="next">새 장비</param>
        /// <param name="current">지금 끼운 장비, 비었으면 null</param>
        /// <returns>비교 줄들</returns>
        public static string Compare(EquipmentData next, EquipmentData current)
        {
            List<string> lines = new List<string>();
            foreach ((EStatType type, EStatModType modType) in Keys(next))
            {
                double value = Sum(next, type, modType);
                lines.Add($"{StatName(type)} {FormatValue(new EquipmentStat(type, modType, value))}  {Delta(modType, value - Sum(current, type, modType))}");
            }
            if (current == null) return string.Join("\n", lines);
            foreach ((EStatType type, EStatModType modType) in Keys(current))
            {
                if (Sum(next, type, modType) == 0d) lines.Add($"{StatName(type)}  {Delta(modType, -Sum(current, type, modType))}");
            }
            return string.Join("\n", lines);
        }

        /// <summary>장비 칸 한글 이름을 돌려준다.</summary>
        /// <param name="slot">장비 칸</param>
        /// <returns>이름</returns>
        public static string SlotName(EEquipSlot slot)
        {
            return slot switch
            {
                EEquipSlot.Wheel => "바퀴",
                EEquipSlot.Cover => "덮개",
                EEquipSlot.Engine => "엔진",
                EEquipSlot.Frame => "차체",
                _ => "짐칸",
            };
        }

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
                EWagonPartKind.Spell => "마법",
                _ => "짐칸",
            };
        }

        /// <summary>카드 종류(성·건물·유닛·마법) 이름을 돌려준다.</summary>
        /// <param name="kind">부품 종류</param>
        /// <returns>카드 종류 이름</returns>
        public static string CardTypeName(EWagonPartKind kind)
        {
            return kind switch
            {
                EWagonPartKind.Castle => "성",
                EWagonPartKind.Barracks => "유닛",
                EWagonPartKind.Spell => "마법",
                _ => "건물",
            };
        }

        /// <summary>거래처 이름을 돌려준다.</summary>
        /// <param name="faction">거래처</param>
        /// <returns>이름</returns>
        public static string FactionName(EFaction faction)
        {
            return faction switch
            {
                EFaction.Orc => "오크",
                EFaction.Elf => "엘프",
                EFaction.Demon => "데몬",
                EFaction.Dwarf => "드워프",
                EFaction.Kingdom => "왕국",
                EFaction.Pirate => "해적",
                EFaction.Undead => "언데드",
                _ => "공용",
            };
        }

        /// <summary>이웃 보너스 한 줄을 범위·대상·성장 여부까지 넣어 쓴다.</summary>
        /// <param name="bonus">이웃 보너스</param>
        /// <returns>예: "주변 8칸 포탑마다 공격력 +10% (100m마다 누적)"</returns>
        public static string BonusLine(NeighborBonus bonus)
        {
            string area = bonus.Area switch
            {
                ENeighborArea.Around => "주변 8칸",
                ENeighborArea.Row => "같은 줄",
                ENeighborArea.Front => "앞쪽 열",
                _ => "맞닿은",
            };
            string growing = bonus.Growing ? " (100m마다 누적)" : string.Empty;
            return $"{area} {KindName(bonus.TargetKind)}마다 {Line(bonus.Stat)}{growing}";
        }

        /// <summary>종류 이름들을 쉼표로 잇는다.</summary>
        /// <param name="kinds">종류 목록</param>
        /// <returns>예: "포탑, 막사"</returns>
        private static string KindNames(System.Collections.Generic.IReadOnlyList<EWagonPartKind> kinds)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            foreach (EWagonPartKind kind in kinds) text.Append(text.Length > 0 ? ", " : string.Empty).Append(KindName(kind));
            return text.ToString();
        }

        /// <summary>부품 카드·설명 칸에 쓸 종류·스탯·이웃 보너스 여러 줄을 만든다.</summary>
        /// <param name="data">부품</param>
        /// <returns>설명 글</returns>
        public static string PartSummary(WagonPartData data)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder($"{FactionName(data.Faction)} · {CardTypeName(data.Kind)}");
            if (data.Kind != EWagonPartKind.Spell && CardTypeName(data.Kind) == "건물") text.Append($" ({KindName(data.Kind)})");
            switch (data.Kind)
            {
                case EWagonPartKind.Turret:
                    text.Append("\n스스로 쏨");
                    break;
                case EWagonPartKind.Castle:
                    text.Append("\n마부 자리 전용");
                    if (data.CastleAttack != null) text.Append($" · 평타: {data.CastleAttack.DisplayName}");
                    break;
                case EWagonPartKind.Barracks:
                    text.Append($"\n{data.UnitCooldown:0}초마다 호위병 ({data.UnitLifetime:0}초간 싸움, 최대 1+레벨)");
                    break;
                case EWagonPartKind.Spell:
                    text.Append(data.SpellTargets.Count == 0 ? "\n대상: 놓인 부품 하나" : $"\n대상: {KindNames(data.SpellTargets)}");
                    if (data.BonusScale > 0d) text.Append($"\n이웃 보너스 ×{1d + data.BonusScale:0.##}");
                    break;
            }
            foreach (EquipmentStat stat in data.Stats) text.Append($"\n{Line(stat)}");
            foreach (NeighborBonus bonus in data.NeighborBonuses) text.Append($"\n{BonusLine(bonus)}");
            return text.ToString();
        }

        /// <summary>스탯 한글 이름을 돌려준다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>이름, 표에 없으면 enum 이름</returns>
        private static string StatName(EStatType type)
        {
            return StatNames.TryGetValue(type, out string name) ? name : type.ToString();
        }

        /// <summary>장비가 가진 스탯 종류·합산 방식을 겹치지 않게 순서대로 돌려준다.</summary>
        /// <param name="data">장비</param>
        /// <returns>스탯 키들</returns>
        private static IEnumerable<(EStatType type, EStatModType modType)> Keys(EquipmentData data)
        {
            return data.Stats.Select(s => (s.Type, s.ModType)).Distinct();
        }

        /// <summary>장비에서 같은 스탯·합산 방식 값을 더한다.</summary>
        /// <param name="data">장비, 없으면 0</param>
        /// <param name="type">스탯</param>
        /// <param name="modType">합산 방식</param>
        /// <returns>합한 값</returns>
        private static double Sum(EquipmentData data, EStatType type, EStatModType modType)
        {
            return data == null ? 0d : data.Stats.Where(s => s.Type == type && s.ModType == modType).Sum(s => s.Value);
        }

        /// <summary>증감을 색 있는 ▲/▼ 문구로 쓴다 (같으면 =).</summary>
        /// <param name="modType">합산 방식</param>
        /// <param name="diff">새 장비 - 지금 장비</param>
        /// <returns>표시 문자열</returns>
        private static string Delta(EStatModType modType, double diff)
        {
            if (Math.Abs(diff) < 0.0001d) return $"<color={SAME_COLOR}>=</color>";
            string amount = modType == EStatModType.Flat ? $"{Math.Abs(diff):0.##}" : $"{Math.Abs(diff) * 100d:0.#}%";
            return diff > 0d ? $"<color={UP_COLOR}>▲{amount}</color>" : $"<color={DOWN_COLOR}>▼{amount}</color>";
        }

        /// <summary>합산 방식에 맞게 값을 +n / +n% / ×n으로 쓴다.</summary>
        /// <param name="stat">스탯 한 줄</param>
        /// <returns>표시 문자열</returns>
        private static string FormatValue(EquipmentStat stat)
        {
            return stat.ModType switch
            {
                EStatModType.Flat => $"+{stat.Value:0.##}",
                EStatModType.PercentAdd => $"+{stat.Value * 100d:0.#}%",
                _ => $"×{1d + stat.Value:0.##}",
            };
        }
    }
}
