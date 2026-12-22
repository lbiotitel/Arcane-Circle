using System;
using System.Collections.Generic;
using Currencies;
using Stats;

namespace WagonSystem
{
    // 대결하는 한쪽: 진영, 조립 모델, 마차, 기물의 몸, 종족 특성, 지갑
    public class DuelTeam
    {
        public EDuelSide Side { get; }
        public WagonLayout Layout { get; }
        public WagonController WagonController { get; }                 // 마차 모형, 테스트처럼 모형 없이 돌리면 null
        public IReadOnlyList<PartBody> Bodies { get; }   // 판자를 뺀 기물의 몸
        public IReadOnlyList<TriggerAbility> Traits { get; }
        public CurrencyContainer Wallet { get; }          // 적은 지갑이 없어 null
        public int BlastCount { get; set; }               // 이번 대결에서 터진 폭발 수

        /// <summary>한쪽 정보를 담아 만든다.</summary>
        /// <param name="side">진영</param>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagonController">마차 모형</param>
        /// <param name="bodies">기물의 몸</param>
        /// <param name="traits">종족 특성, 없으면 null</param>
        /// <param name="wallet">지갑, 없으면 null</param>
        public DuelTeam(EDuelSide side, WagonLayout layout, WagonController wagonController, IReadOnlyList<PartBody> bodies, IReadOnlyList<TriggerAbility> traits = null, CurrencyContainer wallet = null)
        {
            Side = side;
            Layout = layout;
            WagonController = wagonController;
            Bodies = bodies;
            Traits = traits;
            Wallet = wallet;
        }

        /// <summary>적에게 받는 패시브까지 넣어 스탯을 다시 정하고, 지난 대결에서 남긴 보호막을 돌려준다.</summary>
        public void BeginDuel()
        {
            if (WagonController != null) WagonController.CombatStats.Refresh();
            foreach (PartBody body in Bodies)
            {
                double kept = body.Part.KeptShield;
                body.Part.KeptShield = 0d;
                body.AddShield(kept);
            }
        }

        /// <summary>이번 대결에만 쓰는 강화와 적에게 받던 패시브를 지운다.</summary>
        public void EndDuel()
        {
            foreach (PlacedPart part in Layout.Placed)
            {
                Layout.EffectBank.Of(part).StatBoosts.ClearDuelBoosts();
                part.PartDuelState.Clear();
            }
            if (WagonController != null) WagonController.CombatStats.Boosts.ClearDuelBoosts();
            Layout.EffectBank.SetRival(Layout.Board, null);
        }

        /// <summary>시간이 정해진 강화를 잰다 (끝난 강화가 알려서 스탯은 스스로 다시 계산된다).</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void TickBoosts(float deltaTime)
        {
            if (WagonController != null) WagonController.CombatStats.Boosts.Tick(deltaTime);
            foreach (PlacedPart part in Layout.Placed) Layout.EffectBank.Of(part).StatBoosts.Tick(deltaTime);
        }

        /// <summary>남은 기물에 남아 있는 그 스탯을 이 마차 전체에서 더한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>합</returns>
        public double SumStat(EStatType type)
        {
            double sum = 0d;
            foreach (PlacedPart part in Layout.Placed) if (part.IsIntact) sum += Layout.EffectBank.Of(part).Get(type);
            return sum;
        }

        /// <summary>남은 기물에 남아 있는 그 스탯 가운데 가장 큰 값을 찾는다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>가장 큰 값, 없으면 0</returns>
        public double MaxStat(EStatType type)
        {
            double best = 0d;
            foreach (PlacedPart part in Layout.Placed) if (part.IsIntact) best = Math.Max(best, Layout.EffectBank.Of(part).Get(type));
            return best;
        }

        /// <summary>놓인 기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>몸, 없으면 null</returns>
        public PartBody FindBody(PlacedPart part)
        {
            foreach (PartBody body in Bodies) if (body.Part == part) return body;
            return null;
        }
    }
}
