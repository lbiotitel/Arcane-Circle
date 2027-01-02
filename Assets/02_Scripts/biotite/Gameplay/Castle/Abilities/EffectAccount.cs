using System;
using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 효과 통장: 놓인 기물 하나가 받은 강화와 공격 보너스, 거기서 나온 수치를 든다 (강화가 바뀌면 스스로 다시 셈하고 알린다)
    public class EffectAccount
    {
        private const double MAX_EVASION = 0.75d;   // 기물 하나의 회피 최대
        private const double MIN_SPEED = 0.2d;      // 느려져도 이만큼은 움직이는 속도 배율

        public PlacedPart Part { get; }                                            // 통장 주인
        public BarracksPieceData UnitPiece => Part.Data as BarracksPieceData;      // 병사를 내보내는 막사 기물, 막사가 아니면 null
        public UnitData UnitData => UnitPiece != null ? UnitPiece.UnitData : null;   // 내보낼 병사, 막사가 아니면 null

        public StatBoosts StatBoosts { get; } = new StatBoosts();   // 능력으로 쌓인 강화
        private readonly List<(AttackBonus bonus, double scale)> attackBonuses = new List<(AttackBonus bonus, double scale)>();   // 이번 대결에 받은 조건부 공격 보너스와 수치 배율
        public EAim Aim { get; internal set; }                      // 이 기물과 그 병사가 노릴 대상
        private double power = 1d;

        private readonly StatContainer stats = new StatContainer();   // 강화에서 기물에만 남는 값 (부대 인원·피해 한도 등)
        private readonly List<StatModifier> pieceStats = new List<StatModifier>();    // 건물 몫: 기물에만 남는 스탯
        private readonly List<StatModifier> actionStats = new List<StatModifier>();   // 행동 몫: 포탑이나 막사의 병사가 쓰는 스탯
        public IReadOnlyList<StatModifier> ActionStats => actionStats;
        public double Thorns { get; private set; }             // 맞을 때 공격자에게 주는 피해
        public double BlastRate { get; private set; } = 1d;    // 폭발 피해 배율
        public double Evasion { get; private set; }            // 직접 공격을 피할 확률
        public double Speed { get; private set; } = 1d;        // 하는 일의 속도 배율 (기물 몸의 속도는 PartBody.Speed에서 곱한다)

        public event Action OnChanged;   // 수치를 다시 셈함

        // 능력 수치에 곱할 배율
        public double Power
        {
            get => power;
            internal set
            {
                if (power == value) return;
                power = value;
                Refresh();
            }
        }

        #region 걸기와 지우기

        /// <summary>강화가 바뀔 때마다 다시 셈하는 통장을 만든다.</summary>
        /// <param name="part">통장 주인</param>
        public EffectAccount(PlacedPart part)
        {
            Part = part;
            StatBoosts.OnChanged += Refresh;
            Refresh();
        }

        /// <summary>이번 대결 동안 조건에 맞는 공격에 보너스를 준다.</summary>
        /// <param name="bonus">공격 보너스</param>
        /// <param name="scale">수치 배율</param>
        public void AddAttackBonus(AttackBonus bonus, double scale)
        {
            attackBonuses.Add((bonus, scale));
        }

        /// <summary>이번 대결에만 쓰는 강화·보너스·배율·조준을 모두 지운다.</summary>
        internal void ClearDuel()
        {
            StatBoosts.ClearDuelBoosts();
            attackBonuses.Clear();
            Aim = EAim.None;
            power = 1d;
            Refresh();
        }

        #endregion

        #region 수치

        /// <summary>강화로 기물에 남은 값을 읽는다.</summary>
        /// <param name="type">읽을 값의 종류</param>
        /// <returns>값, 걸린 것이 없으면 0</returns>
        public double Get(EStatType type)
        {
            return stats.GetValue(type);
        }

        /// <summary>자기 스탯과 강화를 건물 몫과 행동 몫으로 나눠 다시 셈하고 알린다.</summary>
        private void Refresh()
        {
            pieceStats.Clear();
            actionStats.Clear();
            foreach (StatModifier stat in Part.Data.Stats) Assign(new StatModifier(stat.Type, stat.ModType, stat.Value * power), EStatReceiver.Piece);
            foreach ((StatModifier stat, EStatReceiver receiver) in StatBoosts.Collect()) Assign(stat, receiver);
            SetPieceStats();
            OnChanged?.Invoke();
        }

        /// <summary>스탯 하나를 건물 몫이나 행동 몫에 넣는다 (막사에서 둘 다 쓰는 것은 양쪽에 넣는다).</summary>
        /// <param name="stat">스탯</param>
        /// <param name="receiver">막사가 받았을 때 쓰는 쪽</param>
        private void Assign(StatModifier stat, EStatReceiver receiver)
        {
            if (StatRoute.StaysOnPiece(stat.Type) && receiver != EStatReceiver.Unit) pieceStats.Add(stat);
            if (Part.Data.UsesInAction(stat.Type, receiver)) actionStats.Add(stat);
        }

        /// <summary>건물 몫으로 기물에 남는 값을 채우고, 가시·폭발 피해·회피·속도를 정한다.</summary>
        private void SetPieceStats()
        {
            stats.RemoveModifier(this);
            double thorns = 0d;
            double thornsRate = 1d;
            double blast = 1d;
            double evasion = 0d;
            double speed = 1d;
            foreach (StatModifier stat in pieceStats)
            {
                if (!stats.Contains(stat.Type)) stats.AddStat(new ModifierStat(stat.Type, 0d));
                stats.AddModifier(stat, this);
                bool isFlat = stat.ModType == EStatModType.Flat;
                if (stat.Type == EStatType.Thorns && isFlat) thorns += stat.Value;
                else if (stat.Type == EStatType.Thorns) thornsRate += stat.Value;
                else if (stat.Type == EStatType.BlastDamage) blast += stat.Value;
                else if (stat.Type == EStatType.Evasion) evasion += stat.Value;
                else if (stat.Type == EStatType.ActionSpeed) speed += stat.Value;
            }
            Thorns = thorns * thornsRate;
            BlastRate = Math.Max(0d, blast);
            Evasion = Math.Clamp(evasion, 0d, MAX_EVASION);
            Speed = Math.Max(MIN_SPEED, speed);
        }

        /// <summary>받은 공격 보너스들이 이번 공격을 차례로 고치게 한다.</summary>
        /// <param name="draft">이번 공격</param>
        public void ModifyAttack(AttackDraft draft)
        {
            foreach ((AttackBonus bonus, double scale) in attackBonuses) bonus.ModifyAttack(draft, scale);
        }

        #endregion
    }
}
