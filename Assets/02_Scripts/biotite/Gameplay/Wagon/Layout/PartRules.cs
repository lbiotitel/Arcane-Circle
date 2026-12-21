using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 놓인 기물 하나에 걸린 규칙의 결과, 효과가 바꾼 성질과 수치를 들고 공격·피격·회복을 고치게 한다
    public class PartRules
    {
        private readonly PlacedPart owner;
        private readonly List<(PieceEffect effect, PlacedPart giver, double scale)> effects = new List<(PieceEffect effect, PlacedPart giver, double scale)>();   // 지금 걸린 효과와 준 기물, 수치 배율
        private readonly StatContainer stats = new StatContainer();   // 규칙·강화에서 기물에만 남는 값 (부대 인원·피해 한도 등)

        public double Power { get; internal set; } = 1d;        // 능력·규칙 수치에 곱할 배율
        public bool HasWideReach { get; internal set; }         // 맞닿은 범위가 주변 8칸인지
        public EAim Aim { get; internal set; }                  // 이 기물과 그 병사가 노릴 대상
        public PlacedPart Model { get; internal set; }          // 따라 하는 기물, 없으면 null

        internal double HpRate { get; set; } = 1d;              // 규칙·강화로 곱해진 최대 체력 배율
        internal double HpBonus { get; set; }                   // 규칙·강화로 더해진 최대 체력
        public double Thorns { get; internal set; }             // 맞을 때 공격자에게 주는 피해
        public double BlastRate { get; internal set; } = 1d;    // 폭발 피해 배율
        public double Evasion { get; internal set; }            // 직접 공격을 피할 확률

        /// <summary>규칙을 받을 기물을 정한다.</summary>
        /// <param name="owner">규칙을 받는 기물</param>
        public PartRules(PlacedPart owner)
        {
            this.owner = owner;
        }

        /// <summary>규칙·강화로 기물에 남은 값을 읽는다.</summary>
        /// <param name="type">읽을 값의 종류</param>
        /// <returns>값, 걸린 것이 없으면 0</returns>
        public double Get(EStatType type)
        {
            return stats.GetValue(type);
        }

        /// <summary>걸린 효과와 효과가 바꾼 성질을 모두 되돌린다.</summary>
        internal void Clear()
        {
            effects.Clear();
            Power = 1d;
            HasWideReach = false;
            Aim = EAim.None;
            Model = null;
        }

        /// <summary>규칙·강화에서 모은 것 중 기물에만 남는 값을 다시 채운다.</summary>
        /// <param name="modifiers">모은 스탯</param>
        internal void SetStats(IReadOnlyList<StatModifier> modifiers)
        {
            stats.RemoveModifier(this);
            foreach (StatModifier stat in modifiers)
            {
                if (!WagonLayout.IsPartStat(stat.Type)) continue;
                if (!stats.Contains(stat.Type)) stats.AddStat(new ModifierStat(stat.Type, 0d));
                stats.AddModifier(stat, this);
            }
        }

        /// <summary>효과를 건다.</summary>
        /// <param name="effect">걸 효과</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public void AddEffect(PieceEffect effect, PlacedPart giver, double scale)
        {
            effects.Add((effect, giver, scale));
        }

        /// <summary>걸린 효과들이 이번 공격을 차례로 고치게 한다.</summary>
        /// <param name="shot">이번 공격</param>
        public void ModifyShot(Shot shot)
        {
            foreach ((PieceEffect effect, PlacedPart _, double scale) in effects) effect.ModifyShot(shot, scale);
        }

        /// <summary>걸린 효과들이 이번 피해를 차례로 고치게 한다.</summary>
        /// <param name="hit">이번 피해</param>
        public void ModifyHit(Hit hit)
        {
            foreach ((PieceEffect effect, PlacedPart giver, double scale) in effects) effect.ModifyHit(hit, giver, scale);
        }

        /// <summary>걸린 효과들이 이번 회복을 차례로 고치게 한다.</summary>
        /// <param name="recovery">이번 회복</param>
        public void ModifyHeal(Recovery recovery)
        {
            foreach ((PieceEffect effect, PlacedPart _, double _) in effects) effect.ModifyHeal(recovery);
        }

        /// <summary>이 기물이 받을 상태이상을 누가 받을지 정한다.</summary>
        /// <returns>대신 받을 기물, 없으면 자기 자신</returns>
        public PlacedPart RedirectStatus()
        {
            foreach ((PieceEffect effect, PlacedPart giver, double _) in effects)
            {
                PlacedPart proxy = effect.RedirectStatus(giver);
                if (proxy != null && !proxy.Duel.IsBroken) return proxy;
            }
            return owner;
        }

        /// <summary>걸린 효과들이 빌려 주는 능력을 모은다.</summary>
        /// <param name="result">능력을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void CollectAbilities(List<PieceAbility> result)
        {
            foreach ((PieceEffect effect, PlacedPart _, double _) in effects) effect.CollectAbilities(owner, result);
        }
    }
}
