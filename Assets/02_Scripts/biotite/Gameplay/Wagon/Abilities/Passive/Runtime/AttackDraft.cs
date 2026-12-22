using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 공격 한 번: 포탑·병사가 정보를 적고, 효과들이 고쳐 쓰고, 적힌 대로 쏜다
    public class AttackDraft
    {
        public ITargetable Target { get; private set; }     // 때릴 대상
        public Vector3 Position { get; private set; }       // 때리는 쪽의 자리
        public StatContainer Stats { get; private set; }    // 때리는 쪽의 스탯
        public double Hp { get; private set; }              // 때리는 쪽의 체력
        public double MaxHp { get; private set; }
        public int Number { get; private set; }             // 이번 대결에서 몇 번째 공격인지 (1부터)

        public float Idle { get; set; }                     // 직전 공격부터 지난 시간 (초, 포탑만)
        public float Waited { get; set; }                   // 행동력을 기다린 시간 (초, 포탑만)
        public int Streak { get; set; }                     // 같은 대상을 이어 때린 횟수 (포탑만)
        public int Chain { get; set; }                      // 행동력이 마르지 않고 이어 쏜 횟수, 이번 포함 (포탑만)
        public bool HasSurvived { get; set; }               // 쓰러질 피해를 이미 버텼는지 (병사만)
        public double SpeedRate { get; set; }               // 지금 공격 속도가 기본의 몇 배인지 (포탑만)
        public int SinceCritical { get; set; }              // 마지막 치명타 뒤로 때린 횟수 (포탑만)

        private readonly Dictionary<EStatType, double> added = new Dictionary<EStatType, double>();   // 이번 공격에만 더할 값
        private readonly Dictionary<EStatType, double> rates = new Dictionary<EStatType, double>();   // 이번 공격에만 곱할 배율

        public int Pellets { get; set; }                    // 한 번에 쏠 발 수 (포탑만)
        public bool IsSplit { get; set; }                   // 가까운 다른 기물도 함께 맞히는지 (포탑만)
        public double HpCost { get; set; }                  // 행동력이 모자라면 대신 낼 최대 체력 비율, 0이면 못 냄 (포탑만)
        public bool IsLast { get; set; }                    // 때린 뒤 쓰러지는 공격인지 (병사만)
        public double CostCut { get; set; }                 // 행동력 소모를 줄일 비율 (포탑만)
        public bool IsCriticalFree { get; set; }            // 치명타면 행동력을 안 쓰는지 (포탑만)

        /// <summary>앞 공격의 것을 지우고 새 공격의 정보를 적는다.</summary>
        /// <param name="target">때릴 대상</param>
        /// <param name="position">때리는 쪽의 자리</param>
        /// <param name="stats">때리는 쪽의 스탯</param>
        /// <param name="hp">때리는 쪽의 체력</param>
        /// <param name="maxHp">때리는 쪽의 최대 체력</param>
        /// <param name="number">몇 번째 공격인지 (1부터)</param>
        public void Reset(ITargetable target, Vector3 position, StatContainer stats, double hp, double maxHp, int number)
        {
            Target = target;
            Position = position;
            Stats = stats;
            Hp = hp;
            MaxHp = maxHp;
            Number = number;
            Idle = 0f;
            Waited = 0f;
            Streak = 0;
            SinceCritical = 0;
            Chain = 0;
            HasSurvived = false;
            SpeedRate = 1d;
            added.Clear();
            rates.Clear();
            Pellets = 1;
            IsSplit = false;
            CostCut = 0d;
            HpCost = 0d;
            IsLast = false;
            IsCriticalFree = false;
        }

        /// <summary>이번 공격에만 스탯을 더한다.</summary>
        /// <param name="type">스탯 (피해·크리티컬 확률·크리티컬 데미지)</param>
        /// <param name="amount">더할 값</param>
        public void Add(EStatType type, double amount)
        {
            added.TryGetValue(type, out double sum);
            added[type] = sum + amount;
        }

        /// <summary>이번 공격에만 스탯에 배율을 곱한다 (더하기가 모두 끝난 뒤에 곱한다).</summary>
        /// <param name="type">스탯 (피해·크리티컬 확률·크리티컬 데미지)</param>
        /// <param name="rate">곱할 배율</param>
        public void Multiply(EStatType type, double rate)
        {
            rates[type] = rates.TryGetValue(type, out double current) ? current * rate : rate;
        }

        /// <summary>효과들이 적은 값을 더하고 곱한 결과를 구한다.</summary>
        /// <param name="type">스탯</param>
        /// <param name="value">효과를 받기 전 값</param>
        /// <returns>이번 공격의 값</returns>
        public double Get(EStatType type, double value)
        {
            if (added.TryGetValue(type, out double sum)) value += sum;
            return rates.TryGetValue(type, out double rate) ? value * rate : value;
        }
    }
}
