using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace Relics
{
    // 플레이어 스탯에 수정치 하나를 거는 효과 (값은 소수, 20% = 0.2)
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceAssembly: "Hoon")]   // asmdef 통합 전 데이터(asm: Hoon) 호환
    public class StatEffect : RelicEffect
    {
        private static readonly Dictionary<EStatType, string> statNames = new Dictionary<EStatType, string>
        {
            { EStatType.MaxMana, "최대 마나" }, { EStatType.ManaRegen, "자동 마나" }, { EStatType.ManaCostMultiplier, "마나 소모" },
            { EStatType.SpellPower, "주문력" }, { EStatType.Damage, "피해" }, { EStatType.CritChance, "크리티컬 확률" },
            { EStatType.CritDamage, "크리티컬 데미지" }, { EStatType.CooldownAcceleration, "쿨타임 가속" },
            { EStatType.WaterDamage, "물 데미지" }, { EStatType.FireDamage, "불 데미지" }, { EStatType.EarthDamage, "땅 데미지" },
            { EStatType.LightDamage, "빛 데미지" }, { EStatType.DarkDamage, "어둠 데미지" }, { EStatType.AllElementDamage, "전 속성 데미지" },
            { EStatType.GoldGain, "골드 획득" }, { EStatType.EssenceGain, "정수 획득" }, { EStatType.MoveSpeed, "이동 속도" },
            { EStatType.SkillSlotCount, "스킬 슬롯" }, { EStatType.PrismChance, "프리즘 대상 확률" }, { EStatType.TicketChance, "티켓 확률" },
        };   // 효과 문구에 쓰는 스탯 한글 이름
        private static readonly HashSet<EStatType> chanceStats = new HashSet<EStatType>
        {
            EStatType.CritChance, EStatType.PrismChance, EStatType.TicketChance,
        };   // 0~1 값이라 고정값을 %p로 보여 줄 스탯

        [SerializeField] private EStatType stat;
        [SerializeField] private EStatModType modType;
        [SerializeField] private double value;   // Flat은 그대로, PercentAdd·PercentMult는 소수 (0.2 = 20%)

        /// <summary>스탯·합산 방식·값으로 효과를 만든다.</summary>
        /// <param name="stat">바꿀 스탯</param>
        /// <param name="modType">합산 방식</param>
        /// <param name="value">수정 값</param>
        public StatEffect(EStatType stat, EStatModType modType, double value)
        {
            this.stat = stat;
            this.modType = modType;
            this.value = value;
        }

        /// <summary>스탯에 수정치를 건다.</summary>
        /// <param name="stats">플레이어 스탯</param>
        /// <param name="source">효과를 건 유물</param>
        public override void Apply(StatContainer stats, object source)
        {
            stats.AddModifier(stat, new StatModifier(value, modType, source));
        }

        /// <summary>합산 방식에 맞춰 "주문력 +20%" 같은 문구를 만든다.</summary>
        /// <returns>한 줄 효과 설명</returns>
        public override string Describe()
        {
            string name = statNames.TryGetValue(stat, out string korean) ? korean : stat.ToString();
            return modType switch
            {
                EStatModType.PercentAdd => $"{name} {Signed(value * 100d)}%",
                EStatModType.PercentMult => $"{name} ×{1d + value:0.##}",
                _ when chanceStats.Contains(stat) => $"{name} {Signed(value * 100d)}%p",
                _ => $"{name} {Signed(value)}",
            };
        }

        /// <summary>양수면 +를 붙인 숫자 문자열을 만든다.</summary>
        /// <param name="number">표시할 수</param>
        /// <returns>부호가 붙은 문자열</returns>
        private static string Signed(double number)
        {
            return number >= 0d ? $"+{number:0.##}" : $"{number:0.##}";
        }
    }
}
