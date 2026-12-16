using System.Collections.Generic;
using System.Text;
using Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 마차 기물 툴팁, 이름·레벨과 레벨·강화·이웃 보너스가 모두 걸린 지금 스탯을 그린다
    public class PartTooltipUI : TooltipUI
    {
        private const string LABEL_COLOR = "#A8A8B8";   // 스탯 이름 색

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text statText;

        [SerializeField] private Image frame;           // 등급 색 테두리
        [SerializeField] private KeywordPanel keywords;   // 아이콘 설명
        [SerializeField] private PieceShapeView shapeView;   // 놓인 방향 그대로의 칸 모양

        private readonly List<EquipmentStat> wagonStats = new List<EquipmentStat>();   // 기물이 마차에 주는 스탯

        /// <summary>기물 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="layout">기물이 놓인 마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="wagon">전투 스탯을 읽을 마차 모형</param>
        public void OpenUI(WagonLayout layout, PlacedPart part, RunnerWagon wagon)
        {
            WagonStatApplier.CollectWagonStats(layout, part, wagonStats);
            WagonPartData data = part.Data;
            bool plank = data.Kind == EWagonPartKind.Plank;
            nameText.text = data.DisplayName;
            nameText.color = frame.color = data.Kind == EWagonPartKind.Castle ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);
            shapeView.Show(data, part.Rotation);
            levelText.gameObject.SetActive(!plank);
            levelText.text = $"레벨 {part.Level}/{WagonLayout.MAX_LEVEL}{(part.IsLocked ? " · 합체 잠금" : string.Empty)}";
            typeText.text = EquipmentText.TypeLine(data);
            statText.text = KeywordText.WithIcons(StatLines(part, wagon.GetCombatStats(part), wagonStats));
            keywords.Show(statText.text, PartTooltipText.Statuses(data, part.Level));
            statText.gameObject.SetActive(statText.text.Length > 0);
            Place();
        }

        /// <summary>전투 스탯과 기물 능력, 마차에 주는 스탯 줄을 만든다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="combat">전투 스탯, 없으면 null</param>
        /// <param name="wagonStats">마차에 주는 스탯</param>
        /// <returns>표시 문구, 보일 것이 없으면 빈 글</returns>
        private static string StatLines(PlacedPart part, StatContainer combat, IReadOnlyList<EquipmentStat> wagonStats)
        {
            StringBuilder text = new StringBuilder();
            if (part.Data.Kind != EWagonPartKind.Plank) AddRow(text, KeywordText.Icon("hp"), $"{part.MaxHp:0.#}");
            if (part.Thorns > 0d) AddRow(text, KeywordText.Icon("thorns"), $"{part.Thorns:0.#}");
            if (combat != null)
            {
                BarracksPieceData barracks = part.Data as BarracksPieceData;
                if (barracks != null) AddRow(text, "병사", $"{barracks.SquadSize(part.EffectiveLevel)}명 · {barracks.UnitCooldown:0.#}초마다");
                float energy = barracks != null ? barracks.EnergyCost : part.Data is TurretPieceData turret ? turret.EnergyCost : 0f;
                if (energy > 0f) AddRow(text, KeywordText.Icon("energy"), $"{energy * (barracks != null ? 1d : combat.GetValue(EStatType.EnergyCost)):0.##}");
                AddRow(text, KeywordText.Icon("attack"), $"{combat.GetValue(EStatType.Attack):0.##}");
                AddRow(text, "피해 배율", $"×{combat.GetValue(EStatType.Damage):0.##}");
                AddRow(text, KeywordText.Icon("speed"), $"{combat.GetValue(EStatType.AttackSpeed):0.##}");
                AddRow(text, KeywordText.Icon("crit"), $"{combat.GetValue(EStatType.CritChance) * 100d:0.#}%  ×{combat.GetValue(EStatType.CritDamage):0.##}");
                AddRow(text, KeywordText.Icon("range"), $"{(barracks != null ? barracks.UnitRange : combat.GetValue(EStatType.AttackRange)):0.#}m");
                AddRow(text, "넉백 확률", $"{combat.GetValue(EStatType.KnockbackChance) * 100d:0.#}%");
            }
            if (part.Data.RoundGold > 0f) text.Append($"\n{EquipmentText.GoldLine(part.Data, part.LevelScale)}");
            foreach (PieceRule rule in part.Data.Rules) text.Append($"\n{rule.Header()}: {rule.Describe(part.LevelScale)}");
            foreach (PieceAbility ability in part.Data.Abilities) text.Append($"\n{AbilityText.Line(ability, part.Level)}");
            if (wagonStats.Count == 0) return text.ToString();
            if (text.Length > 0) text.Append('\n');
            text.Append($"<color={LABEL_COLOR}>마차에 주는 효과</color>");
            foreach (EquipmentStat stat in MergeSame(wagonStats)) text.Append($"\n{EquipmentText.Line(stat)}");
            return text.ToString();
        }

        /// <summary>스탯 한 줄을 이름과 값으로 덧붙인다.</summary>
        /// <param name="text">덧붙일 글</param>
        /// <param name="label">스탯 이름이나 아이콘</param>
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
