using System;
using System.Collections.Generic;
using Skills;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 사건과 시간을 흘려보내며 발동할 때가 된 능력의 효과를 차례로 낸다 (발동할지는 RunningTrigger가 정한다)
    public class TriggerRunner
    {
        public DuelEventQueue DuelEventQueue { get; }     // 두 성과 효과가 사건을 넣는 줄
        public float Clock => DuelEventQueue.Clock;   // 돌격하고 지난 시간 (초)

        private readonly DuelTeam[] teams = new DuelTeam[2];   // EDuelSide 순서
        private readonly TriggerList triggerList = new TriggerList();
        private readonly List<(RunningTrigger runningTrigger, DuelEvent duelEvent, int depth, float due)> delayed = new List<(RunningTrigger runningTrigger, DuelEvent duelEvent, int depth, float due)>();   // 늦게 나올 효과
        private bool isActive;

        public event Action<EDuelSide, PlacedPart, TriggerAbility> OnFired;   // 기물 능력이 발동함 (진영, 기물, 능력)
        public event Action<TriggerAbility, TriggerContext> OnApplied;   // 기물 능력의 효과를 냄 (능력, 발동 정보)

        #region 대결 시작과 끝

        /// <summary>사건을 꺼낼 줄을 받는다.</summary>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        public TriggerRunner(DuelEventQueue duelEventQueue)
        {
            DuelEventQueue = duelEventQueue;
        }

        /// <summary>두 진영의 능력을 모으고 대결 시작을 알린다.</summary>
        /// <param name="player">플레이어 쪽</param>
        /// <param name="enemy">적 쪽</param>
        public void Begin(DuelTeam player, DuelTeam enemy)
        {
            End();
            isActive = true;
            DuelEventQueue.Open();
            teams[0] = player;
            teams[1] = enemy;
            player.Layout.EffectBank.SetRival(player.Layout.Board, enemy.Layout.Board);
            enemy.Layout.EffectBank.SetRival(enemy.Layout.Board, player.Layout.Board);
            foreach (DuelTeam team in teams) team.BeginDuel();
            foreach (DuelTeam team in teams) triggerList.AddTeam(team);
            foreach (DuelTeam team in teams) triggerList.LimitSquads(team);
            Announce(ETrigger.DuelStart);
        }

        /// <summary>대결이 끝난 것을 알리고 그 능력을 바로 낸다.</summary>
        public void Finish()
        {
            if (!isActive) return;
            Announce(ETrigger.DuelEnded);
            HandleEvents(DuelEventQueue.CHAIN_DELAY, false);
        }

        /// <summary>남은 사건과 능력을 버리고 이번 대결에만 쓰는 강화를 지운다.</summary>
        public void End()
        {
            isActive = false;
            DuelEventQueue.Close();
            delayed.Clear();
            triggerList.Clear();
            for (int i = 0; i < teams.Length; i++)
            {
                teams[i]?.EndDuel();
                teams[i] = null;
            }
        }

        #endregion

        #region 사건 받기

        /// <summary>때가 된 사건과 효과를 처리하고 시간으로 세는 능력과 강화를 잰다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!isActive) return;
            HandleEvents(deltaTime, true);
            TickDelayed();
            TickTimers(deltaTime);
            for (int i = 0; i < teams.Length && isActive; i++) teams[i].TickBoosts(deltaTime);
        }

        /// <summary>돌격하기 전에는 사건만 처리한다 (대결 시간·시간 능력·강화는 흐르지 않는다).</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void TickWaiting(float deltaTime)
        {
            if (isActive) HandleEvents(deltaTime, false);
        }

        /// <summary>시간을 흘리고 때가 된 사건을 차례로 처리한다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        /// <param name="isFighting">돌격한 뒤인지</param>
        private void HandleEvents(float deltaTime, bool isFighting)
        {
            DuelEventQueue.Advance(deltaTime, isFighting);
            while (DuelEventQueue.TryDequeue(out DuelEvent duelEvent, out int depth)) Handle(duelEvent, depth);
        }

        /// <summary>양쪽 진영에 같은 사건을 하나씩 알린다 (줄을 섬·돌격).</summary>
        /// <param name="trigger">사건</param>
        public void Announce(ETrigger trigger)
        {
            foreach (DuelTeam team in teams) DuelEventQueue.Enqueue(new DuelEvent(trigger, team.Side, null, Vector3.zero));
        }

        /// <summary>사건에 맞는 능력이 세게 하고 다 찬 것을 발동한다.</summary>
        /// <param name="duelEvent">처리할 사건</param>
        /// <param name="depth">사건의 연쇄 단계</param>
        private void Handle(DuelEvent duelEvent, int depth)
        {
            for (int i = 0; i < triggerList.Count; i++)   // 효과로 대결이 끝나면 목록이 비어 멈춘다
            {
                RunningTrigger runningTrigger = triggerList[i];
                if (!runningTrigger.ReactsTo(duelEvent) || !runningTrigger.Ability.Condition.IsMet(CreateContext(runningTrigger, duelEvent, null))) continue;
                double amount = runningTrigger.Ability.IsAmountBased ? duelEvent.Amount : GetTimes(duelEvent);
                if (runningTrigger.TryCount(duelEvent, amount, depth > 0, Clock)) TryFire(runningTrigger, duelEvent, depth);
            }
        }

        /// <summary>때가 된 늦은 효과를 낸다.</summary>
        private void TickDelayed()
        {
            for (int i = 0; i < delayed.Count && isActive; i++)
            {
                (RunningTrigger runningTrigger, DuelEvent duelEvent, int depth, float due) = delayed[i];
                if (due > Clock) continue;
                delayed.RemoveAt(i--);
                Apply(runningTrigger, duelEvent, depth);
            }
        }

        /// <summary>시간으로 세는 능력을 재고 다 된 것을 발동한다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        private void TickTimers(float deltaTime)
        {
            for (int i = 0; i < triggerList.Count && isActive; i++)
            {
                RunningTrigger runningTrigger = triggerList[i];
                if (!runningTrigger.TickTime(deltaTime)) continue;
                if (runningTrigger.Ability.Trigger == ETrigger.UnitTick) FireUnits(runningTrigger);
                else TryFire(runningTrigger, new DuelEvent(runningTrigger.Ability.Trigger, runningTrigger.Team.Side, runningTrigger.Owner, runningTrigger.GetPosition()), 0);
            }
        }

        /// <summary>능력이 보는 막사의 살아 있는 병사마다 한 번씩 발동을 시도한다 (막사는 자기 병사, 지원 장치는 별 칸 막사의 병사).</summary>
        /// <param name="runningTrigger">병사마다 시간을 재는 능력</param>
        private void FireUnits(RunningTrigger runningTrigger)
        {
            CastleController castleController = runningTrigger.Team.CastleController;
            foreach (Unit unit in new List<Unit>(castleController.Army.Alive))
            {
                if (!isActive) return;
                if (!UnitArmy.IsFighting(unit) || !(unit.Part.Data is BarracksPieceData barracks) || unit.Data != barracks.UnitData) continue;   // 능력이 부른 다른 병사는 뺀다
                DuelEvent duelEvent = new DuelEvent(ETrigger.UnitTick, runningTrigger.Team.Side, unit.Part, unit.Position, unit: unit);
                if (runningTrigger.ReactsTo(duelEvent)) TryFire(runningTrigger, duelEvent, 0);
            }
        }

        /// <summary>사건 하나를 몇 번으로 셀지 구한다 (대결이 오래되면 우리 병사 죽음을 2명으로 세는 기물).</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>셀 횟수</returns>
        private double GetTimes(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger != ETrigger.UnitDied) return 1d;
            double after = teams[(int)duelEvent.Side].SumStat(EStatType.DeathDouble);
            return after > 0d && Clock >= after ? 2d : 1d;
        }

        #endregion

        #region 능력 발동

        /// <summary>조건·확률·골드를 확인하고 효과를 바로 또는 늦게 낸다.</summary>
        /// <param name="runningTrigger">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void TryFire(RunningTrigger runningTrigger, DuelEvent duelEvent, int depth)
        {
            TriggerContext context = CreateContext(runningTrigger, duelEvent, null);
            TriggerCondition condition = runningTrigger.Ability.Condition;
            if (context.Owner == null || !condition.IsMet(context) || !condition.TryPay(context)) return;
            runningTrigger.MarkFired(duelEvent);
            for (int i = 1; i <= runningTrigger.Ability.Repeats; i++) delayed.Add((runningTrigger, duelEvent, depth, Clock + runningTrigger.Ability.Delay + i));
            if (runningTrigger.Ability.Delay > 0f) delayed.Add((runningTrigger, duelEvent, depth, Clock + runningTrigger.Ability.Delay));
            else Apply(runningTrigger, duelEvent, depth);
        }

        /// <summary>발동한 기물을 튀기고 효과들을 차례로 준 뒤 능력이 발동했다고 알린다.</summary>
        /// <param name="runningTrigger">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void Apply(RunningTrigger runningTrigger, DuelEvent duelEvent, int depth)
        {
            PlacedPart center = AnchorOf(runningTrigger);
            if (center == null) return;
            TriggerContext context = CreateContext(runningTrigger, duelEvent, runningTrigger.FindTargets(center, duelEvent.Part));
            if (runningTrigger.IsShown) ShowFired(runningTrigger, duelEvent);
            ShowCast(runningTrigger.Skill, context);
            int previousDepth = DuelEventQueue.ApplyingDepth;
            DuelEventQueue.ApplyingDepth = depth;
            int times = runningTrigger.Owner == null ? 1 : 1 + (int)context.OwnerAccount.Get(EStatType.AbilityRepeat);
            for (int i = 0; i < times; i++) foreach (TriggerEffect effect in runningTrigger.Ability.Effects) if (isActive) effect.Run(context);
            ShowHit(runningTrigger.Skill, context);
            if (isActive && runningTrigger.IsShown) OnApplied?.Invoke(runningTrigger.Ability, context);
            FireReplays();
            if (isActive && CountsAsActivation(runningTrigger)) DuelEventQueue.Enqueue(new DuelEvent(ETrigger.Activated, runningTrigger.Team.Side, runningTrigger.Owner, duelEvent.Position));
            DuelEventQueue.ApplyingDepth = previousDepth;
        }

        /// <summary>병사 스킬이면 쓴 병사가 그 모습을 내게 한다 (시간마다 쓰는 스킬은 그 병사, 나머지는 막사의 첫 병사).</summary>
        /// <param name="skill">쓴 스킬, 기물 능력이면 null</param>
        /// <param name="context">발동 정보</param>
        private static void ShowCast(SkillData skill, TriggerContext context)
        {
            if (skill == null || context.CastleController == null) return;
            Unit user = context.Event.Trigger == ETrigger.UnitTick ? context.Event.Unit : context.CastleController.Army.FindLead(context.Owner);
            if (user != null) user.Caster?.ShowCast(skill);   // 테스트의 병사에는 시전기가 없다
        }

        /// <summary>병사 스킬이면 효과를 받고 살아 있는 병사마다 그 모습을 내게 한다.</summary>
        /// <param name="skill">쓴 스킬, 기물 능력이면 null</param>
        /// <param name="context">발동 정보</param>
        private static void ShowHit(SkillData skill, TriggerContext context)
        {
            if (skill == null) return;
            foreach (IStatusTarget receiver in context.Receivers) if (receiver is Unit unit && UnitArmy.IsFighting(unit)) unit.Caster?.ShowHit(skill);
        }

        /// <summary>효과가 다시 돌리라고 한 대결 시작 능력을 한 단계 깊은 연쇄로 발동한다.</summary>
        private void FireReplays()
        {
            while (isActive && triggerList.TryTakeReplay(out RunningTrigger replay)) TryFire(replay, new DuelEvent(ETrigger.DuelStart, replay.Team.Side, null, Vector3.zero), DuelEventQueue.ApplyingDepth + 1);
        }

        /// <summary>이 발동을 "능력 발동"으로 세는지 확인한다 (보이는 능력만, 능력 발동에 반응한 능력은 끝없이 이어지지 않게 뺀다).</summary>
        /// <param name="runningTrigger">발동한 능력</param>
        /// <returns>능력 발동으로 세는지</returns>
        private static bool CountsAsActivation(RunningTrigger runningTrigger)
        {
            return runningTrigger.IsShown && runningTrigger.Ability.Trigger != ETrigger.Activated;
        }

        /// <summary>발동한 기물을 튀기고 화면에 알린다.</summary>
        /// <param name="runningTrigger">발동한 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        private void ShowFired(RunningTrigger runningTrigger, DuelEvent duelEvent)
        {
            CastleController castleController = runningTrigger.Team.CastleController;
            PartBody body = castleController != null ? castleController.FindBody(runningTrigger.Owner) : null;   // 판자는 몸이 없다
            if (body != null && duelEvent.Trigger != ETrigger.Hit) CastleAnimationController.PlayTrigger(body);
            OnFired?.Invoke(runningTrigger.Team.Side, runningTrigger.Owner, runningTrigger.Ability);
        }

        #endregion

        #region 발동 정보 만들기

        /// <summary>발동 정보를 만든다 (종족 특성은 남은 기물을 자리로 쓴다).</summary>
        /// <param name="runningTrigger">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <param name="targets">효과를 받을 기물, 아직 모르면 null</param>
        /// <returns>발동 정보</returns>
        private TriggerContext CreateContext(RunningTrigger runningTrigger, DuelEvent duelEvent, IReadOnlyList<PartBody> targets)
        {
            DuelTeam team = runningTrigger.Team;
            return new TriggerContext(DuelEventQueue, triggerList, team, OpponentOf(team), AnchorOf(runningTrigger), duelEvent, targets, runningTrigger.FindReceivers(OpponentOf(team), duelEvent, targets), runningTrigger.FiredCount, runningTrigger.Scale);
        }

        /// <summary>그 진영의 상대 진영을 구한다.</summary>
        /// <param name="team">한쪽 진영</param>
        /// <returns>상대 진영</returns>
        private DuelTeam OpponentOf(DuelTeam team)
        {
            return teams[1 - (int)team.Side];
        }

        /// <summary>능력이 자리로 쓸 기물을 구한다 (기물 능력은 그 기물, 종족 특성은 남은 기물).</summary>
        /// <param name="runningTrigger">능력</param>
        /// <returns>자리로 쓸 기물, 남은 기물이 없으면 null</returns>
        private static PlacedPart AnchorOf(RunningTrigger runningTrigger)
        {
            return runningTrigger.Owner ?? FindAnchor(runningTrigger.Team.Layout);
        }

        /// <summary>종족 특성이 병사를 부를 자리로 쓸 기물을 찾는다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <returns>기물, 없으면 null</returns>
        private static PlacedPart FindAnchor(CastleLayout layout)
        {
            foreach (PlacedPart part in layout.Placed) if (!part.Data.IsPlank) return part;
            return null;
        }

        #endregion
    }
}
