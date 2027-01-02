using System.Collections.Generic;
using System.Linq;

namespace CastleSystem
{
    // 이번 대결에서 쓰는 모든 트리거 능력, 다시 쓰는 효과가 여기에 부탁한다
    public class TriggerList
    {
        private const int SQUAD_EFFECTS = 3;   // 한 분대에 행동 효과를 붙일 수 있는 다른 기물 수

        private readonly List<TriggerInstance> abilities = new List<TriggerInstance>();
        private readonly Queue<TriggerInstance> replays = new Queue<TriggerInstance>();   // 다시 발동해 달라고 부탁받은 능력

        public int Count => abilities.Count;
        public TriggerInstance this[int index] => abilities[index];

        /// <summary>한쪽의 칙령과 놓인 기물의 능력, 막사의 병사 스킬을 모은다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        public void AddTeam(DuelTeam team)
        {
            if (team.Traits != null) foreach (TriggerAbility trait in team.Traits) Add(team, null, trait);
            foreach (PlacedPart part in team.Layout.Placed)
                foreach (TriggerAbility ability in part.Data.AllAbilities) Add(team, part, ability);
        }

        /// <summary>대결 시작 능력이 배율, 버프, 나머지 차례로 나오게 세운다 (차례가 같으면 모은 순서 그대로).</summary>
        public void SortStarts()
        {
            List<TriggerInstance> sorted = abilities.OrderBy(active => active.StartStep).ToList();
            abilities.Clear();
            abilities.AddRange(sorted);
        }

        /// <summary>막사마다 등급이 높은 기물 셋까지만 행동 효과를 붙인다 (등급이 같으면 먼저 놓은 것부터).</summary>
        /// <param name="team">막사를 가진 쪽</param>
        public void LimitSquads(DuelTeam team)
        {
            foreach (PlacedPart squad in team.Layout.Placed)
            {
                if (squad.Data.Kind != EPieceKind.Barracks) continue;
                List<TriggerInstance> attached = abilities.FindAll(active => active.Team == team && active.AttachesTo(squad));
                HashSet<PlacedPart> kept = attached.Select(active => active.Owner).Distinct().OrderByDescending(owner => owner.Data.Grade).Take(SQUAD_EFFECTS).ToHashSet();
                foreach (TriggerInstance active in attached) if (!kept.Contains(active.Owner)) active.CloseTo(squad);
            }
        }

        /// <summary>모은 능력을 모두 버린다.</summary>
        public void Clear()
        {
            abilities.Clear();
            replays.Clear();
        }

        /// <summary>기물들의 대결 시작 능력을 다시 발동해 달라고 적어 둔다 (TriggerRunner가 꺼내 발동한다).</summary>
        /// <param name="bodies">다시 발동할 기물</param>
        public void ReplayStart(IReadOnlyList<PartBody> bodies)
        {
            foreach (PartBody body in bodies)
                foreach (TriggerInstance active in abilities) if (active.Owner == body.Part && active.Ability.IsStart && active.StartStep != EStartStep.Power) replays.Enqueue(active);
        }

        /// <summary>다시 발동할 능력을 하나 꺼낸다.</summary>
        /// <param name="triggerInstance">꺼낸 능력</param>
        /// <returns>꺼냈는지</returns>
        public bool TryTakeReplay(out TriggerInstance triggerInstance)
        {
            return replays.TryDequeue(out triggerInstance);
        }

        /// <summary>효과가 있는 능력을 목록에 넣는다.</summary>
        /// <param name="team">능력을 가진 쪽</param>
        /// <param name="owner">능력을 가진 기물, 칙령이면 null</param>
        /// <param name="ability">능력</param>
        private void Add(DuelTeam team, PlacedPart owner, TriggerAbility ability)
        {
            if (ability.Effects.Count > 0) abilities.Add(new TriggerInstance(team, owner, ability));
        }
    }
}
