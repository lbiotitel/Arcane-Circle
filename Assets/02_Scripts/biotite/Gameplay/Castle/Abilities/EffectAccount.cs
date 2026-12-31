using System;
using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 효과 통장: 놓인 기물 하나에 걸린 효과와 강화, 거기서 나온 수치를 들고 공격·피격·회복을 고치게 한다 (EffectBank가 기물마다 하나씩 보관한다)
    public class EffectAccount
    {
        private const double MAX_EVASION = 0.75d;   // 기물 하나의 회피 최대
        private const double MIN_SPEED = 0.2d;      // 느려져도 이만큼은 움직이는 속도 배율

        public PlacedPart Part { get; }                              // 통장 주인
        public StatBoosts StatBoosts { get; } = new StatBoosts();   // 사건 능력으로 쌓인 강화
        private readonly List<(PassiveEffect effect, PlacedPart giver, double scale)> effects = new List<(PassiveEffect effect, PlacedPart giver, double scale)>();   // 지금 걸린 효과와 준 기물, 수치 배율
        private readonly List<(PassiveEffect effect, PlacedPart giver, double scale)> duelEffects = new List<(PassiveEffect effect, PlacedPart giver, double scale)>();   // 능력이 이번 대결에만 건 효과, 배치가 바뀌어도 남는다
        private readonly List<(StatPassiveEffect effect, PlacedPart giver, StatModifier stat)> receivedStats = new List<(StatPassiveEffect effect, PlacedPart giver, StatModifier stat)>();   // 패시브로 받은 스탯과 준 기물
        private readonly StatContainer stats = new StatContainer();   // 패시브·강화에서 기물에만 남는 값 (부대 인원·피해 한도 등)

        public double Power { get; internal set; } = 1d;        // 능력·패시브 수치에 곱할 배율
        public EAim Aim { get; internal set; }                  // 이 기물과 그 병사가 노릴 대상
        public BarracksPieceData MimicPiece { get; set; }       // 이번 대결에 병사를 따라 할 막사 기물, 없으면 null
        public BarracksPieceData UnitPiece => MimicPiece != null ? MimicPiece : Part.Data as BarracksPieceData;   // 내보낼 병사를 가진 막사 기물, 막사가 아니면 null
        public UnitData UnitData => UnitPiece != null ? UnitPiece.UnitData : null;   // 내보낼 병사, 막사가 아니면 null

        public IEnumerable<PassiveAbility> Passives => MimicPiece != null ? MimicPiece.AllPassives : Part.Data.AllPassives;   // 지금 쓰는 패시브와 병사 스킬, 막사를 따라 하면 그 막사의 것

        private double hpRate = 1d;   // 패시브·강화로 곱해진 최대 체력 배율
        private double hpBonus;       // 패시브·강화로 더해진 최대 체력
        public double MaxHp => hpBonus * hpRate;   // 효과로 받아 성벽에 더하는 최대 체력
        public double Thorns { get; private set; }             // 맞을 때 공격자에게 주는 피해
        public double BlastRate { get; private set; } = 1d;    // 폭발 피해 배율
        public double Evasion { get; private set; }            // 직접 공격을 피할 확률
        public double Speed { get; private set; } = 1d;        // 하는 일의 속도 배율 (둔화·기절은 PartBody.Speed에서 곱한다)

        #region 걸기와 지우기

        /// <summary>빈 통장을 만든다.</summary>
        /// <param name="part">통장 주인</param>
        public EffectAccount(PlacedPart part)
        {
            Part = part;
        }

        /// <summary>효과를 건다.</summary>
        /// <param name="effect">걸 효과</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public void AddEffect(PassiveEffect effect, PlacedPart giver, double scale)
        {
            effects.Add((effect, giver, scale));
        }

        /// <summary>능력이 이번 대결 동안 효과를 건다.</summary>
        /// <param name="effect">걸 효과</param>
        /// <param name="giver">능력을 가진 기물</param>
        /// <param name="scale">수치 배율</param>
        public void AddDuelEffect(PassiveEffect effect, PlacedPart giver, double scale)
        {
            duelEffects.Add((effect, giver, scale));
        }

        /// <summary>이번 대결에만 쓰는 강화와 효과를 모두 지운다.</summary>
        internal void ClearDuel()
        {
            StatBoosts.ClearDuelBoosts();
            duelEffects.Clear();
        }

        /// <summary>패시브로 받은 스탯을 적는다.</summary>
        /// <param name="effect">스탯을 준 효과</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="stat">받은 스탯</param>
        public void AddStat(StatPassiveEffect effect, PlacedPart giver, StatModifier stat)
        {
            receivedStats.Add((effect, giver, stat));
        }

        /// <summary>패시브로 걸린 효과·스탯과 효과가 바꾼 성질을 모두 되돌린다 (강화는 그대로 둔다).</summary>
        internal void ClearPassives()
        {
            effects.Clear();
            receivedStats.Clear();
            Power = 1d;
            Aim = EAim.None;
        }

        #endregion

        #region 스탯형: 늘 더해져 있는 값

        /// <summary>기물 자기 스탯을 능력 수치 증가에 맞춰 모은다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendOwnStats(List<StatModifier> result)
        {
            foreach (StatModifier stat in Part.Data.Stats) result.Add(new StatModifier(stat.Type, stat.ModType, stat.Value * Power));
        }

        /// <summary>기물이 받은 스탯을 모은다: 패시브로 받은 것과 쌓인 강화.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendPieceStats(List<StatModifier> result)
        {
            foreach ((StatPassiveEffect effect, PlacedPart _, StatModifier stat) in receivedStats) if (effect.IsForPiece) result.Add(stat);
            StatBoosts.AppendPieceTo(result);
        }

        /// <summary>막사가 병사에게 줄 스탯을 모은다: 패시브로 받은 것과 쌓인 강화에서 건물 몸에만 쓰는 것은 뺀다.</summary>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendUnitStats(List<StatModifier> result)
        {
            foreach ((StatPassiveEffect effect, PlacedPart _, StatModifier stat) in receivedStats) if (effect.IsForUnit) result.Add(stat);
            StatBoosts.AppendUnitTo(result);
        }

        /// <summary>그 기물의 그 효과가 준 스탯을 찾는다 (툴팁용).</summary>
        /// <param name="effect">스탯을 준 효과</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="stat">받은 스탯</param>
        /// <returns>받았는지</returns>
        public bool TryGetStat(StatPassiveEffect effect, PlacedPart giver, out StatModifier stat)
        {
            int index = receivedStats.FindIndex(received => received.effect == effect && received.giver == giver);
            stat = index >= 0 ? receivedStats[index].stat : default;
            return index >= 0;
        }

        /// <summary>패시브·강화로 기물에 남은 값을 읽는다.</summary>
        /// <param name="type">읽을 값의 종류</param>
        /// <returns>값, 걸린 것이 없으면 0</returns>
        public double Get(EStatType type)
        {
            return stats.GetValue(type);
        }

        /// <summary>패시브·강화에서 모은 것 중 기물에만 남는 값을 다시 채우고, 최대 체력·가시·폭발 피해·회피·속도를 정한다.</summary>
        /// <param name="modifiers">모은 스탯</param>
        internal void SetStats(IReadOnlyList<StatModifier> modifiers)
        {
            stats.RemoveModifier(this);
            double bonus = 0d;
            double rate = 1d;
            double thorns = 0d;
            double thornsRate = 1d;
            double blast = 1d;
            double evasion = 0d;
            double speed = 1d;
            foreach (StatModifier stat in modifiers)
            {
                if (!StatRoute.StaysOnPiece(stat.Type)) continue;
                if (!stats.Contains(stat.Type)) stats.AddStat(new ModifierStat(stat.Type, 0d));
                stats.AddModifier(stat, this);
                bool isFlat = stat.ModType == EStatModType.Flat;
                if (stat.Type == EStatType.MaxHp && isFlat) bonus += stat.Value;
                else if (stat.Type == EStatType.MaxHp) rate += stat.Value;
                else if (stat.Type == EStatType.Thorns && isFlat) thorns += stat.Value;
                else if (stat.Type == EStatType.Thorns) thornsRate += stat.Value;
                else if (stat.Type == EStatType.BlastDamage) blast += stat.Value;
                else if (stat.Type == EStatType.Evasion) evasion += stat.Value;
                else if (stat.Type == EStatType.ActionSpeed) speed += stat.Value;
            }
            hpBonus = bonus;
            hpRate = Math.Max(0.1d, rate);
            Thorns = thorns * thornsRate;
            BlastRate = Math.Max(0d, blast);
            Evasion = Math.Clamp(evasion, 0d, MAX_EVASION);
            Speed = Math.Max(MIN_SPEED, speed);
        }

        #endregion

        #region 사건형: 일이 생길 때 고치거나 발동

        /// <summary>걸린 효과들이 이번 공격을 차례로 고치게 한다.</summary>
        /// <param name="draft">이번 공격</param>
        public void ModifyAttack(AttackDraft draft)
        {
            foreach ((PassiveEffect effect, PlacedPart _, double scale) in effects) effect.ModifyAttack(draft, scale);
            foreach ((PassiveEffect effect, PlacedPart _, double scale) in duelEffects) effect.ModifyAttack(draft, scale);
        }

        /// <summary>걸린 효과들이 이번 피해를 차례로 고치게 한다.</summary>
        /// <param name="draft">이번 피해</param>
        public void ModifyHit(HitDraft draft)
        {
            foreach ((PassiveEffect effect, PlacedPart giver, double scale) in effects) effect.ModifyHit(draft, giver, scale);
            foreach ((PassiveEffect effect, PlacedPart giver, double scale) in duelEffects) effect.ModifyHit(draft, giver, scale);
        }

        /// <summary>걸린 효과들이 이번 회복을 차례로 고치게 한다.</summary>
        /// <param name="draft">이번 회복</param>
        public void ModifyHeal(HealDraft draft)
        {
            foreach ((PassiveEffect effect, PlacedPart _, double _) in effects) effect.ModifyHeal(draft);
            foreach ((PassiveEffect effect, PlacedPart _, double _) in duelEffects) effect.ModifyHeal(draft);
        }

        #endregion
    }
}
