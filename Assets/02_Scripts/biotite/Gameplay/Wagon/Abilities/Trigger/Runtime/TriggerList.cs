using System.Collections.Generic;

namespace WagonSystem
{
    // 이번 대결에서 쓰는 모든 트리거 능력, 능력을 베끼거나 앞당기거나 다시 쓰는 효과가 여기에 부탁한다
    public class TriggerList
    {
        private readonly List<RunningTrigger> abilities = new List<RunningTrigger>();
        private readonly Queue<RunningTrigger> replays = new Queue<RunningTrigger>();   // 다시 발동해 달라고 부탁받은 능력

        public int Count => abilities.Count;
        public RunningTrigger this[int index] => abilities[index];

        /// <summary>한쪽의 종족 특성와 놓인 기물의 능력을 모은다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        public void AddTeam(DuelTeam team)
        {
            if (team.Traits != null) foreach (TriggerAbility trait in team.Traits) Add(team, null, trait, 1d);
            foreach (PlacedPart part in team.Layout.Placed)
            {
                EffectAccount account = team.Layout.EffectBank.Of(part);
                Copy(team, part, part, 1d);
                if (account.MimickedData != null) foreach (TriggerAbility ability in account.MimickedData.Abilities) if (!ability.IsAction) Add(team, part, ability, account.Power);
                TriggerAbility action = part.Data.Kind == EWagonPartKind.Barracks ? account.UnitPiece?.Action : null;   // 다른 막사를 따라 하면 그 막사의 소환만 한다
                if (action != null) Add(team, part, action, account.Power);
                List<TriggerAbility> borrowed = new List<TriggerAbility>();   // 걸린 패시브가 빌려 준 능력
                account.CollectAbilities(team.Layout.Board, borrowed);
                foreach (TriggerAbility ability in borrowed) Add(team, part, ability, account.Power);
            }
        }

        /// <summary>모은 능력을 모두 버린다.</summary>
        public void Clear()
        {
            abilities.Clear();
            replays.Clear();
        }

        /// <summary>기물의 능력을 다른 기물이 이번 대결 동안 쓰게 한다 (본 행동은 빼고).</summary>
        /// <param name="team">쓸 쪽</param>
        /// <param name="owner">쓸 기물</param>
        /// <param name="from">능력을 가진 기물</param>
        /// <param name="multiplier">베낀 능력의 배율</param>
        public void Copy(DuelTeam team, PlacedPart owner, PlacedPart from, double multiplier)
        {
            foreach (TriggerAbility ability in from.Data.Abilities) if (!ability.IsAction) Add(team, owner, ability, team.Layout.EffectBank.Of(from).Power * multiplier);
        }

        /// <summary>그 편의 그 종류 기물이 가진 "N번마다" 능력의 횟수를 채운다.</summary>
        /// <param name="team">채울 쪽</param>
        /// <param name="kind">기물 종류</param>
        /// <param name="amount">채울 횟수</param>
        public void AdvanceCount(DuelTeam team, EWagonPartKind kind, double amount)
        {
            foreach (RunningTrigger active in abilities)
                if (active.Team == team && active.Owner != null && active.Owner.Data.Kind == kind && active.Ability.Trigger != ETrigger.Timer && !active.Ability.IsAmountBased) active.AddCount(amount);
        }

        /// <summary>그 기물이 본 행동(막사 소환)을 기다린 시간을 더하거나 뺀다.</summary>
        /// <param name="part">기물</param>
        /// <param name="seconds">더할 시간 (초), 음수면 늦춘다</param>
        public void AddActionTime(PlacedPart part, double seconds)
        {
            foreach (RunningTrigger active in abilities) if (active.Owner == part && active.Ability.IsAction) active.AddCount(seconds);
        }

        /// <summary>기물들의 대결 시작 능력을 다시 발동해 달라고 적어 둔다 (TriggerRunner가 꺼내 발동한다).</summary>
        /// <param name="bodies">다시 발동할 기물</param>
        public void ReplayStart(IReadOnlyList<PartBody> bodies)
        {
            foreach (PartBody body in bodies)
                foreach (RunningTrigger active in abilities) if (active.Owner == body.Part && active.Ability.Trigger == ETrigger.DuelStart) replays.Enqueue(active);
        }

        /// <summary>다시 발동할 능력을 하나 꺼낸다.</summary>
        /// <param name="runningTrigger">꺼낸 능력</param>
        /// <returns>꺼냈는지</returns>
        public bool TryTakeReplay(out RunningTrigger runningTrigger)
        {
            return replays.TryDequeue(out runningTrigger);
        }

        /// <summary>효과가 있는 능력을 목록에 넣는다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">능력을 가진 기물, 종족 특성면 null</param>
        /// <param name="ability">능력</param>
        /// <param name="scale">수치 배율</param>
        private void Add(DuelTeam team, PlacedPart owner, TriggerAbility ability, double scale)
        {
            if (ability.Effects.Count > 0) abilities.Add(new RunningTrigger(team, owner, ability, scale));
        }
    }
}
