using System;
using System.Collections.Generic;
using Stats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 사건 줄에서 하나씩 꺼내 조건이 맞는 두 진영의 기물 능력과 종족 패시브를 발동한다
    public class AbilityRunner
    {
        private const float CHAIN_COOLDOWN = 0.5f;    // 다른 능력이 일으킨 사건으로 같은 능력이 다시 발동할 때까지 시간 (초)

        // 대결 중인 능력 하나의 진행 상태
        private class Entry
        {
            public EDuelSide Side;
            public PlacedPart Owner;   // 능력을 가진 기물, 종족 패시브면 null
            public PieceAbility Ability;
            public float Every;
            public double Scale;
            public double Count;   // 마지막 발동 뒤 쌓인 사건 수나 양
            public int Times;      // 이번 대결에서 발동한 횟수
            public float ChainReady;   // 연쇄로 다시 발동할 수 있는 시각
            public readonly Dictionary<object, int> SourceTimes = new Dictionary<object, int>();   // 사건을 일으킨 기물이나 병사마다 발동한 횟수
        }

        public DuelEvents Events { get; }   // 두 마차와 효과가 사건을 넣는 줄
        public float Clock => Events.Clock;   // 대결이 시작되고 지난 시간 (초)

        private readonly DuelTeam[] teams = new DuelTeam[2];   // EDuelSide 순서
        private readonly List<Entry> entries = new List<Entry>();

        private readonly List<(Entry entry, DuelEvent duelEvent, int depth, float due)> delayed = new List<(Entry entry, DuelEvent duelEvent, int depth, float due)>();   // 늦게 나올 효과
        private bool active;

        public event Action<EDuelSide, PlacedPart, PieceAbility> OnFired;   // 기물 능력이 발동함 (진영, 기물, 능력)

        /// <summary>사건을 꺼낼 줄을 받는다.</summary>
        /// <param name="events">대결의 사건 줄</param>
        public AbilityRunner(DuelEvents events)
        {
            Events = events;
        }

        /// <summary>두 진영의 능력을 모으고 대결 시작을 알린다.</summary>
        /// <param name="player">플레이어 쪽</param>
        /// <param name="enemy">적 쪽</param>
        public void Begin(DuelTeam player, DuelTeam enemy)
        {
            End();
            active = true;
            Events.Open();
            teams[0] = player;
            teams[1] = enemy;
            player.Layout.Rules.SetRival(enemy.Layout.Board);
            enemy.Layout.Rules.SetRival(player.Layout.Board);
            foreach (DuelTeam team in teams)
            {
                if (team.Wagon != null) team.Wagon.WagonStats.Refresh();
                foreach (PartBody body in team.Bodies)
                {
                    double kept = body.Part.KeptShield;
                    body.Part.KeptShield = 0d;
                    body.AddShield(kept);
                }
            }
            AddSide(EDuelSide.Player);
            AddSide(EDuelSide.Enemy);
            Events.Raise(new DuelEvent(ETrigger.DuelStart, EDuelSide.Player, null, Vector3.zero));
            Events.Raise(new DuelEvent(ETrigger.DuelStart, EDuelSide.Enemy, null, Vector3.zero));
        }

        /// <summary>남은 사건을 버리고 이번 대결에만 쓰는 강화를 지운다.</summary>
        public void End()
        {
            active = false;
            Events.Close();
            delayed.Clear();
            entries.Clear();
            for (int i = 0; i < teams.Length; i++)
            {
                if (teams[i] == null) continue;
                foreach (PlacedPart part in teams[i].Layout.Placed) part.ClearDuel();
                if (teams[i].Wagon != null) teams[i].Wagon.WagonStats.Boosts.ClearDuel();
                teams[i].Layout.Rules.SetRival(null);
                teams[i] = null;
            }
        }

        /// <summary>때가 된 사건과 효과를 처리하고 시간으로 세는 능력과 강화를 잰다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!active) return;
            Events.Advance(deltaTime);
            while (Events.TryTake(out DuelEvent duelEvent, out int depth)) Handle(duelEvent, depth);
            TickDelayed();
            TickTimers(deltaTime);
            for (int i = 0; i < teams.Length && active; i++)
            {
                bool expired = teams[i].Wagon != null && teams[i].Wagon.WagonStats.Boosts.Tick(deltaTime);
                foreach (PlacedPart part in teams[i].Layout.Placed) expired |= part.Boosts.Tick(deltaTime);
                if (expired && teams[i].Wagon != null) teams[i].Wagon.WagonStats.Refresh();
            }
        }

        /// <summary>폭발이 터진 것을 세고 사건으로 알린다.</summary>
        /// <param name="team">터뜨린 쪽</param>
        /// <param name="owner">터뜨린 기물</param>
        /// <param name="point">터진 자리</param>
        /// <param name="power">피해 배율</param>
        public void NotifyBlast(DuelTeam team, PlacedPart owner, Vector3 point, double power)
        {
            team.BlastCount++;
            Events.Raise(new DuelEvent(ETrigger.Blasted, SideOf(team), owner, point, null, 1d, default, power));
        }

        /// <summary>다른 기물의 능력을 이번 대결 동안 이어받는다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">이어받을 기물</param>
        /// <param name="from">능력을 가진 기물</param>
        /// <param name="multiplier">이어받은 능력의 배율</param>
        public void Inherit(DuelTeam team, PlacedPart owner, PlacedPart from, double multiplier)
        {
            foreach (PieceAbility ability in from.Data.Abilities) if (!ability.IsAction) AddEntry(SideOf(team), owner, ability, from.Rules.Power * multiplier);
        }

        /// <summary>그 편의 그 종류 기물이 가진 "N번마다" 능력의 횟수를 채운다.</summary>
        /// <param name="team">채울 쪽</param>
        /// <param name="kind">기물 종류</param>
        /// <param name="amount">채울 횟수</param>
        public void Charge(DuelTeam team, EWagonPartKind kind, double amount)
        {
            EDuelSide side = SideOf(team);
            foreach (Entry entry in entries) if (entry.Side == side && entry.Owner != null && entry.Owner.Data.Kind == kind && entry.Ability.Trigger != ETrigger.Timer && !entry.Ability.CountsAmount) entry.Count += amount;
        }

        /// <summary>그 기물의 본 행동(막사 소환)을 기다린 시간을 더하거나 뺀다.</summary>
        /// <param name="part">기물</param>
        /// <param name="seconds">더할 시간 (초), 음수면 늦춘다</param>
        public void Hasten(PlacedPart part, double seconds)
        {
            foreach (Entry entry in entries) if (entry.Owner == part && entry.Ability.IsAction) entry.Count += seconds;
        }

        /// <summary>사건 하나를 몇 번으로 셀지 구한다 (대결이 오래되면 우리 병사 죽음을 2명으로 세는 기물).</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>셀 횟수</returns>
        private double Weight(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger != ETrigger.UnitDied) return 1d;
            double after = teams[(int)duelEvent.Side].Layout.Rules.SumStat(EStatType.DeathDouble);
            return after > 0d && Clock >= after ? 2d : 1d;
        }

        /// <summary>기물들의 대결 시작 능력을 다시 발동한다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="bodies">다시 발동할 기물</param>
        public void ReplayStart(DuelTeam team, IReadOnlyList<PartBody> bodies)
        {
            DuelEvent start = new DuelEvent(ETrigger.DuelStart, SideOf(team), null, Vector3.zero);
            foreach (PartBody body in bodies)
                for (int i = 0; i < entries.Count; i++) if (entries[i].Owner == body.Part && entries[i].Ability.Trigger == ETrigger.DuelStart) TryFire(entries[i], start, Events.ApplyingDepth + 1);
        }

        /// <summary>그쪽의 진영을 구한다.</summary>
        /// <param name="team">한쪽</param>
        /// <returns>진영</returns>
        public EDuelSide SideOf(DuelTeam team)
        {
            return teams[0] == team ? EDuelSide.Player : EDuelSide.Enemy;
        }

        /// <summary>한 진영에 놓인 기물의 능력과 종족 패시브를 모은다.</summary>
        /// <param name="side">진영</param>
        private void AddSide(EDuelSide side)
        {
            DuelTeam team = teams[(int)side];
            if (team.Passives != null) foreach (PieceAbility passive in team.Passives) AddEntry(side, null, passive, 1d);
            foreach (PlacedPart part in team.Layout.Placed)
            {
                foreach (PieceAbility ability in part.Data.Abilities) if (!ability.IsAction) AddEntry(side, part, ability, part.Rules.Power);
                if (part.Rules.Model != null) foreach (PieceAbility ability in part.Rules.Model.Data.Abilities) if (!ability.IsAction) AddEntry(side, part, ability, part.Rules.Power);
                PieceAbility action = part.Data.Kind == EWagonPartKind.Barracks ? part.UnitPiece?.Action : null;   // 다른 막사를 따라 하면 그 막사의 소환만 한다
                if (action != null) AddEntry(side, part, action, part.Rules.Power);
                List<PieceAbility> borrowed = new List<PieceAbility>();   // 걸린 효과가 빌려 준 능력
                part.Rules.CollectAbilities(part, team.Layout.Board, borrowed);
                foreach (PieceAbility ability in borrowed) AddEntry(side, part, ability, part.Rules.Power);
            }
        }

        /// <summary>능력 하나를 대결 목록에 넣는다.</summary>
        /// <param name="side">진영</param>
        /// <param name="owner">능력을 가진 기물, 종족 패시브면 null</param>
        /// <param name="ability">능력</param>
        /// <param name="scale">수치 배율</param>
        private void AddEntry(EDuelSide side, PlacedPart owner, PieceAbility ability, double scale)
        {
            if (ability.Effects.Count == 0) return;
            float every = ability.Every;
            if (owner != null && !ability.CountsAmount && every > 2f) every = Mathf.Max(2f, every - (float)owner.Rules.Get(EStatType.CountCut));
            entries.Add(new Entry { Side = side, Owner = owner, Ability = ability, Every = every, Scale = scale, Count = ability.IsAction ? every : 0d });   // 본 행동은 시작하자마자 한 번 한다
        }

        /// <summary>때가 된 늦은 효과를 낸다.</summary>
        private void TickDelayed()
        {
            for (int i = 0; i < delayed.Count && active; i++)
            {
                (Entry entry, DuelEvent duelEvent, int depth, float due) = delayed[i];
                if (due > Clock) continue;
                delayed.RemoveAt(i--);
                Apply(entry, duelEvent, depth);
            }
        }

        /// <summary>시간으로 세는 능력을 잰다 (가득 찬 행동력은 끊기면 처음부터 센다).</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        private void TickTimers(float deltaTime)
        {
            for (int i = 0; i < entries.Count && active; i++)
            {
                Entry entry = entries[i];
                if (entry.Ability.IsAction)
                {
                    TickAction(entry, deltaTime);
                    continue;
                }
                ETrigger trigger = entry.Ability.Trigger;
                if (trigger != ETrigger.Timer && trigger != ETrigger.EnergyFull) continue;
                if (IsSilent(entry) || IsSpent(entry, null)) continue;
                if (trigger == ETrigger.EnergyFull && !teams[(int)entry.Side].Wagon.WagonEntity.Energy.IsFull)
                {
                    entry.Count = 0d;
                    continue;
                }
                entry.Count += deltaTime;
                if (entry.Count < entry.Every) continue;
                entry.Count -= entry.Every;
                PartBody body = entry.Owner != null ? teams[(int)entry.Side].FindBody(entry.Owner) : null;
                TryFire(entry, new DuelEvent(trigger, entry.Side, entry.Owner, body != null ? body.Position : Vector3.zero), 0);
            }
        }

        /// <summary>행동력을 나눠 낸 만큼 본 행동을 준비하고 다 되면 발동한다 (부서진 동안은 되살아날 때 바로 하게 채워 둔다).</summary>
        /// <param name="entry">본 행동</param>
        /// <param name="deltaTime">지난 시간 (초)</param>
        private void TickAction(Entry entry, float deltaTime)
        {
            if (entry.Owner.Duel.IsBroken)
            {
                entry.Count = entry.Every;
                return;
            }
            DuelTeam team = teams[(int)entry.Side];
            float interval = entry.Every * Mathf.Max(0.2f, 1f - (float)entry.Owner.Rules.Get(EStatType.SpawnHaste));
            PartBody body = team.FindBody(entry.Owner);
            float step = body != null ? deltaTime * (float)body.Stats.GetValue(EStatType.ActionSpeed) : deltaTime;
            if (entry.Count < interval && TryPay(team, entry, step)) entry.Count += step;
            if (entry.Count < interval) return;
            entry.Count = 0d;
            TryFire(entry, new DuelEvent(ETrigger.Timer, entry.Side, entry.Owner, body != null ? body.Position : Vector3.zero), 0);
        }

        /// <summary>본 행동을 준비할 만큼 마차의 행동력을 나눠 낸다.</summary>
        /// <param name="team">행동력을 낼 쪽, 마차 모형이 없으면 내지 않는다</param>
        /// <param name="entry">본 행동</param>
        /// <param name="step">준비할 시간 (초)</param>
        /// <returns>냈는지 (모자라면 준비가 멈춘다)</returns>
        private static bool TryPay(DuelTeam team, Entry entry, float step)
        {
            if (team.Wagon == null) return true;
            Wagon wagon = team.Wagon.WagonEntity;
            return wagon.Energy.TrySpend(entry.Ability.EnergyCost / entry.Every * wagon.Stats.GetValue(EStatType.EnergyCost) * step);
        }

        /// <summary>사건에 맞는 능력의 횟수를 세고 다 찬 것을 발동한다.</summary>
        /// <param name="duelEvent">처리할 사건</param>
        /// <param name="depth">사건의 연쇄 단계</param>
        private void Handle(DuelEvent duelEvent, int depth)
        {
            for (int i = 0; i < entries.Count; i++)   // 효과로 대결이 끝나면 목록이 비어 멈춘다
            {
                Entry entry = entries[i];
                if (IsSpent(entry, SourceOf(entry.Ability, duelEvent)) || !Matches(entry, duelEvent) || !entry.Ability.Condition.IsMet(CreateContext(entry, duelEvent, null))) continue;
                entry.Count += entry.Ability.CountsAmount ? duelEvent.Amount : Weight(duelEvent);
                if (entry.Count < entry.Every || (depth > 0 && !entry.Ability.IsQuiet && Clock < entry.ChainReady)) continue;   // 조용한 능력은 한꺼번에 나온 병사 모두에게 간다
                entry.Count = entry.Ability.CountsAmount ? entry.Count - entry.Every : 0d;
                entry.ChainReady = Clock + CHAIN_COOLDOWN;
                TryFire(entry, duelEvent, depth);
            }
        }

        /// <summary>기물이 부서졌거나 봉인되어 능력을 쓰지 못하는지 확인한다.</summary>
        /// <param name="entry">능력</param>
        /// <returns>못 쓰는지</returns>
        private static bool IsSilent(Entry entry)
        {
            return entry.Owner != null && (entry.Owner.Duel.IsBroken || entry.Owner.Duel.Status.HasFlag(EStatusFlag.BlocksAbility));
        }

        /// <summary>대상에 그 상태이상이 걸려 있는지 확인한다 (부서진 기물은 부서질 때 걸려 있던 것으로 본다).</summary>
        /// <param name="target">대상</param>
        /// <param name="status">상태이상 종류</param>
        /// <returns>걸려 있는지</returns>
        private static bool HadStatus(IStatusTarget target, EStatus status)
        {
            if (target.Status.Has(status)) return true;
            return target is PartBody body && body.Hp <= 0d && target.Status.WasCleared(status);
        }

        /// <summary>대결마다 발동할 횟수를 다 썼는지 확인한다.</summary>
        /// <param name="entry">능력</param>
        /// <param name="source">사건을 일으킨 기물이나 병사, 없으면 null</param>
        /// <returns>다 썼는지</returns>
        private static bool IsSpent(Entry entry, object source)
        {
            int maxTimes = entry.Ability.MaxTimes;
            if (maxTimes == 0) return false;
            if ((!entry.Ability.TimesPerPart && !entry.Ability.TimesPerUnit) || source == null) return entry.Times >= maxTimes;
            return entry.SourceTimes.TryGetValue(source, out int times) && times >= maxTimes;
        }

        /// <summary>횟수 제한을 누구마다 셀지 구한다.</summary>
        /// <param name="ability">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <returns>병사마다 세면 때린 병사, 아니면 사건을 일으킨 기물</returns>
        private static object SourceOf(PieceAbility ability, DuelEvent duelEvent)
        {
            return ability.TimesPerUnit ? (object)duelEvent.Unit : duelEvent.Part;
        }

        /// <summary>능력이 그 사건에 반응하는지 확인한다 (부서진 기물은 자기가 부서진 사건에만 반응한다).</summary>
        /// <param name="entry">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <returns>반응하는지</returns>
        private static bool Matches(Entry entry, DuelEvent duelEvent)
        {
            PieceAbility ability = entry.Ability;
            if (ability.Trigger != duelEvent.Trigger) return false;
            if (IsSilent(entry) && (duelEvent.Trigger != ETrigger.Broken || duelEvent.Part != entry.Owner)) return false;
            bool ours = duelEvent.Side == entry.Side;
            if (ability.TriggerSide != ETriggerSide.Both && ours != (ability.TriggerSide == ETriggerSide.Ours)) return false;
            if (ability.FiltersStatus && (duelEvent.Trigger == ETrigger.StatusApplied ? duelEvent.Status != ability.TriggerStatus : duelEvent.Target == null || !HadStatus(duelEvent.Target, ability.TriggerStatus))) return false;
            if (duelEvent.Part != null && !PartFilter.Matches(duelEvent.Part.Data, ability.TriggerKinds, ability.TriggerTags)) return false;
            return !ours || entry.Owner == null || duelEvent.Part == null || PieceArea.IsInArea(entry.Owner, duelEvent.Part, ability.TriggerArea);
        }

        /// <summary>조건·확률·골드를 확인하고 효과를 바로 또는 늦게 낸다.</summary>
        /// <param name="entry">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void TryFire(Entry entry, DuelEvent duelEvent, int depth)
        {
            AbilityContext context = CreateContext(entry, duelEvent, null);
            if (context.Owner == null || !entry.Ability.Condition.IsMet(context) || !entry.Ability.Condition.TryPay(context)) return;
            entry.Times++;
            object source = SourceOf(entry.Ability, duelEvent);
            if (source != null) entry.SourceTimes[source] = entry.SourceTimes.TryGetValue(source, out int times) ? times + 1 : 1;
            if (entry.Ability.Delay > 0f) delayed.Add((entry, duelEvent, depth, Clock + entry.Ability.Delay));
            else Apply(entry, duelEvent, depth);
        }

        /// <summary>효과를 받을 남은 기물을 모아 효과들을 차례로 주고 발동한 기물을 튀긴다.</summary>
        /// <param name="entry">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void Apply(Entry entry, DuelEvent duelEvent, int depth)
        {
            List<PartBody> targets = new List<PartBody>();
            AbilityContext context = CreateContext(entry, duelEvent, targets);
            if (context.Owner == null) return;
            CollectTargets(entry.Ability, context.Team, context.Owner, duelEvent.Part, targets);
            bool shown = entry.Owner != null && !entry.Ability.IsQuiet;   // 조용한 능력은 들썩이지도 발동했다고 알리지도 않는다
            if (context.Wagon != null && shown && duelEvent.Trigger != ETrigger.Hit) context.Wagon.Animation.PlayTrigger(context.Wagon.FindBody(entry.Owner));
            if (shown) OnFired?.Invoke(entry.Side, entry.Owner, entry.Ability);
            int previousDepth = Events.ApplyingDepth;
            Events.ApplyingDepth = entry.Ability.IsAction ? -1 : depth;   // 본 행동이 일으킨 사건은 연쇄로 치지 않는다
            foreach (AbilityEffect effect in entry.Ability.Effects) if (active) effect.Run(context);
            if (active && shown && !entry.Ability.IsAction && entry.Ability.Trigger != ETrigger.Activated) Events.Raise(new DuelEvent(ETrigger.Activated, entry.Side, entry.Owner, duelEvent.Position));
            Events.ApplyingDepth = previousDepth;
        }

        /// <summary>발동 정보를 만든다 (종족 패시브는 성이나 남은 기물을 자리로 쓴다).</summary>
        /// <param name="entry">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <param name="targets">효과를 받을 기물, 아직 모르면 null</param>
        /// <returns>발동 정보</returns>
        private AbilityContext CreateContext(Entry entry, DuelEvent duelEvent, List<PartBody> targets)
        {
            DuelTeam team = teams[(int)entry.Side];
            IReadOnlyList<IStatusTarget> receivers = entry.Ability.TargetsUnit ? FindUnit(duelEvent) : targets;
            return new AbilityContext(this, team, teams[1 - (int)entry.Side], entry.Owner ?? FindAnchor(team.Layout), duelEvent, targets, receivers, entry.Scale);
        }

        /// <summary>사건을 일으킨 병사가 아직 살아 있으면 받을 목록에 담는다.</summary>
        /// <param name="duelEvent">사건</param>
        /// <returns>병사 하나, 없거나 쓰러졌으면 빈 목록</returns>
        private static IReadOnlyList<IStatusTarget> FindUnit(DuelEvent duelEvent)
        {
            Unit unit = duelEvent.Unit;
            return unit != null && !unit.IsDead ? new IStatusTarget[] { unit } : Array.Empty<IStatusTarget>();
        }

        /// <summary>효과를 받을 남은 기물을 모은다.</summary>
        /// <param name="ability">능력</param>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">능력을 가진 기물</param>
        /// <param name="source">사건을 일으킨 기물, 없으면 null</param>
        /// <param name="result">담을 목록</param>
        private static void CollectTargets(PieceAbility ability, DuelTeam team, PlacedPart owner, PlacedPart source, List<PartBody> result)
        {
            foreach (PartBody body in team.Bodies)
            {
                PlacedPart part = body.Part;
                if (ability.TargetsSource && part != source) continue;
                if (!part.Duel.IsBroken && PartFilter.Matches(part.Data, ability.TargetKinds, ability.TargetTags) && PieceArea.IsInArea(owner, part, ability.TargetArea)) result.Add(body);
            }
            if (!ability.TargetsOne || result.Count < 2) return;
            PartBody picked = result[Random.Range(0, result.Count)];
            result.Clear();
            result.Add(picked);
        }

        /// <summary>종족 패시브가 병사를 부를 자리로 쓸 남은 기물을 찾는다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <returns>남은 기물, 없으면 null</returns>
        private static PlacedPart FindAnchor(WagonLayout layout)
        {
            foreach (PlacedPart part in layout.Placed) if (!part.Duel.IsBroken && part.Data.Kind != EWagonPartKind.Plank) return part;
            return null;
        }
    }
}
