using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 대결 사건을 받아 조건이 맞는 두 진영의 카드 능력과 종족 패시브를 발동한다, 사건은 조금 뒤에 처리해 연쇄가 차례로 보인다
    public class AbilityRunner
    {
        private const int MAX_DEPTH = 8;            // 효과가 일으킨 사건이 이어질 수 있는 단계 수
        private const float CHAIN_DELAY = 0.05f;    // 사건이 일어나고 능력이 발동할 때까지 시간 (초)

        // 대결 중인 능력 하나의 진행 상태
        private class Entry
        {
            public EDuelSide Side;
            public PlacedPart Owner;   // 능력을 가진 부품, 종족 패시브면 null
            public CardAbility Ability;
            public int Every;
            public double Scale;
            public int Count;   // 마지막 발동 뒤 쌓인 사건 수
            public int Times;   // 이번 대결에서 발동한 횟수
        }

        private readonly WagonLayout[] layouts = new WagonLayout[2];   // EDuelSide 순서
        private readonly RunnerWagon[] wagons = new RunnerWagon[2];
        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<PlacedPart> targets = new List<PlacedPart>();   // 이번 발동의 효과를 받을 부품

        private readonly Queue<(DuelEvent duelEvent, int depth, float due)> pending = new Queue<(DuelEvent duelEvent, int depth, float due)>();
        private int applyingDepth = -1;   // 지금 적용 중인 효과의 단계, 적용 중이 아니면 -1
        private float clock;
        private bool active;

        /// <summary>두 진영의 능력을 모으고 대결 시작을 알린다.</summary>
        /// <param name="playerLayout">플레이어 마차 조립</param>
        /// <param name="playerWagon">플레이어 마차</param>
        /// <param name="enemyLayout">적 마차 조립</param>
        /// <param name="enemyWagon">적 마차</param>
        /// <param name="playerPassives">플레이어 종족 패시브, 없으면 null</param>
        /// <param name="enemyPassives">적 종족 패시브, 없으면 null</param>
        public void Begin(WagonLayout playerLayout, RunnerWagon playerWagon, WagonLayout enemyLayout, RunnerWagon enemyWagon, IReadOnlyList<CardAbility> playerPassives = null, IReadOnlyList<CardAbility> enemyPassives = null)
        {
            End();
            active = true;
            clock = 0f;
            AddSide(EDuelSide.Player, playerLayout, playerWagon, playerPassives);
            AddSide(EDuelSide.Enemy, enemyLayout, enemyWagon, enemyPassives);
            Raise(new DuelEvent(ETrigger.DuelStart, EDuelSide.Player, null, Vector3.zero));
            Raise(new DuelEvent(ETrigger.DuelStart, EDuelSide.Enemy, null, Vector3.zero));
        }

        /// <summary>남은 사건을 버리고 이번 대결에만 쓰는 강화를 지운다.</summary>
        public void End()
        {
            active = false;
            pending.Clear();
            entries.Clear();
            for (int i = 0; i < layouts.Length; i++)
            {
                if (layouts[i] != null) foreach (PlacedPart part in layouts[i].Placed) part.ClearDuel();
                layouts[i] = null;
                wagons[i] = null;
            }
        }

        /// <summary>사건을 대기열에 넣는다 (효과가 일으킨 사건이 너무 깊게 이어지면 버린다).</summary>
        /// <param name="duelEvent">일어난 사건</param>
        public void Raise(DuelEvent duelEvent)
        {
            if (!active || applyingDepth + 1 > MAX_DEPTH) return;
            pending.Enqueue((duelEvent, applyingDepth + 1, clock + CHAIN_DELAY));
        }

        /// <summary>때가 된 사건을 처리하고 시간이 정해진 강화를 줄인다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!active) return;
            clock += deltaTime;
            while (pending.Count > 0 && pending.Peek().due <= clock)
            {
                (DuelEvent duelEvent, int depth, float _) = pending.Dequeue();
                Handle(duelEvent, depth);
            }
            for (int i = 0; i < layouts.Length && active; i++)
            {
                bool expired = false;
                foreach (PlacedPart part in layouts[i].Placed) expired |= part.Boosts.Tick(deltaTime);
                if (expired && wagons[i] != null) wagons[i].RefreshStats();
            }
        }

        /// <summary>한 진영에 놓인 부품의 능력과 종족 패시브를 모은다.</summary>
        /// <param name="side">진영</param>
        /// <param name="layout">마차 조립</param>
        /// <param name="wagon">마차</param>
        /// <param name="passives">종족 패시브, 없으면 null</param>
        private void AddSide(EDuelSide side, WagonLayout layout, RunnerWagon wagon, IReadOnlyList<CardAbility> passives)
        {
            layouts[(int)side] = layout;
            wagons[(int)side] = wagon;
            if (passives != null) foreach (CardAbility passive in passives) entries.Add(new Entry { Side = side, Ability = passive, Every = passive.GetEvery(1), Scale = 1d });
            foreach (PlacedPart part in layout.Placed)
            {
                foreach (CardAbility ability in part.Data.Abilities)
                {
                    if (ability.Effect != null) entries.Add(new Entry { Side = side, Owner = part, Ability = ability, Every = ability.GetEvery(part.Level), Scale = part.LevelScale });
                }
            }
        }

        /// <summary>사건에 맞는 능력의 횟수를 세고 다 찬 것을 발동한다.</summary>
        /// <param name="duelEvent">처리할 사건</param>
        /// <param name="depth">사건의 연쇄 단계</param>
        private void Handle(DuelEvent duelEvent, int depth)
        {
            for (int i = 0; i < entries.Count; i++)   // 효과로 대결이 끝나면 목록이 비어 멈춘다
            {
                Entry entry = entries[i];
                int maxTimes = entry.Ability.MaxTimes;
                if ((maxTimes > 0 && entry.Times >= maxTimes) || !Matches(entry, duelEvent)) continue;
                entry.Count++;
                if (entry.Count < entry.Every) continue;
                entry.Count = 0;
                entry.Times++;
                Activate(entry, duelEvent, depth);
            }
        }

        /// <summary>능력이 그 사건에 반응하는지 확인한다 (부서진 부품은 자기가 부서진 사건에만 반응한다).</summary>
        /// <param name="entry">능력</param>
        /// <param name="duelEvent">사건</param>
        /// <returns>반응하는지</returns>
        private static bool Matches(Entry entry, DuelEvent duelEvent)
        {
            CardAbility ability = entry.Ability;
            if (ability.Trigger != duelEvent.Trigger) return false;
            if (entry.Owner != null && entry.Owner.IsBroken && (duelEvent.Trigger != ETrigger.Broken || duelEvent.Part != entry.Owner)) return false;
            bool ours = duelEvent.Side == entry.Side;
            if (ability.TriggerSide != ETriggerSide.Both && ours != (ability.TriggerSide == ETriggerSide.Ours)) return false;
            if (duelEvent.Part != null && !IsKind(ability.TriggerKinds, duelEvent.Part.Data.Kind)) return false;
            return !ours || entry.Owner == null || duelEvent.Part == null || WagonLayout.IsInArea(entry.Owner, duelEvent.Part, ability.TriggerArea);
        }

        /// <summary>효과를 받을 남은 부품을 모아 효과를 주고 발동한 부품을 튀긴다.</summary>
        /// <param name="entry">발동할 능력</param>
        /// <param name="duelEvent">발동시킨 사건</param>
        /// <param name="depth">연쇄 단계</param>
        private void Activate(Entry entry, DuelEvent duelEvent, int depth)
        {
            int side = (int)entry.Side;
            PlacedPart owner = entry.Owner ?? FindAnchor(layouts[side]);
            if (owner == null) return;
            targets.Clear();
            foreach (PlacedPart part in layouts[side].Placed)
            {
                if (part.IsBroken || part.Data.Kind == EWagonPartKind.Plank) continue;
                if (IsKind(entry.Ability.TargetKinds, part.Data.Kind) && WagonLayout.IsInArea(owner, part, entry.Ability.TargetArea)) targets.Add(part);
            }
            if (wagons[side] != null && entry.Owner != null && duelEvent.Trigger != ETrigger.Hit) wagons[side].PlayTrigger(entry.Owner);
            applyingDepth = depth;
            entry.Ability.Effect.Apply(new AbilityContext(wagons[side], wagons[1 - side], owner, duelEvent.Part, targets, duelEvent.Position, duelEvent.Target, entry.Scale));
            applyingDepth = -1;
        }

        /// <summary>종족 패시브가 병사를 부를 자리로 쓸 남은 부품을 찾는다 (성 먼저).</summary>
        /// <param name="layout">조립 모델</param>
        /// <returns>남은 부품, 없으면 null</returns>
        private static PlacedPart FindAnchor(WagonLayout layout)
        {
            PlacedPart anchor = null;
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.IsBroken || part.Data.Kind == EWagonPartKind.Plank) continue;
                if (anchor == null || part.Data.Kind == EWagonPartKind.Castle) anchor = part;
            }
            return anchor;
        }

        /// <summary>목록에 있는 종류인지 확인한다 (목록이 비면 모두 맞다).</summary>
        /// <param name="kinds">받을 종류, 비었으면 전부</param>
        /// <param name="kind">확인할 종류</param>
        /// <returns>받는지</returns>
        private static bool IsKind(IReadOnlyList<EWagonPartKind> kinds, EWagonPartKind kind)
        {
            foreach (EWagonPartKind item in kinds) if (item == kind) return true;
            return kinds.Count == 0;
        }
    }
}
