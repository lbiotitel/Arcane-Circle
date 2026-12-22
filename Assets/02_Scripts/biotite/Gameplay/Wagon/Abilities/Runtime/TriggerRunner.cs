using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 사건과 시간을 흘려보내며 발동할 때가 된 능력의 효과를 차례로 낸다 (발동할지는 RunningTrigger가 정한다)
    public class TriggerRunner
    {
        public DuelEventQueue Events { get; }     // 두 마차와 효과가 사건을 넣는 줄
        public float Clock => Events.Clock;   // 대결이 시작되고 지난 시간 (초)

        private readonly DuelTeam[] teams = new DuelTeam[2];   // EDuelSide 순서
        private readonly TriggerList abilities = new TriggerList();
        private readonly List<(RunningTrigger ability, DuelEvent duelEvent, int depth, float due)> delayed = new List<(RunningTrigger ability, DuelEvent duelEvent, int depth, float due)>();   // 늦게 나올 효과
        private bool isActive;

        public event Action<EDuelSide, PlacedPart, TriggerAbility> OnFired;   // 기물 능력이 발동함 (진영, 기물, 능력)

        /// <summary>사건을 꺼낼 줄을 받는다.</summary>
        /// <param name="events">대결의 사건 줄</param>
        public TriggerRunner(DuelEventQueue events)
        {
            Events = events;
        }

        /// <summary>두 진영의 능력을 모으고 대결 시작을 알린다.</summary>
        /// <param name="player">플레이어 쪽</param>
        /// <param name="enemy">적 쪽</param>
        public void Begin(DuelTeam player, DuelTeam enemy)
        {
            End();
            isActive = true;
            Events.Open();
            teams[0] = player;
            teams[1] = enemy;
            player.Layout.Passives.SetRival(enemy.Layout.Board);
            enemy.Layout.Passives.SetRival(player.Layout.Board);
            foreach (DuelTeam team in teams) team.BeginDuel();
            foreach (DuelTeam team in teams) abilities.AddTeam(team);
            foreach (DuelTeam team in teams) Events.Raise(new DuelEvent(ETrigger.DuelStart, team.Side, null, Vector3.zero));
        }

        /// <summary>남은 사건과 능력을 버리고 이번 대결에만 쓰는 강화를 지운다.</summary>
        public void End()
        {
            isActive = false;
            Events.Close();
            delayed.Clear();
            abilities.Clear();
            for (int i = 0; i < teams.Length; i++)
            {
                teams[i]?.EndDuel();
                teams[i] = null;
            }
        }

        /// <summary>때가 된 사건과 효과를 처리하고 시간으로 세는 능력과 강화를 잰다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!isActive) return;
            Events.Advance(deltaTime);
            while (Events.TryTake(out DuelEvent duelEvent, out int depth)) Handle(duelEvent, depth);
            TickDelayed();
            TickTimers(deltaTime);
            for (int i = 0; i < teams.Length && isActive; i++) teams[i].TickBoosts(deltaTime);
        }

        /// <summary>사건에 맞는 능력이 세게 하고 다 찬 것을 발동한다.</summary>
        /// <param name="duelEvent">처리할 사건</param>
        /// <param name="depth">사건의 연쇄 단계</param>
        private void Handle(DuelEvent duelEvent, int depth)
        {
            for (int i = 0; i < abilities.Count; i++)   // 효과로 대결이 끝나면 목록이 비어 멈춘다
            {
                RunningTrigger ability = abilities[i];
                if (!ability.ReactsTo(duelEvent) || !ability.Ability.Condition.IsMet(CreateContext(ability, duelEvent, null))) continue;
                double amount = ability.Ability.IsAmountBased ? duelEvent.Amount : GetTimes(duelEvent);
                if (ability.TryCount(amount, depth > 0, Clock)) TryFire(ability, duelEvent, depth);
            }
        }

        /// <summary>때가 된 늦은 효과를 낸다.</summary>
        private void TickDelayed()
        {
            for (int i = 0; i < delayed.Count && isActive; i++)
            {
                (RunningTrigger ability, DuelEvent duelEvent, int depth, float due) = delayed[i];
                if (due > Clock) continue;
                delayed.RemoveAt(i--);
                Apply(ability, duelEvent, depth);
            }
        }

        /// <summary>시간으로 세는 능력을 재고 다 된 것을 발동한다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        private void TickTimers(float deltaTime)
        {
            for (int i = 0; i < abilities.Count && isActive; i++)
            {
                RunningTrigger ability = abilities[i];
                if (ability.TickTime(deltaTime)) TryFire(ability, new DuelEvent(ability.Ability.Trigger, ability.Team.Side, ability.Owner, ability.GetPosition()), 0);
            }
        }

        /// <summary>조건·확률·골드를 확인하고 효과를 바로 또는 늦게 낸다.</summary>
        /// <param name="ability">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void TryFire(RunningTrigger ability, DuelEvent duelEvent, int depth)
        {
            TriggerContext context = CreateContext(ability, duelEvent, null);
            TriggerCondition condition = ability.Ability.Condition;
            if (context.Owner == null || !condition.IsMet(context) || !condition.TryPay(context)) return;
            ability.MarkFired(duelEvent);
            if (ability.Ability.Delay > 0f) delayed.Add((ability, duelEvent, depth, Clock + ability.Ability.Delay));
            else Apply(ability, duelEvent, depth);
        }

        /// <summary>발동한 기물을 튀기고 효과들을 차례로 준 뒤 능력이 발동했다고 알린다.</summary>
        /// <param name="ability">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void Apply(RunningTrigger ability, DuelEvent duelEvent, int depth)
        {
            PlacedPart center = AnchorOf(ability);
            if (center == null) return;
            TriggerContext context = CreateContext(ability, duelEvent, ability.FindTargets(center, duelEvent.Part));
            if (ability.IsShown) ShowFired(ability, duelEvent);
            int previousDepth = Events.ApplyingDepth;
            Events.ApplyingDepth = ability.Ability.IsAction ? -1 : depth;   // 본 행동이 일으킨 사건은 연쇄로 치지 않는다
            foreach (TriggerEffect effect in ability.Ability.Effects) if (isActive) effect.Run(context);
            FireReplays();
            if (isActive && CountsAsActivation(ability)) Events.Raise(new DuelEvent(ETrigger.Activated, ability.Team.Side, ability.Owner, duelEvent.Position));
            Events.ApplyingDepth = previousDepth;
        }

        /// <summary>효과가 다시 돌리라고 한 대결 시작 능력을 한 단계 깊은 연쇄로 발동한다.</summary>
        private void FireReplays()
        {
            while (isActive && abilities.TryTakeReplay(out RunningTrigger replay)) TryFire(replay, new DuelEvent(ETrigger.DuelStart, replay.Team.Side, null, Vector3.zero), Events.ApplyingDepth + 1);
        }

        /// <summary>이 발동을 "능력 발동"으로 세는지 확인한다 (보이는 능력만, 본 행동과 능력 발동에 반응한 능력은 끝없이 이어지지 않게 뺀다).</summary>
        /// <param name="ability">발동한 능력</param>
        /// <returns>능력 발동으로 세는지</returns>
        private static bool CountsAsActivation(RunningTrigger ability)
        {
            return ability.IsShown && !ability.Ability.IsAction && ability.Ability.Trigger != ETrigger.Activated;
        }

        /// <summary>발동한 기물을 튀기고 화면에 알린다.</summary>
        /// <param name="ability">발동한 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        private void ShowFired(RunningTrigger ability, DuelEvent duelEvent)
        {
            WagonController wagon = ability.Team.Wagon;
            if (wagon != null && duelEvent.Trigger != ETrigger.Hit) wagon.Animation.PlayTrigger(wagon.FindBody(ability.Owner));
            OnFired?.Invoke(ability.Team.Side, ability.Owner, ability.Ability);
        }

        /// <summary>발동 정보를 만든다 (종족 특성은 남은 기물을 자리로 쓴다).</summary>
        /// <param name="ability">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <param name="targets">효과를 받을 기물, 아직 모르면 null</param>
        /// <returns>발동 정보</returns>
        private TriggerContext CreateContext(RunningTrigger ability, DuelEvent duelEvent, IReadOnlyList<PartBody> targets)
        {
            DuelTeam team = ability.Team;
            return new TriggerContext(Events, abilities, team, OpponentOf(team), AnchorOf(ability), duelEvent, targets, ability.FindReceivers(duelEvent, targets), ability.Scale);
        }

        /// <summary>그 진영의 상대 진영을 구한다.</summary>
        /// <param name="team">한쪽 진영</param>
        /// <returns>상대 진영</returns>
        private DuelTeam OpponentOf(DuelTeam team)
        {
            return teams[1 - (int)team.Side];
        }

        /// <summary>능력이 자리로 쓸 기물을 구한다 (기물 능력은 그 기물, 종족 특성은 남은 기물).</summary>
        /// <param name="ability">능력</param>
        /// <returns>자리로 쓸 기물, 남은 기물이 없으면 null</returns>
        private static PlacedPart AnchorOf(RunningTrigger ability)
        {
            return ability.Owner ?? FindAnchor(ability.Team.Layout);
        }

        /// <summary>사건 하나를 몇 번으로 셀지 구한다 (대결이 오래되면 우리 병사 죽음을 2명으로 세는 기물).</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>셀 횟수</returns>
        private double GetTimes(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger != ETrigger.UnitDied) return 1d;
            double after = teams[(int)duelEvent.Side].Layout.Passives.SumStat(EStatType.DeathDouble);
            return after > 0d && Clock >= after ? 2d : 1d;
        }

        /// <summary>종족 특성이 병사를 부를 자리로 쓸 남은 기물을 찾는다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <returns>남은 기물, 없으면 null</returns>
        private static PlacedPart FindAnchor(WagonLayout layout)
        {
            foreach (PlacedPart part in layout.Placed) if (part.IsIntact) return part;
            return null;
        }
    }
}
