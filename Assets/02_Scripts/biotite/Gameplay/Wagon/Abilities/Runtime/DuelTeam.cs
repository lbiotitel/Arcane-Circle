using System.Collections.Generic;
using Currencies;

namespace WagonSystem
{
    // 대결하는 한쪽: 진영, 조립 모델, 마차, 기물의 몸, 종족 패시브, 지갑
    public class DuelTeam
    {
        public EDuelSide Side { get; }
        public WagonLayout Layout { get; }
        public RunnerWagon Wagon { get; }                 // 마차 모형, 테스트처럼 모형 없이 돌리면 null
        public IReadOnlyList<PartBody> Bodies { get; }   // 판자를 뺀 기물의 몸
        public IReadOnlyList<PieceAbility> Passives { get; }
        public CurrencyContainer Wallet { get; }          // 적은 지갑이 없어 null
        public int BlastCount { get; set; }               // 이번 대결에서 터진 폭발 수

        /// <summary>한쪽 정보를 담아 만든다.</summary>
        /// <param name="side">진영</param>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagon">마차 모형</param>
        /// <param name="bodies">기물의 몸</param>
        /// <param name="passives">종족 패시브, 없으면 null</param>
        /// <param name="wallet">지갑, 없으면 null</param>
        public DuelTeam(EDuelSide side, WagonLayout layout, RunnerWagon wagon, IReadOnlyList<PartBody> bodies, IReadOnlyList<PieceAbility> passives = null, CurrencyContainer wallet = null)
        {
            Side = side;
            Layout = layout;
            Wagon = wagon;
            Bodies = bodies;
            Passives = passives;
            Wallet = wallet;
        }

        /// <summary>적에게 받는 규칙까지 넣어 스탯을 다시 정하고, 지난 대결에서 남긴 보호막을 돌려준다.</summary>
        public void BeginDuel()
        {
            if (Wagon != null) Wagon.WagonStats.Refresh();
            foreach (PartBody body in Bodies)
            {
                double kept = body.Part.KeptShield;
                body.Part.KeptShield = 0d;
                body.AddShield(kept);
            }
        }

        /// <summary>이번 대결에만 쓰는 강화와 적에게 받던 규칙을 지운다.</summary>
        public void EndDuel()
        {
            foreach (PlacedPart part in Layout.Placed) part.ClearDuel();
            if (Wagon != null) Wagon.WagonStats.Boosts.ClearDuel();
            Layout.Rules.SetRival(null);
        }

        /// <summary>시간이 정해진 강화를 재고 끝난 것이 있으면 스탯을 다시 정한다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void TickBoosts(float deltaTime)
        {
            bool expired = Wagon != null && Wagon.WagonStats.Boosts.Tick(deltaTime);
            foreach (PlacedPart part in Layout.Placed) expired |= part.Boosts.Tick(deltaTime);
            if (expired && Wagon != null) Wagon.WagonStats.Refresh();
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
