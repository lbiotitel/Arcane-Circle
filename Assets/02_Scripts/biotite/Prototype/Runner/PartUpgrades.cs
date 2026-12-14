using System;
using System.Collections.Generic;
using Currencies;
using UnityEngine;

namespace Prototype.Runner
{
    // 부품 종류별 강화: 갈래 하나를 골라 정수로 단계를 올리고, 초기화하면 쓴 정수의 일부를 돌려받는다
    public class PartUpgrades
    {
        private const double BASE_COST = 20d;      // 1단계 비용 (정수)
        private const double COST_GROWTH = 1.6d;   // 단계마다 비용 배율
        private const double REFUND_RATE = 0.8d;   // 초기화 때 돌려받는 비율

        private readonly Dictionary<WagonPartData, (int branch, int level)> chosen = new Dictionary<WagonPartData, (int branch, int level)>();
        private readonly CurrencyContainer wallet;

        public event Action OnChanged;   // 강화·초기화로 바뀜

        /// <summary>정수를 낼 지갑을 받아 만든다.</summary>
        /// <param name="wallet">플레이어 재화</param>
        public PartUpgrades(CurrencyContainer wallet)
        {
            this.wallet = wallet;
        }

        /// <summary>부품의 고른 갈래와 단계를 돌려준다.</summary>
        /// <param name="data">부품</param>
        /// <returns>갈래 번호(고르지 않았으면 -1)와 단계</returns>
        public (int branch, int level) Get(WagonPartData data)
        {
            return chosen.TryGetValue(data, out (int branch, int level) value) ? value : (-1, 0);
        }

        /// <summary>그 갈래를 한 단계 올리는 비용을 구한다.</summary>
        /// <param name="data">부품</param>
        /// <returns>다음 단계 비용 (정수)</returns>
        public double NextCost(WagonPartData data)
        {
            return CostOf(Get(data).level);
        }

        /// <summary>그 갈래를 올릴 수 있는지 확인한다 (다른 갈래를 이미 골랐거나 최대 단계면 불가).</summary>
        /// <param name="data">부품</param>
        /// <param name="branch">갈래 번호</param>
        /// <returns>올릴 수 있는지 (정수 부족은 따지지 않음)</returns>
        public bool CanUpgrade(WagonPartData data, int branch)
        {
            if (branch < 0 || branch >= data.Branches.Count) return false;
            (int current, int level) = Get(data);
            if (current >= 0 && current != branch) return false;
            return level < data.Branches[branch].MaxLevel;
        }

        /// <summary>정수를 내고 그 갈래를 한 단계 올린다 (처음이면 그 갈래를 고른다).</summary>
        /// <param name="data">부품</param>
        /// <param name="branch">갈래 번호</param>
        /// <returns>올렸는지</returns>
        public bool TryUpgrade(WagonPartData data, int branch)
        {
            if (!CanUpgrade(data, branch) || !wallet.TrySpend(ECurrencyType.Essence, NextCost(data))) return false;
            chosen[data] = (branch, Get(data).level + 1);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>그 부품의 갈래를 지우고 쓴 정수의 일부를 돌려준다.</summary>
        /// <param name="data">부품</param>
        public void Reset(WagonPartData data)
        {
            (int branch, int level) = Get(data);
            if (branch < 0) return;
            double spent = 0d;
            for (int i = 0; i < level; i++) spent += CostOf(i);
            chosen.Remove(data);
            wallet.Add(ECurrencyType.Essence, Math.Floor(spent * REFUND_RATE));
            OnChanged?.Invoke();
        }

        /// <summary>그 부품의 강화로 오르는 스탯을 모은다 (단계 수만큼 같은 줄을 넣는다).</summary>
        /// <param name="data">부품</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendStats(WagonPartData data, List<EquipmentStat> result)
        {
            (int branch, int level) = Get(data);
            if (branch < 0 || branch >= data.Branches.Count) return;
            for (int i = 0; i < level; i++) result.Add(data.Branches[branch].StatPerLevel);
        }

        /// <summary>그 단계에서 다음 단계로 가는 비용을 구한다.</summary>
        /// <param name="level">지금 단계</param>
        /// <returns>비용 (정수)</returns>
        private static double CostOf(int level)
        {
            return Math.Round(BASE_COST * Math.Pow(COST_GROWTH, level));
        }
    }
}
