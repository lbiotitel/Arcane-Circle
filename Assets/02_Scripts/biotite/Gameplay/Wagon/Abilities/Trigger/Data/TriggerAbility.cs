using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace WagonSystem
{
    // 사건이 일어나면 발동하는 기물 능력(트리거) 하나: 어느 편·범위의 사건이 몇 번 일어날 때마다, 조건이 맞으면, 어느 기물에 무슨 효과들을 줄지
    [Serializable]
    public class TriggerAbility
    {
        [SerializeField] private ETrigger trigger;   // 반응할 대결 사건 (발사·명중·파괴·시간 등)
        [SerializeField] private ETriggerSide triggerSide;   // 누구의 사건에 반응할지 (우리·적·둘 다)
        [SerializeField] private ENeighborArea triggerArea = ENeighborArea.Self;   // 우리 편 사건 중 반응할 범위
        [SerializeField] private List<EWagonPartKind> triggerKinds = new List<EWagonPartKind>();   // 사건을 일으킬 기물 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> triggerTags = new List<EPieceTag>();              // 사건을 일으킬 기물 태그, 비우면 전부
        [SerializeField, FormerlySerializedAs("filtersStatus")] private bool isStatusFiltered;   // 아래 상태이상일 때만 셀지 (건 상태이상이나 대상에 걸린 것)
        [ShowIf(nameof(isStatusFiltered), true)]
        [SerializeField] private EStatus triggerStatus;   // filtersStatus를 켰을 때 볼 상태이상 종류

        [SerializeField, Min(0.1f)] private float every = 1f;   // 몇 번째 사건마다 발동할지 (시간·행동력·보호막은 양)
        [ShowIf(nameof(trigger), ETrigger.Timer)]
        [SerializeField, Min(0f)] private float energyCost;     // 기다리는 동안 나눠 쓰는 행동력, 0보다 크면 기물의 본 행동(소환)이다
        [SerializeField, Min(0)] private int maxTimes;          // 대결마다 발동할 수 있는 횟수, 0이면 제한 없음
        [ShowIf(nameof(maxTimes), 0, Not = true)]
        [SerializeField, FormerlySerializedAs("timesPerPart")] private bool isLimitPerPart;             // 횟수 제한을 사건을 일으킨 기물마다 따로 셀지
        [ShowIf(nameof(maxTimes), 0, Not = true)]
        [SerializeField, FormerlySerializedAs("timesPerUnit")] private bool isLimitPerUnit;             // 횟수 제한을 때린 병사마다 따로 셀지
        [SerializeField] private TriggerCondition condition;   // 사건이 일어나도 이것이 맞아야 발동하는 추가 조건 (상태·확률·골드)
        [SerializeField, Min(0f)] private float delay;          // 조건이 맞고 효과가 나올 때까지 (초)

        [SerializeField] private ENeighborArea targetArea = ENeighborArea.Self;   // 효과를 받을 우리 기물의 범위
        [SerializeField] private List<EWagonPartKind> targetKinds = new List<EWagonPartKind>();   // 효과를 받을 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> targetTags = new List<EPieceTag>();              // 효과를 받을 태그, 비우면 전부
        [SerializeField, FormerlySerializedAs("targetsOne")] private bool isSingleTarget;                                                 // 그중 무작위 하나만 받을지
        [SerializeField, FormerlySerializedAs("targetsSource")] private bool isSourceTargeted;                                              // 사건을 일으킨 그 기물만 받을지
        [SerializeField, FormerlySerializedAs("targetsUnit")] private bool isUnitTargeted;                                                // 기물 대신 사건을 일으킨 그 병사가 받을지
        [SerializeField, FormerlySerializedAs("quiet")] private bool isQuiet;                                                      // 들썩이지 않고 "능력 발동"으로 세지도 않으며 연쇄 대기도 없는지 (병사마다·자주 나는 능력)
        [ShowIf(nameof(trigger), ETrigger.Hurt, ETrigger.Leeched, ETrigger.Restored, ETrigger.Drained, ETrigger.DiceRolled)]
        [SerializeField, FormerlySerializedAs("countsAmount")] private bool isAmountBased;                                               // 체력 손실·회복·흡혈을 횟수가 아니라 양으로 셀지

        [SerializeReference] private List<TriggerEffect> effects = new List<TriggerEffect>();   // 발동하면 차례로 내는 효과들

        public ETrigger Trigger => trigger;
        public ETriggerSide TriggerSide => triggerSide;
        public ENeighborArea TriggerArea => triggerArea;
        public IReadOnlyList<EWagonPartKind> TriggerKinds => triggerKinds;
        public IReadOnlyList<EPieceTag> TriggerTags => triggerTags;
        public bool IsStatusFiltered => isStatusFiltered;
        public EStatus TriggerStatus => triggerStatus;
        public float EnergyCost => energyCost;
        public bool IsAction => trigger == ETrigger.Timer && energyCost > 0f;   // 본 행동인지 (대결 시작에 바로 한 번 하고, 봉인되지 않고, 능력 발동으로 세지 않는다)
        public int MaxTimes => maxTimes;
        public bool IsLimitPerPart => isLimitPerPart;
        public bool IsLimitPerUnit => isLimitPerUnit;
        public TriggerCondition Condition => condition;
        public float Delay => delay;
        public ENeighborArea TargetArea => targetArea;
        public IReadOnlyList<EWagonPartKind> TargetKinds => targetKinds;
        public IReadOnlyList<EPieceTag> TargetTags => targetTags;
        public bool IsSingleTarget => isSingleTarget;
        public bool IsSourceTargeted => isSourceTargeted;
        public bool IsUnitTargeted => isUnitTargeted;
        public bool IsQuiet => isQuiet;
        public IReadOnlyList<TriggerEffect> Effects => effects;
        public bool IsAmountBased => trigger == ETrigger.Timer || trigger == ETrigger.EnergySpent || trigger == ETrigger.EnergyFull || trigger == ETrigger.Shielded || trigger == ETrigger.DamageShared || isAmountBased;   // 횟수가 아니라 양을 세는지

        /// <summary>인스펙터에서 새 능력을 더할 때 쓰는 기본값으로 만든다.</summary>
        public TriggerAbility()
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
        public TriggerAbility(ETrigger trigger, ETriggerSide side, ENeighborArea triggerArea, float every, ENeighborArea targetArea, TriggerEffect effect, int maxTimes = 0)
        {
            this.trigger = trigger;
            triggerSide = side;
            this.triggerArea = triggerArea;
            this.every = every;
            this.targetArea = targetArea;
            effects.Add(effect);
            this.maxTimes = maxTimes;
        }

        /// <summary>행동력을 내며 정한 초마다 자기에게 효과를 내는 본 행동을 만든다.</summary>
        /// <param name="interval">간격 (초)</param>
        /// <param name="energyCost">기다리는 동안 나눠 쓸 행동력</param>
        /// <param name="effect">효과</param>
        public TriggerAbility(float interval, float energyCost, TriggerEffect effect) : this(ETrigger.Timer, ETriggerSide.Ours, ENeighborArea.Self, interval, ENeighborArea.Self, effect)
        {
            this.energyCost = energyCost;
        }

        public float Every => IsAmountBased ? every : Mathf.Max(1f, every);   // 발동에 필요한 사건 수나 양 (횟수면 1 이상)
        public float EnergyPerSecond => energyCost / Every;   // 본 행동을 준비하는 동안 1초에 나눠 쓰는 행동력 (마차 배율 전)
    }
}
