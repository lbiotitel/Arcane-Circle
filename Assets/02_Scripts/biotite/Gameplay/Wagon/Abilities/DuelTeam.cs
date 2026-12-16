using System.Collections.Generic;
using Currencies;

namespace WagonSystem
{
    // 대결하는 한쪽: 조립 모델, 마차, 기물의 몸, 종족 패시브, 지갑
    public class DuelTeam
    {
        public WagonLayout Layout { get; }
        public RunnerWagon Wagon { get; }                 // 마차 모형, 테스트처럼 모형 없이 돌리면 null
        public IReadOnlyList<RunnerPart> Bodies { get; }   // 판자를 뺀 기물의 몸
        public IReadOnlyList<PieceAbility> Passives { get; }
        public CurrencyContainer Wallet { get; }          // 적은 지갑이 없어 null
        public int BlastCount { get; set; }               // 이번 대결에서 터진 폭발 수

        /// <summary>한쪽 정보를 담아 만든다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagon">마차 모형</param>
        /// <param name="bodies">기물의 몸</param>
        /// <param name="passives">종족 패시브, 없으면 null</param>
        /// <param name="wallet">지갑, 없으면 null</param>
        public DuelTeam(WagonLayout layout, RunnerWagon wagon, IReadOnlyList<RunnerPart> bodies, IReadOnlyList<PieceAbility> passives = null, CurrencyContainer wallet = null)
        {
            Layout = layout;
            Wagon = wagon;
            Bodies = bodies;
            Passives = passives;
            Wallet = wallet;
        }

        /// <summary>놓인 기물의 몸을 찾는다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>몸, 없으면 null</returns>
        public RunnerPart FindBody(PlacedPart part)
        {
            foreach (RunnerPart body in Bodies) if (body.Part == part) return body;
            return null;
        }
    }
}
