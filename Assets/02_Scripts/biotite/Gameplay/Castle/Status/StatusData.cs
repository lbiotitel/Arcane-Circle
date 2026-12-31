using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 상태이상 한 종류의 정의: 이름·색, 지속·겹·대기 시간, 도트, 스탯 변화, 막는 동작, 함께 걸린 상태이상과의 조합
    [CreateAssetMenu(fileName = "Status_", menuName = "Castle/Status Data")]
    public class StatusData : ScriptableObject
    {
        [SerializeField] private EStatus type;
        [SerializeField] private string displayName;
        [SerializeField] private bool isBuff;                  // 이로운 것인지, 켜면 걸린 상태이상 가짓수로 세지 않는다
        [SerializeField] private Sprite icon;                  // 걸린 기물 머리 위에 띄울 그림
        [SerializeField] private ParticleSystem vfxPrefab;     // 걸려 있는 동안 기물과 병사에서 나올 파티클, 비우면 없음
        [SerializeField] private Color color = Color.white;   // 걸린 병사에게 입힐 색
        [SerializeField] private int colorPriority;           // 여러 개 걸렸을 때 그림을 놓고 색을 고를 순서, 클수록 먼저

        [SerializeField, Min(0.01f)] private float duration = 3f;   // 기본 지속 시간 (초)
        [SerializeField, Min(0)] private int maxStacks = 1;         // 최대 겹, 0이면 제한 없음
        [SerializeField] private EStatType stackStat;               // 거는 쪽 기물에 이 스탯이 있으면 최대 겹이 그 값까지 늘어남, None이면 그대로
        [SerializeField, Min(0f)] private float cooldown;           // 걸린 뒤 다시 걸릴 때까지 (초)

        [SerializeField] private bool isDamageOverTime;                      // 겹마다 초당 피해를 주는지
        [ShowIf(nameof(isDamageOverTime), true)]
        [SerializeField] private EDamageKind damageKind;                // 도트 피해의 종류 (연출·통계용)
        [ShowIf(nameof(isDamageOverTime), true)]
        [SerializeField, Min(0f)] private double dotDamage;             // 1겹이 1초마다 주는 피해, 체력 비례면 최대 체력에 곱할 비율
        [ShowIf(nameof(isDamageOverTime), true)]
        [SerializeField] private bool isHpRatio;                        // 도트 피해가 걸린 병사의 최대 체력에 비례하는지
        [ShowIf(nameof(isDamageOverTime), true)]
        [SerializeField] private EStatType takenStat;                   // 받는 도트 피해에 곱할 스탯, None이면 곱하지 않음
        [SerializeField] private List<StatModifier> modifiers = new List<StatModifier>();   // 걸린 동안 바꿀 스탯, 값은 겹마다 곱한다
        [SerializeField] private EStatusFlag flags;                      // 막거나 바꾸는 동작

        [SerializeField] private bool hasCombo;                       // 함께 걸린 상태이상이 있으면 받는 피해를 더 곱할지
        [SerializeField] private EStatus comboWith;
        [SerializeField, Min(0f)] private float comboDamageRate = 1f;

        public EStatus Type => type;
        public string DisplayName => displayName;
        public bool IsBuff => isBuff;
        public Sprite Icon => icon;
        public ParticleSystem VfxPrefab => vfxPrefab;
        public Color Color => color;
        public int ColorPriority => colorPriority;
        public float Duration => duration;
        public int MaxStacks => maxStacks;
        public EStatType StackStat => stackStat;
        public float Cooldown => cooldown;
        public bool IsDamageOverTime => isDamageOverTime;
        public EDamageKind DamageKind => damageKind;
        public IReadOnlyList<StatModifier> Modifiers => modifiers;
        public EStatusFlag Flags => flags;
        public bool HasCombo => hasCombo;
        public EStatus ComboWith => comboWith;
        public float ComboDamageRate => comboDamageRate;

        /// <summary>받는 쪽 스탯으로 1겹이 1초마다 주는 도트 피해를 구한다.</summary>
        /// <param name="stats">피해를 받는 쪽 스탯</param>
        /// <returns>피해</returns>
        public double GetDotDamage(StatContainer stats)
        {
            double damage = isHpRatio ? stats.GetValue(EStatType.MaxHp) * dotDamage : dotDamage;
            return takenStat == EStatType.None ? damage : damage * stats.GetValue(takenStat);
        }

        /// <summary>도트 피해를 문구로 쓴다.</summary>
        /// <param name="scale">건 기물의 수치 배율</param>
        /// <returns>예: "1초마다 최대 체력의 3%", "1초마다 쌓인 수 × 2 피해"</returns>
        public string DescribeDot(double scale)
        {
            if (isHpRatio) return $"1초마다 최대 체력의 {dotDamage * scale * 100d:0.#}%";
            return $"1초마다 {(maxStacks == 1 ? string.Empty : "쌓인 수 × ")}{dotDamage * scale:0.#} 피해";
        }

        /// <summary>정의를 문구로 쓴다 (도트 피해는 DescribeDot이 쓴다).</summary>
        /// <param name="seconds">지속 시간 (초)</param>
        /// <returns>예: "능력을 못 씀, 3초"</returns>
        public string Describe(float seconds)
        {
            List<string> parts = new List<string>();
            if ((flags & EStatusFlag.StopsAction) != 0) parts.Add("행동을 멈춤");
            if ((flags & EStatusFlag.BlocksAbility) != 0) parts.Add("능력을 못 씀");
            if ((flags & EStatusFlag.Misses) != 0) parts.Add("공격이 빗나감");
            if ((flags & EStatusFlag.Targeted) != 0) parts.Add("우리 포탑이 먼저 노림");
            if ((flags & EStatusFlag.Invincible) != 0) parts.Add("피해를 받지 않음");
            if ((flags & EStatusFlag.SwitchesSide) != 0) parts.Add("자기편을 공격");
            if ((flags & EStatusFlag.StopsMove) != 0) parts.Add("움직이지 못함");
            if ((flags & EStatusFlag.RunsAway) != 0) parts.Add("자기 성 쪽으로 도망침");
            if ((flags & EStatusFlag.Lured) != 0) parts.Add("상대 성 쪽으로 걸어감");
            foreach (StatModifier stat in modifiers)
                if (stat.Type != EStatType.ActionSpeed || (flags & EStatusFlag.StopsAction) == 0) parts.Add(DescribeStat(stat));
            if (hasCombo) parts.Add($"{StatusFactory.Get(comboWith).DisplayName} 상태면 받는 피해 ×{comboDamageRate:0.#}");
            parts.Add(seconds >= 999f ? "대결 끝까지" : $"{seconds:0.#}초");
            return string.Join(", ", parts);
        }

        /// <summary>스탯 변화 한 줄을 문구로 쓴다.</summary>
        /// <param name="stat">스탯 변화</param>
        /// <returns>예: "받는 피해 +20%"</returns>
        private string DescribeStat(StatModifier stat)
        {
            if (stat.Type == EStatType.DamageShare) return $"건 쪽 성이 받는 피해의 {stat.Value * 100d:0}%를 같이 받음";
            string text = $"{EquipmentText.StatName(stat.Type)} {stat.Value * 100d:+0;-0}%";
            return maxStacks > 1 ? $"겹마다 {text} (최대 {maxStacks}겹)" : text;
        }
    }
}
