using System;
using System.Collections.Generic;
using Skills;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CastleSystem
{
    // 대결 중인 트리거 능력 하나, 몇 번 세고 발동했는지 들고 이 사건이나 시간에 발동할지 정한다
    public class TriggerInstance
    {
        private const float CHAIN_COOLDOWN = 0.5f;   // 다른 능력이 일으킨 사건으로 다시 발동할 때까지 시간 (초)

        public TriggerAbility Ability { get; }
        public SkillData Skill { get; }   // 능력을 담은 병사 스킬 (모습과 소리), 기물 능력이면 null
        public DuelTeam Team { get; }      // 능력을 가진 쪽
        public PlacedPart Owner { get; }   // 능력을 가진 기물, 칙령이면 null
        public double Scale { get; }       // 수치 배율

        private readonly float every;   // 발동에 필요한 사건 수나 양, 시간
        private double count;           // 마지막 발동 뒤 쌓인 사건 수나 양, 시간
        private readonly Dictionary<object, double> separateCounts = new Dictionary<object, double>();   // 병사나 대상마다 따로 세는 능력이 쌓은 수
        private float chainReady;       // 연쇄로 다시 발동할 수 있는 시각

        private const int BLASTS_PER_SECOND = 5;   // 병사가 쓰러지며 터지는 폭발이 1초에 터질 수 있는 수
        private readonly bool isBlastLimited;      // 그 제한을 받는지
        private float blastStart = float.NegativeInfinity;   // 폭발을 세기 시작한 시각
        private int blasts;                        // 그 뒤 터진 수

        private int times;   // 이번 대결에서 발동한 횟수
        public int FiredCount => times;
        private readonly Dictionary<object, int> separateTimes = new Dictionary<object, int>();   // 기물·병사·대상마다 따로 제한하는 능력이 발동한 횟수

        private readonly HashSet<PlacedPart> closedSquads = new HashSet<PlacedPart>();   // 이 능력이 붙지 못하는 막사, 한 분대에 붙는 수를 넘었다

        public bool IsShown => Owner != null && !Ability.IsQuiet;   // 들썩이고 발동했다고 알리는지
        private bool IsSilent => Owner != null && Owner.PartDuelState.Status.HasFlag(EStatusFlag.BlocksAbility);   // 봉인되어 못 쓰는지

        #region 반응할 사건인지

        /// <summary>능력을 처음부터 세도록 준비한다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">능력을 가진 기물, 칙령이면 null</param>
        /// <param name="ability">능력</param>
        /// <param name="scale">수치 배율</param>
        public TriggerInstance(DuelTeam team, PlacedPart owner, TriggerAbility ability, double scale)
        {
            Team = team;
            Owner = owner;
            Ability = ability;
            Skill = owner?.Data is BarracksPieceData { UnitData: UnitData unitData } ? unitData.FindSkill(ability) : null;
            Scale = scale;
            isBlastLimited = ability.Trigger == ETrigger.UnitDied && HasBlast(ability);
            every = ability.EveryFor(owner != null ? team.Layout.EffectBank.Of(owner) : null);
        }

        /// <summary>폭발을 내는 능력인지 본다.</summary>
        /// <param name="ability">능력</param>
        /// <returns>폭발 효과가 있는지</returns>
        private static bool HasBlast(TriggerAbility ability)
        {
            foreach (TriggerEffect effect in ability.Effects) if (effect is BlastEffect) return true;
            return false;
        }

        /// <summary>이 사건에 반응할 수 있는지 확인한다.</summary>
        /// <param name="triggerEvent">사건</param>
        /// <returns>반응하는지</returns>
        public bool ReactsTo(TriggerEvent triggerEvent)
        {
            if (!Ability.Answers(triggerEvent.Trigger) || IsSpent(FindCounted(Ability.LimitBy, triggerEvent))) return false;
            if (IsSilent || (triggerEvent.Part != null && closedSquads.Contains(triggerEvent.Part))) return false;
            bool isOurs = triggerEvent.Side == Team.Side;
            if (Ability.TriggerSide != ETriggerSide.Both && isOurs != (Ability.TriggerSide == ETriggerSide.Ours)) return false;
            if (Ability.IsStatusFiltered && !HasTriggerStatus(triggerEvent)) return false;
            if (triggerEvent.Part == null) return true;
            if (!PartFilter.Matches(triggerEvent.Part.Data, Ability.TriggerKinds, Ability.TriggerTags)) return false;
            return !isOurs || Owner == null || Team.Layout.Board.IsInArea(Owner, triggerEvent.Part, Ability.TriggerArea);
        }

        /// <summary>사건이 능력이 찾는 상태이상과 맞는지 확인한다.</summary>
        /// <param name="triggerEvent">사건</param>
        /// <returns>맞는지</returns>
        private bool HasTriggerStatus(TriggerEvent triggerEvent)
        {
            if (triggerEvent.Trigger == ETrigger.StatusApplied) return triggerEvent.Status == Ability.TriggerStatus;
            return triggerEvent.Target != null && triggerEvent.Target.Status.Has(Ability.TriggerStatus);
        }

        #endregion

        #region 횟수와 시간 세기

        /// <summary>사건을 세고 다 찼으면 비운다.</summary>
        /// <param name="triggerEvent">셀 사건</param>
        /// <param name="amount">더할 횟수나 양</param>
        /// <param name="chained">다른 능력이 일으킨 사건인지</param>
        /// <param name="clock">지금 시각 (초)</param>
        /// <returns>발동할 때가 됐는지</returns>
        public bool TryCount(TriggerEvent triggerEvent, double amount, bool chained, float clock)
        {
            object counted = FindCounted(Ability.CountBy, triggerEvent);
            double total = GetCount(counted) + amount;
            SetCount(counted, total);
            if (total < every || (chained && !Ability.IsQuiet && clock < chainReady)) return false;   // 조용한 능력은 한꺼번에 나온 병사 모두에게 간다
            if (isBlastLimited && !TryBlast(clock)) return false;
            SetCount(counted, Ability.IsAmountBased ? total - every : 0d);
            chainReady = clock + CHAIN_COOLDOWN;
            return true;
        }

        /// <summary>사건에서 횟수를 따로 셀 것을 찾는다.</summary>
        /// <param name="countBy">누구마다 세는지</param>
        /// <param name="triggerEvent">사건</param>
        /// <returns>기물·병사·대상, 한꺼번에 세면 null</returns>
        private static object FindCounted(ECountBy countBy, TriggerEvent triggerEvent)
        {
            switch (countBy)
            {
                case ECountBy.Unit: return triggerEvent.Unit;
                case ECountBy.Target: return triggerEvent.Target;
                case ECountBy.Part: return triggerEvent.Part;
                default: return null;
            }
        }

        /// <summary>쌓인 수를 구한다.</summary>
        /// <param name="counted">따로 세는 병사나 대상, 한꺼번에 세면 null</param>
        /// <returns>쌓인 수</returns>
        private double GetCount(object counted)
        {
            if (counted == null) return count;
            return separateCounts.TryGetValue(counted, out double saved) ? saved : 0d;
        }

        /// <summary>쌓인 수를 적는다.</summary>
        /// <param name="counted">따로 세는 병사나 대상, 한꺼번에 세면 null</param>
        /// <param name="value">쌓인 수</param>
        private void SetCount(object counted, double value)
        {
            if (counted == null) count = value;
            else separateCounts[counted] = value;
        }

        /// <summary>1초에 터질 수 있는 폭발 수를 넘지 않으면 하나 센다.</summary>
        /// <param name="clock">대결이 시작되고 지난 시간 (초)</param>
        /// <returns>터져도 되는지</returns>
        private bool TryBlast(float clock)
        {
            if (clock >= blastStart + 1f)
            {
                blastStart = clock;
                blasts = 0;
            }
            blasts++;
            return blasts <= BLASTS_PER_SECOND;
        }

        /// <summary>시간으로 세는 능력이면 기물의 속도만큼 시간을 잰다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <returns>발동할 때가 됐는지</returns>
        public bool TickTime(float deltaTime)
        {
            if (!Ability.IsTimed) return false;
            PartBody body = Team.FindBody(Owner);
            float speed = body != null ? (float)body.Speed : 1f;   // 칙령은 몸이 없어 속도를 받지 않는다
            if (IsSilent || IsSpent(null)) return false;
            count += deltaTime * speed;
            if (count < every) return false;
            count -= every;
            return true;
        }

        /// <summary>쌓인 횟수나 시간을 더하거나 뺀다.</summary>
        /// <param name="amount">더할 값, 음수면 늦춘다</param>
        public void AddCount(double amount)
        {
            count += amount;
        }

        /// <summary>발동한 횟수를 적는다.</summary>
        /// <param name="triggerEvent">발동시킨 사건</param>
        public void MarkFired(TriggerEvent triggerEvent)
        {
            times++;
            object counted = FindCounted(Ability.LimitBy, triggerEvent);
            if (counted != null) separateTimes[counted] = separateTimes.TryGetValue(counted, out int fired) ? fired + 1 : 1;
        }

        /// <summary>대결마다 발동할 횟수를 다 썼는지 확인한다.</summary>
        /// <param name="counted">따로 제한하는 기물·병사·대상, 한꺼번에 세면 null</param>
        /// <returns>다 썼는지</returns>
        private bool IsSpent(object counted)
        {
            if (Ability.MaxTimes == 0) return false;
            if (counted == null) return times >= Ability.MaxTimes;
            return separateTimes.TryGetValue(counted, out int fired) && fired >= Ability.MaxTimes;
        }

        #endregion

        #region 분대에 붙기

        /// <summary>다른 막사의 병사에게 행동 효과로 붙는 능력인지 본다.</summary>
        /// <param name="squad">막사</param>
        /// <returns>붙는지</returns>
        public bool AttachesTo(PlacedPart squad)
        {
            if (Owner == null || Owner == squad || !Ability.IsUnitTargeted) return false;
            EUnitSource from = Ability.UnitPick.From;
            if (from == EUnitSource.Barracks) return PartFilter.Matches(squad.Data, Ability.TargetKinds, Ability.TargetTags) && Team.Layout.Board.IsInArea(Owner, squad, Ability.TargetArea);
            if (from != EUnitSource.Event && from != EUnitSource.Target || Ability.TriggerSide == ETriggerSide.Enemy) return false;
            return PartFilter.Matches(squad.Data, Ability.TriggerKinds, Ability.TriggerTags) && Team.Layout.Board.IsInArea(Owner, squad, Ability.TriggerArea);
        }

        /// <summary>그 막사의 병사에게는 붙지 않게 한다.</summary>
        /// <param name="squad">막사</param>
        public void CloseTo(PlacedPart squad)
        {
            closedSquads.Add(squad);
        }

        #endregion

        #region 대상 찾기

        /// <summary>능력을 가진 기물의 자리를 구한다.</summary>
        /// <returns>자리, 기물이 없으면 원점</returns>
        public Vector3 GetPosition()
        {
            PartBody body = Owner != null ? Team.FindBody(Owner) : null;
            return body != null ? body.Position : Vector3.zero;
        }

        /// <summary>효과를 받을 기물을 모은다.</summary>
        /// <param name="center">범위의 가운데 기물</param>
        /// <param name="source">사건을 일으킨 기물, 없으면 null</param>
        /// <returns>받을 기물의 몸</returns>
        public List<PartBody> FindTargets(PlacedPart center, PlacedPart source)
        {
            List<PartBody> targets = new List<PartBody>();
            foreach (PartBody body in Team.Bodies)
            {
                PlacedPart part = body.Part;
                if (closedSquads.Contains(part) || (Ability.IsSourceTargeted && part != source)) continue;
                if (PartFilter.Matches(part.Data, Ability.TargetKinds, Ability.TargetTags) && Team.Layout.Board.IsInArea(center, part, Ability.TargetArea)) targets.Add(body);
            }
            if (!Ability.IsSingleTarget || targets.Count < 2) return targets;
            return new List<PartBody> { targets[Random.Range(0, targets.Count)] };
        }

        /// <summary>효과를 받을 기물이나 병사를 찾는다.</summary>
        /// <param name="rival">상대 쪽</param>
        /// <param name="triggerEvent">사건</param>
        /// <param name="targets">받을 기물, 조건만 볼 때는 null</param>
        /// <returns>받을 것</returns>
        public IReadOnlyList<IStatusTarget> FindReceivers(DuelTeam rival, TriggerEvent triggerEvent, IReadOnlyList<PartBody> targets)
        {
            if (targets == null) return Array.Empty<IStatusTarget>();
            return Ability.IsUnitTargeted ? Ability.UnitPick.Collect(Team, rival, triggerEvent, targets) : targets;
        }

        #endregion
    }
}
