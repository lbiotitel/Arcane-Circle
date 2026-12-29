using System;
using Currencies;
using UnityEngine;

namespace CastleSystem
{
    // 골드를 얻는다 (대결마다 최대치가 있다, 적은 지갑이 없어 얻지 않는다)
    [Serializable]
    public class GoldEffect : TriggerEffect
    {
        [SerializeField, Min(0f)] private double amount = 1d;   // 한 번에 얻는 골드
        [SerializeField, Min(0f)] private double limit = 5d;   // 대결마다 얻을 수 있는 최대

        /// <summary>남은 한도 안에서 골드를 얻는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            double gold = Math.Min(Math.Floor(amount * context.Scale), limit - context.Owner.PartDuelState.Gold);
            if (context.Team.Wallet == null || gold <= 0d) return;
            context.Owner.PartDuelState.Gold += gold;
            context.Team.Wallet.Add(ECurrencyType.Gold, gold);
        }

        /// <summary>얻는 양과 한도를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string text = amount < 1d ? $"골드 {amount * scale * 100d:0}%" : $"골드 +{Math.Floor(amount * scale):0}";
            return $"{text} (판마다 최대 {limit:0})";
        }
    }
}
