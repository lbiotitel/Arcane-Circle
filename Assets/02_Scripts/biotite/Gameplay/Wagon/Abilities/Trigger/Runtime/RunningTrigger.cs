using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 대결 중인 트리거 능력 하나, 몇 번 세고 발동했는지 들고 이 사건이나 시간에 발동할지 정한다
    public class RunningTrigger
    {
        private const float CHAIN_COOLDOWN = 0.5f;   // 다른 능력이 일으킨 사건으로 다시 발동할 때까지 시간 (초)

        public TriggerAbility Ability { get; }
        public DuelTeam Team { get; }      // 능력을 가진 쪽
        public PlacedPart Owner { get; }   // 능력을 가진 기물, 종족 특성면 null
        public double Scale { get; }       // 수치 배율

        private readonly float every;   // 발동에 필요한 사건 수나 양, 시간
        private double count;           // 마지막 발동 뒤 쌓인 사건 수나 양, 시간
        private float chainReady;       // 연쇄로 다시 발동할 수 있는 시각

        private int times;   // 이번 대결에서 발동한 횟수
        private readonly Dictionary<object, int> sourceTimes = new Dictionary<object, int>();   // 사건을 일으킨 기물이나 병사마다 발동한 횟수

        public bool IsShown => Owner != null && !Ability.IsQuiet;   // 들썩이고 발동했다고 알리는지
        private bool IsSilent => Owner != null && (Owner.PartDuelState.IsBroken || Owner.PartDuelState.Status.HasFlag(EStatusFlag.BlocksAbility));   // 부서졌거나 봉인되어 못 쓰는지

        #region 반응할 사건인지

        /// <summary>능력을 처음부터 세도록 준비한다 (본 행동은 시작하자마자 한 번 하게 채워 둔다).</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">능력을 가진 기물, 종족 특성면 null</param>
        /// <param name="ability">능력</param>
        /// <param name="scale">수치 배율</param>
        public RunningTrigger(DuelTeam team, PlacedPart owner, TriggerAbility ability, double scale)
        {
            Team = team;
            Owner = owner;
            Ability = ability;
            Scale = scale;
            every = ability.Every;
            if (owner != null && !ability.IsAmountBased && every > 2f) every = Mathf.Max(2f, every - (float)team.Layout.EffectBank.Of(owner).Get(EStatType.CountCut));
            count = ability.IsAction ? every : 0d;
        }

        /// <summary>이 사건에 반응할 수 있는지 확인한다 (부서진 기물은 자기가 부서진 사건에만 반응한다).</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>반응하는지</returns>
        public bool ReactsTo(DuelEvent duelEvent)
        {
            if (Ability.Trigger != duelEvent.Trigger || IsSpent(SourceOf(duelEvent))) return false;
            if (IsSilent && (duelEvent.Trigger != ETrigger.Broken || duelEvent.Part != Owner)) return false;
            bool isOurs = duelEvent.Side == Team.Side;
            if (Ability.TriggerSide != ETriggerSide.Both && isOurs != (Ability.TriggerSide == ETriggerSide.Ours)) return false;
            if (Ability.IsStatusFiltered && !HasTriggerStatus(duelEvent)) return false;
            if (duelEvent.Part == null) return true;
            if (!PartFilter.Matches(duelEvent.Part.Data, Ability.TriggerKinds, Ability.TriggerTags)) return false;
            return !isOurs || Owner == null || Team.Layout.Board.IsInArea(Owner, duelEvent.Part, Ability.TriggerArea);
        }

        /// <summary>횟수 제한을 누구마다 셀지 구한다.</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>병사마다 세면 때린 병사, 아니면 사건을 일으킨 기물</returns>
        private object SourceOf(DuelEvent duelEvent)
        {
            return Ability.IsLimitPerUnit ? (object)duelEvent.Unit : duelEvent.Part;
        }

        /// <summary>사건이 능력이 찾는 상태이상과 맞는지 확인한다 (부서진 기물은 부서질 때 걸려 있던 것으로 본다).</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>맞는지</returns>
        private bool HasTriggerStatus(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger == ETrigger.StatusApplied) return duelEvent.Status == Ability.TriggerStatus;
            if (duelEvent.Target == null) return false;
            if (duelEvent.Target.Status.Has(Ability.TriggerStatus)) return true;
            return duelEvent.Target is PartBody body && body.Hp <= 0d && body.Status.WasCleared(Ability.TriggerStatus);
        }

        #endregion

        #region 횟수와 시간 세기

        /// <summary>사건을 세고 다 찼으면 비운다.</summary>
        /// <param name="amount">더할 횟수나 양</param>
        /// <param name="chained">다른 능력이 일으킨 사건인지</param>
        /// <param name="clock">지금 시각 (초)</param>
        /// <returns>발동할 때가 됐는지</returns>
        public bool TryCount(double amount, bool chained, float clock)
        {
            count += amount;
            if (count < every || (chained && !Ability.IsQuiet && clock < chainReady)) return false;   // 조용한 능력은 한꺼번에 나온 병사 모두에게 간다
            count = Ability.IsAmountBased ? count - every : 0d;
            chainReady = clock + CHAIN_COOLDOWN;
            return true;
        }

        /// <summary>시간으로 세는 능력이면 시간을 잰다 (가득 찬 행동력은 끊기면 처음부터 센다).</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <returns>발동할 때가 됐는지</returns>
        public bool TickTime(float deltaTime)
        {
            if (Ability.IsAction) return TickAction(deltaTime);
            if (Ability.Trigger != ETrigger.Timer && Ability.Trigger != ETrigger.EnergyFull) return false;
            if (IsSilent || IsSpent(null)) return false;
            if (Ability.Trigger == ETrigger.EnergyFull && !Team.WagonController.Wagon.Energy.IsFull)
            {
                count = 0d;
                return false;
            }
            count += deltaTime;
            if (count < every) return false;
            count -= every;
            return true;
        }

        /// <summary>행동력을 나눠 낸 만큼 본 행동을 준비한다 (부서진 동안은 되살아날 때 바로 하게 채워 둔다).</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <returns>발동할 때가 됐는지</returns>
        private bool TickAction(float deltaTime)
        {
            if (Owner.PartDuelState.IsBroken)
            {
                count = every;
                return false;
            }
            float interval = every * Mathf.Max(0.2f, 1f - (float)Team.Layout.EffectBank.Of(Owner).Get(EStatType.SpawnHaste));
            PartBody body = Team.FindBody(Owner);
            float step = body != null ? deltaTime * (float)body.Stats.GetValue(EStatType.ActionSpeed) : deltaTime;
            if (count < interval && TryPay(step)) count += step;
            if (count < interval) return false;
            count = 0d;
            return true;
        }

        /// <summary>본 행동을 준비할 만큼 마차의 행동력을 나눠 낸다.</summary>
        /// <param name="step">준비할 시간 (초)</param>
        /// <returns>냈는지 (모자라면 준비가 멈춘다)</returns>
        private bool TryPay(float step)
        {
            if (Team.WagonController == null) return true;
            Wagon wagon = Team.WagonController.Wagon;
            return wagon.Energy.TrySpend(Ability.EnergyPerSecond * wagon.EnergyCostRate * step);
        }

        /// <summary>쌓인 횟수나 시간을 더하거나 뺀다.</summary>
        /// <param name="amount">더할 값, 음수면 늦춘다</param>
        public void AddCount(double amount)
        {
            count += amount;
        }

        /// <summary>발동한 횟수를 적는다.</summary>
        /// <param name="duelEvent">발동시킨 사건</param>
        public void MarkFired(DuelEvent duelEvent)
        {
            times++;
            object source = SourceOf(duelEvent);
            if (source != null) sourceTimes[source] = sourceTimes.TryGetValue(source, out int fired) ? fired + 1 : 1;
        }

        /// <summary>대결마다 발동할 횟수를 다 썼는지 확인한다.</summary>
        /// <param name="source">사건을 일으킨 기물이나 병사, 없으면 null</param>
        /// <returns>다 썼는지</returns>
        private bool IsSpent(object source)
        {
            if (Ability.MaxTimes == 0) return false;
            if ((!Ability.IsLimitPerPart && !Ability.IsLimitPerUnit) || source == null) return times >= Ability.MaxTimes;
            return sourceTimes.TryGetValue(source, out int fired) && fired >= Ability.MaxTimes;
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

        /// <summary>효과를 받을 남은 기물을 모은다.</summary>
        /// <param name="center">범위의 가운데 기물</param>
        /// <param name="source">사건을 일으킨 기물, 없으면 null</param>
        /// <returns>받을 기물의 몸</returns>
        public List<PartBody> FindTargets(PlacedPart center, PlacedPart source)
        {
            List<PartBody> targets = new List<PartBody>();
            foreach (PartBody body in Team.Bodies)
            {
                PlacedPart part = body.Part;
                if (Ability.IsSourceTargeted && part != source) continue;
                if (!part.PartDuelState.IsBroken && PartFilter.Matches(part.Data, Ability.TargetKinds, Ability.TargetTags) && Team.Layout.Board.IsInArea(center, part, Ability.TargetArea)) targets.Add(body);
            }
            if (!Ability.IsSingleTarget || targets.Count < 2) return targets;
            return new List<PartBody> { targets[Random.Range(0, targets.Count)] };
        }

        /// <summary>병사도 받을 수 있는 효과를 누가 받을지 정한다.</summary>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="targets">효과를 받을 기물</param>
        /// <returns>병사가 받는 능력이면 사건을 일으킨 살아 있는 병사, 아니면 받을 기물 그대로</returns>
        public IReadOnlyList<IStatusTarget> FindReceivers(DuelEvent duelEvent, IReadOnlyList<PartBody> targets)
        {
            if (!Ability.IsUnitTargeted) return targets;
            Unit unit = duelEvent.Unit;
            return unit != null && !unit.IsDead ? new IStatusTarget[] { unit } : Array.Empty<IStatusTarget>();
        }

        #endregion
    }
}
