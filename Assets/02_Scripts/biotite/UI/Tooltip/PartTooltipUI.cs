using System.Collections.Generic;
using System.Text;
using Stats;
using TMPro;
using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 마차 부품 툴팁, 이름·레벨·걸린 마법과 레벨·마법·이웃 보너스가 모두 걸린 지금 스탯을 그린다
    public class PartTooltipUI : TooltipUI
    {
        private const string SPELL_COLOR = "#C9A3FF";   // 걸린 마법 이름 색
        private const string LABEL_COLOR = "#A8A8B8";   // 스탯 이름 색

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text spellText;
        [SerializeField] private TMP_Text statText;

        private readonly List<EquipmentStat> wagonStats = new List<EquipmentStat>();   // 부품이 마차에 주는 스탯

        /// <summary>부품 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="layout">부품이 놓인 마차 조립 모델</param>
        /// <param name="part">놓인 부품</param>
        /// <param name="wagon">전투 스탯을 읽을 마차 모형</param>
        public void OpenUI(WagonLayout layout, PlacedPart part, RunnerWagon wagon)
        {
            WagonStatApplier.CollectWagonStats(layout, part, wagonStats);
            WagonPartData data = part.Data;
            bool plank = data.Kind == EWagonPartKind.Plank;
            nameText.text = data.DisplayName;
            levelText.gameObject.SetActive(!plank);
            levelText.text = $"레벨 {part.Level}/{WagonLayout.MAX_LEVEL}";
            typeText.text = $"{EquipmentText.FactionName(data.Faction)} · {EquipmentText.KindName(data.Kind)}";
            spellText.gameObject.SetActive(!plank);
            spellText.text = SpellLines(part.Enchant);
            statText.text = StatLines(part, wagon.GetCombatStats(part), wagonStats);
            statText.gameObject.SetActive(statText.text.Length > 0);
            Place();
        }

        /// <summary>걸린 마법 이름과 효과 줄을 만든다.</summary>
        /// <param name="spell">걸린 마법, 없으면 null</param>
        /// <returns>표시 문구</returns>
        private static string SpellLines(SpellCardData spell)
        {
            if (spell == null) return "걸린 마법 없음";
            StringBuilder text = new StringBuilder($"<color={SPELL_COLOR}>마법 · {spell.DisplayName}</color>");
            foreach (EquipmentStat stat in spell.Stats) text.Append($"\n{EquipmentText.Line(stat)}");
            if (spell.BonusScale > 0d) text.Append($"\n이웃 보너스 ×{1d + spell.BonusScale:0.##}");
            return text.ToString();
        }

        /// <summary>전투 스탯과 마차에 주는 스탯 줄을 만든다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <param name="wagonStats">마차에 주는 스탯</param>
        /// <returns>표시 문구, 보일 것이 없으면 빈 글</returns>
        private static string StatLines(PlacedPart part, StatContainer combat, IReadOnlyList<EquipmentStat> wagonStats)
        {
            StringBuilder text = new StringBuilder();
            if (part.Data.Kind != EWagonPartKind.Plank) AddRow(text, "부품 체력", $"{part.MaxHp:0.#}");
            if (combat != null)
            {
                BarracksCardData barracks = part.Data as BarracksCardData;
                if (barracks != null) AddRow(text, "병사", $"{barracks.SquadSize(part.Level)}명 · {barracks.UnitCooldown:0.#}초마다");
                AddRow(text, "공격력", $"{combat.GetValue(EStatType.Attack):0.##}");
                AddRow(text, "피해 배율", $"×{combat.GetValue(EStatType.Damage):0.##}");
                AddRow(text, "공격 속도", $"초당 {combat.GetValue(EStatType.AttackSpeed):0.##}회");
                AddRow(text, "크리티컬 확률", $"{combat.GetValue(EStatType.CritChance) * 100d:0.#}%");
                AddRow(text, "크리티컬 데미지", $"×{combat.GetValue(EStatType.CritDamage):0.##}");
                AddRow(text, "사거리", $"{(barracks != null ? barracks.UnitRange : combat.GetValue(EStatType.AttackRange)):0.#}m");
                AddRow(text, "넉백 확률", $"{combat.GetValue(EStatType.KnockbackChance) * 100d:0.#}%");
            }
            if (wagonStats.Count == 0) return text.ToString();
            if (text.Length > 0) text.Append('\n');
            text.Append($"<color={LABEL_COLOR}>마차에 주는 효과</color>");
            foreach (EquipmentStat stat in MergeSame(wagonStats)) text.Append($"\n{EquipmentText.Line(stat)}");
            return text.ToString();
        }

        /// <summary>스탯 한 줄을 이름과 값으로 덧붙인다.</summary>
        /// <param name="text">덧붙일 글</param>
        /// <param name="label">스탯 이름</param>
        /// <param name="value">값</param>
        private static void AddRow(StringBuilder text, string label, string value)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append($"<color={LABEL_COLOR}>{label}</color>  {value}");
        }

        /// <summary>더하는 방식이 같은 스탯은 한 줄로 합친다 (곱하는 스탯은 그대로 둔다).</summary>
        /// <param name="stats">스탯 목록</param>
        /// <returns>합친 목록</returns>
        private static List<EquipmentStat> MergeSame(IReadOnlyList<EquipmentStat> stats)
        {
            List<EquipmentStat> merged = new List<EquipmentStat>();
            foreach (EquipmentStat stat in stats)
            {
                int index = stat.ModType == EStatModType.PercentMult ? -1 : merged.FindIndex(other => other.Type == stat.Type && other.ModType == stat.ModType);
                if (index < 0) merged.Add(stat);
                else merged[index] = new EquipmentStat(stat.Type, stat.ModType, merged[index].Value + stat.Value);
            }
            return merged;
        }
    }
}
