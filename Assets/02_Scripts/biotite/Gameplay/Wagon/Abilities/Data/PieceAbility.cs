using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 기물 능력 하나: 어느 편·범위의 사건이 몇 번 일어날 때마다, 조건이 맞으면, 어느 기물에 무슨 효과들을 줄지
    [Serializable]
    public class PieceAbility
    {
        [SerializeField] private ETrigger trigger;
        [SerializeField] private ETriggerSide triggerSide;
        [SerializeField] private ENeighborArea triggerArea = ENeighborArea.Self;   // 우리 편 사건 중 반응할 범위
        [SerializeField] private List<EWagonPartKind> triggerKinds = new List<EWagonPartKind>();   // 사건을 일으킬 기물 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> triggerTags = new List<EPieceTag>();              // 사건을 일으킬 기물 태그, 비우면 전부
        [SerializeField] private bool filtersStatus;   // 아래 상태이상일 때만 셀지 (건 상태이상이나 대상에 걸린 것)
        [SerializeField] private EStatus triggerStatus;

        [SerializeField, Min(0.1f)] private float every = 1f;   // 몇 번째 사건마다 발동할지 (시간·행동력·보호막은 양)
        [SerializeField, Min(0)] private int maxTimes;          // 대결마다 발동할 수 있는 횟수, 0이면 제한 없음
        [SerializeField] private bool timesPerPart;             // 횟수 제한을 사건을 일으킨 기물마다 따로 셀지
        [SerializeField] private AbilityCondition condition;
        [SerializeField, Min(0f)] private float delay;          // 조건이 맞고 효과가 나올 때까지 (초)

        [SerializeField] private ENeighborArea targetArea = ENeighborArea.Self;
        [SerializeField] private List<EWagonPartKind> targetKinds = new List<EWagonPartKind>();   // 효과를 받을 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> targetTags = new List<EPieceTag>();              // 효과를 받을 태그, 비우면 전부
        [SerializeField] private bool targetsOne;                                                 // 그중 무작위 하나만 받을지
        [SerializeField] private bool targetsSource;                                              // 사건을 일으킨 그 기물만 받을지
        [SerializeField] private bool countsAmount;                                               // 체력 손실·회복·흡혈을 횟수가 아니라 양으로 셀지

        [SerializeReference] private List<AbilityEffect> effects = new List<AbilityEffect>();

        public ETrigger Trigger => trigger;
        public ETriggerSide TriggerSide => triggerSide;
        public ENeighborArea TriggerArea => triggerArea;
        public IReadOnlyList<EWagonPartKind> TriggerKinds => triggerKinds;
        public IReadOnlyList<EPieceTag> TriggerTags => triggerTags;
        public bool FiltersStatus => filtersStatus;
        public EStatus TriggerStatus => triggerStatus;
        public int MaxTimes => maxTimes;
        public bool TimesPerPart => timesPerPart;
        public AbilityCondition Condition => condition;
        public float Delay => delay;
        public ENeighborArea TargetArea => targetArea;
        public IReadOnlyList<EWagonPartKind> TargetKinds => targetKinds;
        public IReadOnlyList<EPieceTag> TargetTags => targetTags;
        public bool TargetsOne => targetsOne;
        public bool TargetsSource => targetsSource;
        public IReadOnlyList<AbilityEffect> Effects => effects;
        public bool CountsAmount => trigger == ETrigger.Timer || trigger == ETrigger.EnergySpent || trigger == ETrigger.EnergyFull || trigger == ETrigger.Shielded || trigger == ETrigger.DamageShared || countsAmount;   // 횟수가 아니라 양을 세는지

        /// <summary>인스펙터에서 새 능력을 더할 때 쓰는 기본값으로 만든다.</summary>
        public PieceAbility()
        {
        }

        /// <summary>조건과 효과를 정해 만든다.</summary>
        /// <param name="trigger">반응할 사건</param>
        /// <param name="side">반응할 편</param>
        /// <param name="triggerArea">우리 편 사건 중 반응할 범위</param>
        /// <param name="every">몇 번째 사건마다 발동할지</param>
        /// <param name="targetArea">효과를 받을 범위</param>
        /// <param name="effect">효과</param>
        /// <param name="maxTimes">대결마다 발동할 수 있는 횟수, 0이면 제한 없음</param>
        public PieceAbility(ETrigger trigger, ETriggerSide side, ENeighborArea triggerArea, float every, ENeighborArea targetArea, AbilityEffect effect, int maxTimes = 0)
        {
            this.trigger = trigger;
            triggerSide = side;
            this.triggerArea = triggerArea;
            this.every = every;
            this.targetArea = targetArea;
            effects.Add(effect);
            this.maxTimes = maxTimes;
        }

        public float Every => CountsAmount ? every : Mathf.Max(1f, every);   // 발동에 필요한 사건 수나 양 (횟수면 1 이상)
    }
}
