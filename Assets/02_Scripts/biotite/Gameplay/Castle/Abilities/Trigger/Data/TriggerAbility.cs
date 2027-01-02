using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 횟수를 누구마다 따로 세는지
    public enum ECountBy
    {
        All,      // 한꺼번에
        Unit,     // 때린 병사마다
        Target,   // 맞은 대상마다
        Part,     // 사건을 일으킨 기물마다
    }

    // 사건이 일어나면 발동하는 기물 능력(트리거) 하나: 어느 편·범위의 사건이 몇 번 일어날 때마다, 조건이 맞으면, 어느 기물에 무슨 효과들을 줄지
    [Serializable]
    public class TriggerAbility
    {
        private const float MIN_EVERY = 2f;   // 횟수를 줄이는 효과로 줄어들 수 있는 최소 횟수

        [SerializeField] private ETrigger trigger;   // 반응할 대결 사건 (발사·명중·돌격·시간 등)
        [ShowIf(nameof(trigger), ETrigger.Charged)]
        [SerializeField] private bool isForReinforced;   // 돌격이 끝난 뒤 나온 지원군도 나올 때 받을지
        [SerializeField] private ETriggerSide triggerSide;   // 누구의 사건에 반응할지 (우리·적·둘 다)
        [SerializeField] private ENeighborArea triggerArea = ENeighborArea.Self;   // 우리 편 사건 중 반응할 범위
        [SerializeField] private List<EPieceKind> triggerKinds = new List<EPieceKind>();   // 사건을 일으킬 기물 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> triggerTags = new List<EPieceTag>();              // 사건을 일으킬 기물 태그, 비우면 전부
        [SerializeField] private bool isStatusFiltered;   // 아래 상태이상일 때만 셀지 (건 상태이상이나 대상에 걸린 것)
        [ShowIf(nameof(isStatusFiltered), true)]
        [SerializeField] private EStatus triggerStatus;   // isStatusFiltered를 켰을 때 볼 상태이상 종류

        [SerializeField, Min(0.1f)] private float every = 1f;   // 몇 번째 사건마다 발동할지 (시간은 초)
        [SerializeField] private ECountBy countBy;              // 그 횟수를 누구마다 따로 셀지
        [SerializeField, Min(0)] private int maxTimes;          // 대결마다 발동할 수 있는 횟수, 0이면 제한 없음
        [ShowIf(nameof(maxTimes), 0, Not = true)]
        [SerializeField] private ECountBy limitBy;              // 그 횟수 제한을 누구마다 따로 셀지
        [SerializeField] private TriggerCondition condition;   // 사건이 일어나도 이것이 맞아야 발동하는 추가 조건 (상태·확률·골드)
        [SerializeField, Min(0f)] private float delay;          // 조건이 맞고 효과가 나올 때까지 (초)
        [SerializeField, Min(0)] private int repeats;           // 효과가 나온 뒤 1초마다 되풀이할 횟수

        [SerializeField] private ENeighborArea targetArea = ENeighborArea.Self;   // 효과를 받을 우리 기물의 범위
        [SerializeField] private List<EPieceKind> targetKinds = new List<EPieceKind>();   // 효과를 받을 종류, 비우면 전부
        [SerializeField] private List<EPieceTag> targetTags = new List<EPieceTag>();              // 효과를 받을 태그, 비우면 전부
        [SerializeField] private bool isSingleTarget;                                                 // 그중 무작위 하나만 받을지
        [SerializeField] private bool isSourceTargeted;                                              // 사건을 일으킨 그 기물만 받을지
        [SerializeField] private bool isUnitTargeted;                                                // 기물 대신 병사가 받을지
        [ShowIf(nameof(isUnitTargeted), true)]
        [SerializeField] private UnitPick unitPick;                                                  // 어느 병사가 받을지
        [SerializeField] private bool isQuiet;                                                      // 들썩이지 않고 "능력 발동"으로 세지도 않으며 연쇄 대기도 없는지 (병사마다·자주 나는 능력)

        [SerializeReference] private List<TriggerEffect> effects = new List<TriggerEffect>();   // 발동하면 차례로 내는 효과들

        public ETrigger Trigger => trigger;
        public bool IsForReinforced => isForReinforced;
        public ETriggerSide TriggerSide => triggerSide;
        public ENeighborArea TriggerArea => triggerArea;
        public IReadOnlyList<EPieceKind> TriggerKinds => triggerKinds;
        public IReadOnlyList<EPieceTag> TriggerTags => triggerTags;
        public bool IsStatusFiltered => isStatusFiltered;
        public EStatus TriggerStatus => triggerStatus;
        public ECountBy CountBy => countBy;
        public int MaxTimes => maxTimes;
        public ECountBy LimitBy => limitBy;
        public int Repeats => repeats;
        public UnitPick UnitPick => unitPick;
        public TriggerCondition Condition => condition;
        public float Delay => delay;
        public ENeighborArea TargetArea => targetArea;
        public IReadOnlyList<EPieceKind> TargetKinds => targetKinds;
        public IReadOnlyList<EPieceTag> TargetTags => targetTags;
        public bool IsSingleTarget => isSingleTarget;
        public bool IsSourceTargeted => isSourceTargeted;
        public bool IsUnitTargeted => isUnitTargeted;
        public bool IsQuiet => isQuiet;
        public IReadOnlyList<TriggerEffect> Effects => effects;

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

        public float Every => IsTimed ? every : Mathf.Max(1f, every);   // 발동에 필요한 사건 수나 시간 (횟수면 1 이상)
        public bool IsStart => trigger == ETrigger.DuelStart;   // 대결을 시작할 때 한 번 내는 능력인지
        public bool IsTimed => trigger == ETrigger.Timer || trigger == ETrigger.UnitTick;   // 시간으로 세는지

        /// <summary>대결을 시작할 때 몇 번째로 낼지 정한다 (가장 앞선 효과를 따른다).</summary>
        /// <returns>차례</returns>
        public EStartStep GetStartStep()
        {
            EStartStep step = EStartStep.Act;
            foreach (TriggerEffect effect in effects) if (effect != null && effect.StartStep < step) step = effect.StartStep;
            return step;
        }

        /// <summary>이 종류의 사건에 반응하는지 확인한다 (지원군도 받는 능력은 지원군이 나올 때도 반응한다).</summary>
        /// <param name="happened">일어난 사건</param>
        /// <returns>반응하는지</returns>
        public bool Answers(ETrigger happened)
        {
            return trigger == happened || (isForReinforced && happened == ETrigger.Reinforced);
        }

        /// <summary>그 기물이 효과를 받을 범위와 종류·태그에 드는지 확인한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="center">범위의 가운데 기물</param>
        /// <param name="part">볼 기물</param>
        /// <returns>드는지</returns>
        public bool CanTarget(CastleBoard board, PlacedPart center, PlacedPart part)
        {
            return PartFilter.Matches(part.Data, targetKinds, targetTags) && board.IsInArea(center, part, targetArea);
        }

        /// <summary>그 기물이 사건을 일으킬 범위와 종류·태그에 드는지 확인한다 (어느 편의 사건인지는 보지 않는다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="part">볼 기물</param>
        /// <returns>드는지</returns>
        public bool CanTrigger(CastleBoard board, PlacedPart owner, PlacedPart part)
        {
            return MatchesTrigger(part.Data) && board.IsInArea(owner, part, triggerArea);
        }

        /// <summary>범위는 보지 않고, 사건을 일으킬 종류와 태그인지만 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>맞는지</returns>
        public bool MatchesTrigger(PieceData data)
        {
            return PartFilter.Matches(data, triggerKinds, triggerTags);
        }

        /// <summary>그 기물이나 그 기물의 병사가 이 능력의 효과를 받는지 확인한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="part">볼 기물</param>
        /// <returns>받는지</returns>
        public bool Reaches(CastleBoard board, PlacedPart owner, PlacedPart part)
        {
            bool isTriggering = triggerSide != ETriggerSide.Enemy && CanTrigger(board, owner, part);
            if (!isUnitTargeted) return CanTarget(board, owner, part) && (!isSourceTargeted || isTriggering);
            return unitPick.From switch
            {
                EUnitSource.Barracks => CanTarget(board, owner, part),
                EUnitSource.Event or EUnitSource.Target => isTriggering,
                _ => false,   // 부대 전체나 적이 받으면 어느 한 기물의 효과가 아니다
            };
        }

        /// <summary>그 기물이 쓸 때 발동에 필요한 사건 수나 시간을 구한다 (횟수를 줄이는 효과를 받으면 최소 2까지 줄어든다).</summary>
        /// <param name="account">능력을 가진 기물의 효과 통장, 없으면 null</param>
        /// <returns>사건 수나 시간 (초)</returns>
        public float EveryFor(EffectAccount account)
        {
            if (account == null || IsTimed || Every <= MIN_EVERY) return Every;
            return Mathf.Max(MIN_EVERY, Every - (float)account.Get(EStatType.CountCut));
        }
    }
}
