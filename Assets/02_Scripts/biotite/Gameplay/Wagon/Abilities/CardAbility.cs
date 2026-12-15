using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 카드 능력 하나: 어느 편·범위의 사건이 몇 번 일어날 때마다 어느 부품에 무슨 효과를 줄지
    [Serializable]
    public class CardAbility
    {
        [SerializeField] private ETrigger trigger;
        [SerializeField] private ETriggerSide triggerSide;
        [SerializeField] private ENeighborArea triggerArea = ENeighborArea.Self;   // 우리 편 사건 중 반응할 범위
        [SerializeField] private List<EWagonPartKind> triggerKinds = new List<EWagonPartKind>();   // 사건을 일으킬 부품 종류, 비우면 전부
        [SerializeField, Min(1)] private int every = 1;                            // 몇 번째 사건마다 발동할지
        [SerializeField, Min(0)] private int maxTimes;                             // 대결마다 발동할 수 있는 횟수, 0이면 제한 없음

        [SerializeField] private ENeighborArea targetArea = ENeighborArea.Self;
        [SerializeField] private List<EWagonPartKind> targetKinds = new List<EWagonPartKind>();   // 효과를 받을 종류, 비우면 전부

        [SerializeReference] private AbilityEffect effect;

        public ETrigger Trigger => trigger;
        public ETriggerSide TriggerSide => triggerSide;
        public ENeighborArea TriggerArea => triggerArea;
        public IReadOnlyList<EWagonPartKind> TriggerKinds => triggerKinds;
        public int MaxTimes => maxTimes;
        public ENeighborArea TargetArea => targetArea;
        public IReadOnlyList<EWagonPartKind> TargetKinds => targetKinds;
        public AbilityEffect Effect => effect;

        /// <summary>인스펙터에서 새 능력을 더할 때 쓰는 기본값으로 만든다.</summary>
        public CardAbility()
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
        public CardAbility(ETrigger trigger, ETriggerSide side, ENeighborArea triggerArea, int every, ENeighborArea targetArea, AbilityEffect effect, int maxTimes = 0)
        {
            this.trigger = trigger;
            triggerSide = side;
            this.triggerArea = triggerArea;
            this.every = every;
            this.targetArea = targetArea;
            this.effect = effect;
            this.maxTimes = maxTimes;
        }

        /// <summary>그 레벨에서 몇 번째 사건마다 발동할지 구한다 (레벨 3과 5에서 1씩 줄고 1보다 작아지지 않는다).</summary>
        /// <param name="level">부품 레벨</param>
        /// <returns>발동에 필요한 사건 수</returns>
        public int GetEvery(int level)
        {
            int reduced = (level >= 3 ? 1 : 0) + (level >= 5 ? 1 : 0);
            return Mathf.Max(1, every - reduced);
        }
    }
}
